using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Cerco do Zakar com seis clones colocados manualmente na Hierarquia.
    /// Não instancia prefabs: os clones ficam ocultos, sem colisores e seguem
    /// o CloneFollowTarget do Player até serem convocados para a formação.
    /// </summary>
    [DisallowMultipleComponent]
    public class ZakarCloneSiege : MonoBehaviour
    {
        [Header("Clones colocados na Hierarquia")]
        [Tooltip("Arrasta aqui os seis objetos ZakarClone já colocados na cena. Não são prefabs.")]
        [SerializeField] private ZakarClone[] hierarchyClones = new ZakarClone[6];

        [Tooltip("Target filho do Player chamado CloneFollowTarget. Os clones ocultos seguem este Transform.")]
        [SerializeField] private Transform cloneFollowTarget;

        [Header("Formação")]
        [SerializeField] private ZakarPatternShape slotPattern = ZakarPatternShape.Circle;
        [SerializeField, Range(1, 6)] private int cloneCount = 6;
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

        private readonly Queue<ZakarClone> available = new Queue<ZakarClone>();
        private readonly List<ZakarClone> active = new List<ZakarClone>();
        private PlayerBrain frozenBrain;
        private bool isRunning;

        private void Awake()
        {
            ResolveCloneFollowTarget(null);
            PrepareHierarchyClones();
        }

        private void OnDisable()
        {
            ReturnAll();
        }

        private void PrepareHierarchyClones()
        {
            available.Clear();

            if (hierarchyClones == null || hierarchyClones.Length == 0)
            {
                Debug.LogError("[ZakarCloneSiege] Atribui os seis clones da Hierarquia no campo Hierarchy Clones.", this);
                return;
            }

            for (int i = 0; i < hierarchyClones.Length; i++)
            {
                ZakarClone clone = hierarchyClones[i];
                if (clone == null) continue;

                clone.SetDormantTarget(cloneFollowTarget);
                if (!available.Contains(clone)) available.Enqueue(clone);
            }

            if (available.Count < 6)
                Debug.LogWarning($"[ZakarCloneSiege] Só existem {available.Count}/6 clones atribuídos. O cerco usará os disponíveis.", this);
        }

        private void ResolveCloneFollowTarget(Transform player)
        {
            if (cloneFollowTarget != null) return;

            Transform root = player;
            if (root == null && PlayerBrain.Instance != null)
                root = PlayerBrain.Instance.transform;

            if (root == null) return;

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "CloneFollowTarget")
                {
                    cloneFollowTarget = children[i];
                    break;
                }
            }

            if (cloneFollowTarget == null)
            {
                Debug.LogError("[ZakarCloneSiege] Não encontrei 'CloneFollowTarget'. Cria um Empty filho do Player e atribui-o no Inspector.", this);
                cloneFollowTarget = root;
            }
        }

        /// <summary>Executa o cerco. spawnOrigin é mantido para compatibilidade com o BossController.</summary>
        public IEnumerator RunSiege(Transform player, ZakarTelegraphDirector telegraphs, Vector3 spawnOrigin)
        {
            if (player == null || isRunning) yield break;

            ResolveCloneFollowTarget(player);
            PrepareHierarchyClones();

            int count = Mathf.Min(Mathf.Clamp(cloneCount, 1, 6), available.Count);
            if (count == 0)
            {
                Debug.LogError("[ZakarCloneSiege] Nenhum clone disponível. Verifica as seis referências da Hierarquia.", this);
                yield break;
            }

            isRunning = true;

            frozenBrain = player.GetComponentInParent<PlayerBrain>();
            if (frozenBrain == null) frozenBrain = PlayerBrain.Instance;
            if (frozenBrain != null) frozenBrain.SetMovementFrozen(true);

            Vector3 center = player.position;
            Vector3[] slots = ZakarGeometricPattern.Build(
                slotPattern, center, ringRadius, count, Random.Range(0f, 360f));

            for (int i = 0; i < count; i++)
            {
                ZakarClone clone = Rent(slots[i]);
                if (clone == null) continue;

                clone.MarkMoving();
                clone.FaceTowards(center - clone.transform.position);
                StartCoroutine(MoveToSlot(clone.transform, clone, center, slots[i], slotApproachSpeed));
            }

            float deadline = Time.time + approachTimeout;
            while (Time.time < deadline && !AllInPosition())
                yield return null;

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

            for (int i = active.Count - 1; i >= 0; i--)
                Return(active[i]);

            active.Clear();
            ReleasePlayer();
            isRunning = false;

            if (hierarchyClones != null)
                for (int i = 0; i < hierarchyClones.Length; i++)
                    if (hierarchyClones[i] != null)
                        hierarchyClones[i].SetDormantTarget(cloneFollowTarget);

            RebuildAvailableQueue();
        }

        private void ReleasePlayer()
        {
            if (frozenBrain != null)
            {
                frozenBrain.SetMovementFrozen(false);
                frozenBrain = null;
            }
        }

        private void RebuildAvailableQueue()
        {
            available.Clear();
            if (hierarchyClones == null) return;

            for (int i = 0; i < hierarchyClones.Length; i++)
            {
                ZakarClone clone = hierarchyClones[i];
                if (clone == null || active.Contains(clone)) continue;
                clone.ReturnToDormant();
                if (!available.Contains(clone)) available.Enqueue(clone);
            }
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

            if (telegraphTime > 0f) yield return new WaitForSeconds(telegraphTime);

            clone.PlayStrike();
            clone.BeginStrikeWindow(strikeDamage);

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
                if (active[i] != null && !active[i].InPosition) return false;
            return true;
        }

        private ZakarClone Rent(Vector3 position)
        {
            while (available.Count > 0)
            {
                ZakarClone clone = available.Dequeue();
                if (clone == null || active.Contains(clone)) continue;

                clone.ActivateAt(position);
                active.Add(clone);
                return clone;
            }

            return null;
        }

        private void Return(ZakarClone clone)
        {
            if (clone == null) return;
            active.Remove(clone);
            clone.SetDormantTarget(cloneFollowTarget);
            if (!available.Contains(clone)) available.Enqueue(clone);
        }
    }
}