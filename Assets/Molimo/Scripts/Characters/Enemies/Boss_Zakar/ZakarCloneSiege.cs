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

        [Header("Emergência do chão")]
        [Tooltip("Profundidade (m) abaixo do chão onde cada clone nasce antes de emergir. 0 = aparecimento instantâneo (comportamento antigo).")]
        [SerializeField, Min(0f)] private float cloneEmergeDepth = 2f;
        [Tooltip("Tempo (s) que cada clone leva a subir do chão até ao slot. Os clones emergem JUNTOS, quando o Zakar termina de afundar.")]
        [SerializeField, Min(0f)] private float cloneEmergeDuration = 0.45f;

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

        private void OnDestroy()
        {
            ReleasePlayerMovement();
            // O contentor é criado como objeto de raiz independente para os clones
            // não herdarem o movimento do boss. Destruí-lo evita órfãos ao remover
            // o componente ou descarregar a cena.
            if (container != null)
                Destroy(container.gameObject);
        }

        /// <summary>
        /// Cerco completo. 'summonCenter' é a posição GRAVADA pela âncora (ZakarSummonAnchor)
        /// no instante da invocação — os clones emergem do chão aí, nunca na posição móvel
        /// do Player nem na posição do Zakar.
        /// </summary>
        /// <param name="onClonesInPosition">Opcional: chamado quando os clones terminam a emergência
        /// e estão nos slots — o ZakarBossController usa-o para libertar o bloqueio do Player
        /// (fim da invocação). Se a rotina abortar cedo, o callback não corre: quem aborta
        /// (morte/Clash/timeout) é responsável por libertar o Player no seu próprio caminho.</param>
        public IEnumerator RunSiege(Transform player, ZakarTelegraphDirector telegraphs, Vector3 summonCenter, System.Action onClonesInPosition = null)
        {
            if (player == null || isRunning) yield break;

            isRunning = true;
            // O controller do boss é o único dono do ciclo de vida do ataque.
            // O Player permanece livre para se mover, defender e esquivar.
            // A posição de invocação é imutável durante toda a sequência.
            Vector3 center = summonCenter;
            int count = Mathf.Clamp(cloneCount, 2, 6);
            // O círculo nasce na posição gravada pela âncora: é o ponto que o jogador
            // viu quando o Zakar afundou — os slots nunca se deslocam nem se distorcem.
            Vector3[] slots = ZakarGeometricPattern.Build(
                slotPattern, summonCenter, ringRadius, count, Random.Range(0f, 360f));

            // Os clones nascem ABAIXO do chão (cloneEmergeDepth) e sobem em lerp até
            // ao slot exato — emergem da terra junto com o fim do círculo do Zakar.
            bool emerge = cloneEmergeDepth > 0f && cloneEmergeDuration > 0f;
            Vector3[] emergeStarts = new Vector3[count];
            ZakarClone[] rented = new ZakarClone[count];

            for (int i = 0; i < count; i++)
            {
                Vector3 slot = slots[i];
                Vector3 spawnPosition = emerge ? slot + Vector3.down * cloneEmergeDepth : slot;

                ZakarClone clone = Rent(spawnPosition);
                if (clone == null) continue;

                rented[i] = clone;
                emergeStarts[i] = spawnPosition;
            }

            if (emerge)
            {
                float elapsed = 0f;
                while (elapsed < cloneEmergeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cloneEmergeDuration));

                    for (int i = 0; i < count; i++)
                    {
                        ZakarClone clone = rented[i];
                        if (clone == null) continue;
                        clone.transform.position = Vector3.Lerp(emergeStarts[i], slots[i], t);
                    }

                    yield return null;
                }
            }

            // Em posição: encaram o Player a partir do slot definitivo.
            for (int i = 0; i < count; i++)
            {
                ZakarClone clone = rented[i];
                if (clone == null) continue;

                clone.transform.position = slots[i];
                clone.FaceTowards(center - clone.transform.position);
                clone.MarkInPosition();
            }

            // Fim da invocação: os clones estão nos slots — o Player volta a ter controlo.
            // Cada investida individual volta a bloqueá-lo por sua conta (trava
            // owner-scoped deste componente, em StrikeRoutine).
            if (onClonesInPosition != null) onClonesInPosition();

            while (active.Count > 0)
            {
                ZakarClone clone = active[0];
                if (clone == null)
                {
                    active.RemoveAt(0);
                    continue;
                }

                yield return StrikeRoutine(clone, center, telegraphs, player);
                if (active.Contains(clone)) Return(clone);
                if (beatBetweenClones > 0f) yield return new WaitForSeconds(beatBetweenClones);
            }

            isRunning = false;
        }

        public void ReturnAll()
        {
            StopAllCoroutines();
            ReleasePlayerMovement();

            while (active.Count > 0)
            {
                ZakarClone clone = active[active.Count - 1];
                Return(clone);
            }

            isRunning = false;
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

        /// <summary>Diâmetro do círculo de invocação (para o VFX do Zakar calibrar o crescimento).</summary>
        public float RingRadius => ringRadius;

        private IEnumerator StrikeRoutine(ZakarClone clone, Vector3 center, ZakarTelegraphDirector telegraphs, Transform player)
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

            // A imobilização pertence exclusivamente à investida dos clones.
            // Telegraph, ataques normais/fortes do Zakar e recuperação não bloqueiam
            // o movimento do Player.
            FreezePlayerMovement(player);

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
            ReleasePlayerMovement();
        }

        private void FreezePlayerMovement(Transform player)
        {
            if (frozenBrain == null && player != null)
                frozenBrain = player.GetComponentInParent<PlayerBrain>();
            if (frozenBrain == null)
                frozenBrain = PlayerBrain.Instance;

            if (frozenBrain != null)
                frozenBrain.SetMovementFrozen(true, this);
        }

        private void ReleasePlayerMovement()
        {
            if (frozenBrain == null) return;
            frozenBrain.SetMovementFrozen(false, this);
            frozenBrain = null;
        }


    }
}