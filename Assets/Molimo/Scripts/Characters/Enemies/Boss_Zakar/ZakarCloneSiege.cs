using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Cerco do Zakar com pool dinâmico de clones. Os clones são criados a partir
    /// do prefab e reutilizados entre ataques; não exigem objetos pré-colocados
    /// na Hierarquia.
    /// </summary>
    [DisallowMultipleComponent]
    public class ZakarCloneSiege : MonoBehaviour
    {
        [Header("Pool de clones")]
        [Tooltip("Prefab com o modelo, Animator, ZakarClone e EnemyWeaponHitbox. Se vazio, cria um clone vazio.")]
        [SerializeField] private ZakarClone clonePrefab;
        [SerializeField, Min(1)] private int initialPoolSize = 6;

        [Header("Formação")]
        [SerializeField] private ZakarPatternShape slotPattern = ZakarPatternShape.Circle;
        [SerializeField, Range(2, 6)] private int cloneCount = 6;
        [SerializeField, Min(0.5f)] private float ringRadius = 3.2f;
        [SerializeField, Min(0.1f)] private float slotApproachSpeed = 16f;
        [SerializeField, Min(0f)] private float approachTimeout = 2f;

        [Header("Ciclo")]
        [SerializeField, Min(0f)] private float beatBetweenClones = 0.35f;
        [SerializeField, Min(0f)] private float telegraphTime = 0.5f;

        [Header("Ataque")]
        [SerializeField, Min(1f)] private float lungeSpeed = 24f;
        [SerializeField, Min(0f)] private float lungeOvershoot = 1.5f;
        [SerializeField, Min(0.1f)] private float strikeWidth = 1.2f;
        [SerializeField, Min(0f)] private float strikeDamage = 22f;
        [SerializeField] private Color telegraphColor = new Color(0.85f, 0.1f, 0.5f, 0.7f);

        private readonly Queue<ZakarClone> pool = new Queue<ZakarClone>();
        private readonly List<ZakarClone> active = new List<ZakarClone>();
        private Transform container;
        private PlayerBrain frozenBrain;
        private bool isRunning;

        private void Awake()
        {
            // Pool independente na raiz da cena: se fosse filho de Zakar, todos os clones
            // herdariam o movimento dele e o círculo deslocar-se-ia de B para A.
            container = new GameObject("ZakarClonePool_World").transform;
            container.SetParent(null, true);

            int count = Mathf.Max(1, initialPoolSize);
            for (int i = 0; i < count; i++)
                pool.Enqueue(CreateClone());
        }

        private void OnDisable()
        {
            ReturnAll();
        }

        public IEnumerator RunSiege(Transform player, ZakarTelegraphDirector telegraphs, Vector3 spawnOrigin)
        {
            if (player == null || isRunning) yield break;

            isRunning = true;
            frozenBrain = player.GetComponentInParent<PlayerBrain>();
            if (frozenBrain == null) frozenBrain = PlayerBrain.Instance;
            if (frozenBrain != null) frozenBrain.SetMovementFrozen(true);

            Vector3 center = player.position;
            int count = Mathf.Clamp(cloneCount, 2, 6);
            // O círculo fica ancorado no ponto B recebido do Boss, nunca no Player
            // nem na posição atual de Zakar (que já recuou para A).
            Vector3[] slots = ZakarGeometricPattern.Build(
                slotPattern, spawnOrigin, ringRadius, count, Random.Range(0f, 360f));

            // Os clones surgem diretamente nos pontos fixos do círculo em B.
            // Depois atacam o Player a partir desses pontos, sem deslocar a formação.
            for (int i = 0; i < count; i++)
            {
                ZakarClone clone = Rent(slots[i]);
                if (clone == null) continue;

                clone.FaceTowards(center - clone.transform.position);
                clone.MarkInPosition();
            }

            while (active.Count > 0)
            {
                ZakarClone clone = active[0];
                if (clone == null)
                {
                    active.RemoveAt(0);
                    continue;
                }

                yield return StrikeRoutine(clone, center, telegraphs);
                if (active.Contains(clone)) Return(clone);
                if (beatBetweenClones > 0f) yield return new WaitForSeconds(beatBetweenClones);
            }

            ReleasePlayer();
            isRunning = false;
        }

        public void ReturnAll()
        {
            StopAllCoroutines();

            while (active.Count > 0)
            {
                ZakarClone clone = active[active.Count - 1];
                Return(clone);
            }

            ReleasePlayer();
            isRunning = false;
        }

        private void ReleasePlayer()
        {
            if (frozenBrain != null)
            {
                frozenBrain.SetMovementFrozen(false);
                frozenBrain = null;
            }
        }

        private ZakarClone CreateClone()
        {
            ZakarClone clone;
            if (clonePrefab != null)
                clone = Instantiate(clonePrefab, container);
            else
                clone = new GameObject("ZakarClone", typeof(ZakarClone)).GetComponent<ZakarClone>();

            clone.transform.SetParent(container, false);
            clone.ReturnToDormant();
            clone.gameObject.SetActive(false);
            return clone;
        }

        private ZakarClone Rent(Vector3 position)
        {
            while (pool.Count > 0)
            {
                ZakarClone clone = pool.Dequeue();
                if (clone == null) continue;

                clone.gameObject.SetActive(true);
                clone.ActivateAt(position);
                active.Add(clone);
                return clone;
            }

            // O pool expande-se automaticamente se o número de clones exceder
            // a capacidade inicial, sem criar referências manuais no Inspector.
            ZakarClone created = CreateClone();
            if (created == null) return null;
            created.gameObject.SetActive(true);
            created.ActivateAt(position);
            active.Add(created);
            return created;
        }

        private void Return(ZakarClone clone)
        {
            if (clone == null) return;

            active.Remove(clone);
            clone.ReturnToDormant();
            clone.gameObject.SetActive(false);

            if (!pool.Contains(clone))
                pool.Enqueue(clone);
        }

        private IEnumerator MoveToSlot(Transform t, ZakarClone clone, Vector3 center, Vector3 slot, float speed)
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
                if (clone != null) clone.FaceTowards(center - t.position);
                yield return null;
            }

            if (t == null) yield break;
            t.position = slot;
            if (clone != null)
            {
                clone.FaceTowards(center - t.position);
                clone.MarkInPosition();
            }
        }

        private IEnumerator StrikeRoutine(ZakarClone clone, Vector3 center, ZakarTelegraphDirector telegraphs)
        {
            Transform t = clone.transform;
            Vector3 origin = t.position;
            Vector3 aim = ZakarCombatUtility.Flat(center - origin);
            if (aim.sqrMagnitude < 0.01f) aim = t.forward;
            aim.Normalize();

            Vector3 strikeEnd = center + aim * lungeOvershoot;
            clone.FaceTowards(aim);
            clone.PlayTelegraph();

            if (telegraphs != null)
                telegraphs.ShowLine(origin, strikeEnd, strikeWidth, telegraphTime, telegraphColor);

            if (telegraphTime > 0f)
                yield return new WaitForSeconds(telegraphTime);

            // Cada clone abre uma janela nova. BeginSwing limpa a lista de alvos
            // atingidos anteriormente, permitindo dano em todas as sequências.
            clone.BeginStrikeWindow(strikeDamage);
            clone.PlayStrike();

            float duration = ZakarCombatUtility.FlatDistance(origin, strikeEnd) / Mathf.Max(1f, lungeSpeed);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                t.position = Vector3.Lerp(origin, strikeEnd, Mathf.Clamp01(elapsed / duration));
                clone.FaceTowards(center - t.position);
                yield return null;
            }

            t.position = strikeEnd;
            clone.EndStrikeWindow();
        }

        private bool AllInPosition()
        {
            for (int i = 0; i < active.Count; i++)
                if (active[i] != null && !active[i].InPosition)
                    return false;
            return true;
        }
    }
}