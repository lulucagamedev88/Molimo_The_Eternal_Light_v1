using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Combo de Clones do Zakar — Cerco e Ciclo. O manager spawna clones (pool) em slots geométricos
    /// ao redor do Player; cada clone telegrafa, executa UM golpe poderoso e desaparece, um por um,
    /// até o ciclo fechar. Os clones são ameaças coreografadas (sem física): o dano é aplicado pela
    /// zona telegrafada no momento do impacto, com direção trancada no início do telegraph.
    /// </summary>
    public class ZakarCloneSiege : MonoBehaviour
    {
        [Header("clone")]
        [Tooltip("Prefab do clone (mesh do Zakar + componente ZakarClone). Se vazio, cria proxies invisíveis.")]
        [SerializeField] private ZakarClone clonePrefab;

        [Tooltip("Formação do cerco ao redor do Player.")]
        [SerializeField] private ZakarPatternShape slotPattern = ZakarPatternShape.Circle;

        [SerializeField] private int cloneCount = 5;
        [SerializeField] private float ringRadius = 3.2f;

        [Tooltip("Velocidade de entrada dos clones nos slots (dash de abertura do cerco).")]
        [SerializeField] private float slotApproachSpeed = 16f;

        [Tooltip("Tempo máximo de espera pelo fechamento do cerco antes do ciclo começar.")]
        [SerializeField] private float approachTimeout = 2f;

        [Header("ciclo")]
        [Tooltip("Batida de ritmo entre o golpe de um clone e o seguinte.")]
        [SerializeField] private float beatBetweenClones = 0.35f;

        [Header("golpe do clone")]
        [Tooltip("Tempo de telegraph antes do impacto — janela de esquiva do player.")]
        [SerializeField] private float telegraphTime = 0.7f;

        [Tooltip("Comprimento do corte em linha (a partir do clone, em direção trancada).")]
        [SerializeField] private float strikeLength = 5f;

        [Tooltip("Largura da linha de corte (zona de dano).")]
        [SerializeField] private float strikeWidth = 1.2f;

        [SerializeField] private float strikeDamage = 22f;

        [Tooltip("Mask que resolve o PlayerHealth (camada(s) do Player).")]
        [SerializeField] private LayerMask playerMask;

        [SerializeField] private Color telegraphColor = new Color(0.85f, 0.1f, 0.5f, 0.7f);

        [Header("pool")]
        [SerializeField] private int initialPoolSize = 6;

        private readonly Queue<ZakarClone> pool = new Queue<ZakarClone>();
        private readonly List<ZakarClone> active = new List<ZakarClone>();
        private Transform container;

        private void Awake()
        {
            container = new GameObject("ClonePool").transform;
            container.SetParent(transform, false);
            for (int i = 0; i < Mathf.Max(2, initialPoolSize); i++)
                pool.Enqueue(CreateClone());
        }

        private void OnDisable()
        {
            ReturnAll();
        }

        /// <summary>
        /// Ciclo completo do cerco. Corre como coroutine no boss; ao terminar, o boss executa a ação final.
        /// </summary>
        public IEnumerator RunSiege(Transform player, ZakarTelegraphDirector telegraphs, Vector3 spawnOrigin)
        {
            if (player == null) yield break;

            int count = Mathf.Max(2, cloneCount);
            Vector3 center = player.position;
            Vector3[] slots = ZakarGeometricPattern.Build(
                slotPattern, center, ringRadius, count, UnityEngine.Random.Range(0f, 360f));

            // 1) Cerco: todos os clones entram nos slots em paralelo.
            for (int i = 0; i < count; i++)
            {
                ZakarClone clone = Rent(spawnOrigin);
                if (clone == null) continue;
                clone.MarkMoving();
                StartCoroutine(MoveToSlot(clone.transform, clone, slots[i], slotApproachSpeed));
            }

            float deadline = Time.time + approachTimeout;
            while (Time.time < deadline && !AllInPosition())
                yield return null;

            // 2) Ciclo: um por um telegrafa, golpeia e desaparece (a lista encolhe da frente).
            while (active.Count > 0)
            {
                ZakarClone clone = active[0];
                if (clone == null || !clone.gameObject.activeSelf)
                {
                    Return(clone);
                    continue;
                }
                yield return StrikeRoutine(clone, player, telegraphs);
                if (clone != null && active.Contains(clone)) Return(clone);
                yield return new WaitForSeconds(beatBetweenClones);
            }
        }

        /// <summary>Despawn imediato de todos os clones (morte/interrupção do boss).</summary>
        public void ReturnAll()
        {
            StopAllCoroutines();
            for (int i = active.Count - 1; i >= 0; i--)
                Return(active[i]);
        }

        private IEnumerator MoveToSlot(Transform t, ZakarClone clone, Vector3 slot, float speed)
        {
            Vector3 start = t.position;
            float distance = ZakarCombatUtility.FlatDistance(start, slot);
            float duration = distance > 0.01f ? distance / Mathf.Max(1f, speed) : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / duration), 3f);
                t.position = Vector3.Lerp(start, slot, eased);
                yield return null;
            }

            t.position = slot;
            if (clone != null) clone.MarkInPosition();
        }

        private IEnumerator StrikeRoutine(ZakarClone clone, Transform player, ZakarTelegraphDirector telegraphs)
        {
            Transform t = clone.transform;
            Vector3 origin = t.position;
            Vector3 aim = ZakarCombatUtility.Flat(player.position - origin);
            if (aim.sqrMagnitude < 0.01f) aim = t.forward;
            aim.Normalize();

            // Direção trancada no início do telegraph — a esquiva é ler o aviso e sair da linha.
            Vector3 strikeEnd = origin + aim * strikeLength;
            clone.FaceTowards(aim);
            clone.PlayTelegraph();
            if (telegraphs != null)
                telegraphs.ShowLine(origin, strikeEnd, strikeWidth, telegraphTime, telegraphColor);

            yield return new WaitForSeconds(telegraphTime);
            if (clone == null || !clone.gameObject.activeSelf) yield break;

            clone.PlayStrike();
            if (ZakarCombatUtility.DistancePointToSegmentXZ(player.position, origin, strikeEnd) <= strikeWidth * 0.5f)
                ZakarCombatUtility.DamagePlayerNear(player.position, strikeWidth, strikeDamage, gameObject, playerMask, isHeavy: true);

            yield return new WaitForSeconds(0.12f);
            Return(clone);
        }

        private bool AllInPosition()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && !active[i].InPosition) return false;
            }
            return true;
        }

        private ZakarClone Rent(Vector3 position)
        {
            if (pool.Count == 0) pool.Enqueue(CreateClone());
            ZakarClone clone = pool.Dequeue();
            if (clone == null) return null;
            clone.transform.position = position;
            clone.gameObject.SetActive(true);
            active.Add(clone);
            return clone;
        }

        private void Return(ZakarClone clone)
        {
            if (clone == null) return;
            active.Remove(clone);
            clone.gameObject.SetActive(false);
            pool.Enqueue(clone);
        }

        private ZakarClone CreateClone()
        {
            ZakarClone clone = clonePrefab != null ? Instantiate(clonePrefab, container) : new GameObject("ZakarClone", typeof(ZakarClone)).GetComponent<ZakarClone>();
            clone.transform.SetParent(container, false);
            clone.gameObject.SetActive(false);
            return clone;
        }
    }

    /// <summary>
    /// Componente mínimo do clone: identidade visual + triggers de animação. Toda a lógica do cerco
    /// vive no ZakarCloneSiege — o clone mantém-se burro e barato de poolar.
    /// </summary>
    public class ZakarClone : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string telegraphTrigger = "Telegraph";
        [SerializeField] private string strikeTrigger = "Strike";

        public bool InPosition { get; private set; }

        public void MarkMoving() => InPosition = false;
        public void MarkInPosition() => InPosition = true;

        public void FaceTowards(Vector3 flatDirection)
        {
            if (flatDirection.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(ZakarCombatUtility.Flat(flatDirection));
        }

        public void PlayTelegraph()
        {
            if (animator != null && !string.IsNullOrEmpty(telegraphTrigger)) animator.SetTrigger(telegraphTrigger);
        }

        public void PlayStrike()
        {
            if (animator != null && !string.IsNullOrEmpty(strikeTrigger)) animator.SetTrigger(strikeTrigger);
        }
    }
}
