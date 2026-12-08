using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Clone de cerco pré-colocado na Hierarquia. Permanece ativo como componente,
    /// invisível e sem colisões enquanto segue o CloneFollowTarget do Player.
    /// É ativado visualmente/fisicamente quando o Zakar o convoca.
    /// </summary>
    [DisallowMultipleComponent]
    public class ZakarClone : MonoBehaviour
    {
        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private string telegraphTrigger = "Kick";
        [SerializeField] private string[] strikeTriggers = { "Attack_01", "DashAtack", "Kick" };
        [SerializeField] private string strikeAttackName = "Strike";

        [Header("Dormant follow")]
        [Tooltip("Offset local em relação ao CloneFollowTarget enquanto este clone está oculto.")]
        [SerializeField] private Vector3 dormantLocalOffset;

        public bool InPosition { get; private set; }
        public bool IsAvailable { get; private set; }

        private readonly HashSet<int> parameterHashes = new HashSet<int>();
        private EnemyWeaponHitbox hitbox;
        private EnemyHeavyAttack heavyAttack;
        private Renderer[] cachedRenderers;
        private Collider[] cachedColliders;
        private Transform followTarget;
        private bool isDormant = true;

        private void Awake()
        {
            CacheComponents();
            CacheAnimatorParameters();
            SetVisibleAndCollidable(false);
            if (animator != null) animator.enabled = false;
            IsAvailable = true;
        }

        private void CacheComponents()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (hitbox == null) hitbox = GetComponentInChildren<EnemyWeaponHitbox>(true);
            if (heavyAttack == null) heavyAttack = GetComponentInChildren<EnemyHeavyAttack>(true);
            cachedRenderers = GetComponentsInChildren<Renderer>(true);
            cachedColliders = GetComponentsInChildren<Collider>(true);
            if (hitbox != null) hitbox.Hit += OnCloneHit;
        }

        private void CacheAnimatorParameters()
        {
            parameterHashes.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
                parameterHashes.Add(parameters[i].nameHash);
        }

        private void OnDestroy()
        {
            if (hitbox != null) hitbox.Hit -= OnCloneHit;
        }

        private void OnDisable()
        {
            EndStrikeWindow();
        }

        private void LateUpdate()
        {
            if (!isDormant || followTarget == null) return;
            transform.position = followTarget.TransformPoint(dormantLocalOffset);
        }

        private void OnCloneHit(PlayerHealth health, Vector3 hitPoint)
        {
            if (health == null) return;
            PlayerBrain brain = health.GetComponentInParent<PlayerBrain>();
            if (brain == null) brain = PlayerBrain.Instance;
            if (brain != null) brain.TriggerKnockdown();
        }

        /// <summary>Regista o alvo que o clone seguirá enquanto estiver oculto.</summary>
        public void SetDormantTarget(Transform target)
        {
            followTarget = target;
            ReturnToDormant();
        }

        /// <summary>Prepara o clone para a formação, sem Instantiate/Destroy/SetActive.</summary>
        public void ActivateAt(Vector3 position)
        {
            EndStrikeWindow();
            InPosition = false;
            IsAvailable = false;
            isDormant = false;

            transform.position = position;
            SetVisibleAndCollidable(true);

            if (animator != null)
            {
                animator.enabled = true;
                animator.speed = 1f;
                animator.Rebind();
                animator.Update(0f);
                ResetAnimationTriggers();
            }
        }

        /// <summary>Oculta o clone, fecha a hitbox e volta a seguir o alvo do Player.</summary>
        public void ReturnToDormant()
        {
            EndStrikeWindow();
            InPosition = false;
            IsAvailable = true;
            isDormant = true;

            if (animator != null)
            {
                ResetAnimationTriggers();
                animator.enabled = false;
            }

            SetVisibleAndCollidable(false);
            if (followTarget != null)
                transform.position = followTarget.TransformPoint(dormantLocalOffset);
        }

        private void SetVisibleAndCollidable(bool enabledState)
        {
            if (cachedRenderers != null)
                for (int i = 0; i < cachedRenderers.Length; i++)
                    if (cachedRenderers[i] != null) cachedRenderers[i].enabled = enabledState;

            if (cachedColliders != null)
                for (int i = 0; i < cachedColliders.Length; i++)
                    if (cachedColliders[i] != null) cachedColliders[i].enabled = enabledState;
        }

        private void ResetAnimationTriggers()
        {
            if (animator == null) return;
            foreach (int hash in parameterHashes)
                animator.ResetTrigger(hash);
        }

        public void MarkMoving() => InPosition = false;
        public void MarkInPosition() => InPosition = true;

        public void FaceTowards(Vector3 flatDirection)
        {
            Vector3 dir = ZakarCombatUtility.Flat(flatDirection);
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        public void BeginStrikeWindow(float damage)
        {
            if (hitbox == null) return;
            hitbox.SetDamage(damage);
            if (heavyAttack != null) heavyAttack.SetAttackName(strikeAttackName);
            hitbox.BeginSwing();
        }

        public void EndStrikeWindow()
        {
            if (hitbox != null) hitbox.EndSwing();
            if (heavyAttack != null) heavyAttack.ClearAttackName();
        }

        public void PlayTelegraph() => PlayTrigger(telegraphTrigger);

        public void PlayStrike()
        {
            if (strikeTriggers == null || strikeTriggers.Length == 0)
            {
                PlayTrigger("Attack_01");
                return;
            }

            PlayTrigger(strikeTriggers[Random.Range(0, strikeTriggers.Length)]);
        }

        private void PlayTrigger(string trigger)
        {
            if (animator == null || !animator.enabled || string.IsNullOrEmpty(trigger)) return;
            int hash = Animator.StringToHash(trigger);
            if (parameterHashes.Contains(hash))
            {
                animator.ResetTrigger(hash);
                animator.SetTrigger(hash);
            }
        }
    }
}