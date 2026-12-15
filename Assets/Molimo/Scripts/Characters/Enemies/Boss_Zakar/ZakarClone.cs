using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Clone de cerco reutilizado pela pool dinâmica. Em repouso fica invisível e sem
    /// colisões. Ao ser convocado activa uma hitbox de ataque
    /// Trigger própria, mesmo que o modelo não tenha colliders configurados.
    /// </summary>
    [DisallowMultipleComponent]
    public class ZakarClone : MonoBehaviour
    {
        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private string telegraphTrigger = "Kick";
        [SerializeField] private string[] strikeTriggers = { "Attack_01", "DashAtack", "Kick" };
        [SerializeField] private string strikeAttackName = "Strike";

        [Header("Attack Hitbox")]
        [Tooltip("Dimensão da hitbox automática. É criada apenas se o clone ainda não tiver uma EnemyWeaponHitbox com Collider Trigger.")]
        [SerializeField] private Vector3 attackHitboxSize = new Vector3(1.4f, 1.8f, 1.4f);
        [Tooltip("Centro local da hitbox automática. Pressupõe que a raiz do clone está ao nível do chão.")]
        [SerializeField] private Vector3 attackHitboxCenter = new Vector3(0f, 0.9f, 0f);

        [Header("Dormant follow")]
        [Tooltip("Offset local em relação ao CloneFollowTarget enquanto este clone está oculto.")]
        [SerializeField] private Vector3 dormantLocalOffset;

        public bool InPosition { get; private set; }
        public bool IsAvailable { get; private set; }

        private readonly HashSet<int> triggerHashes = new HashSet<int>();
        private EnemyWeaponHitbox hitbox;
        private EnemyHeavyAttack heavyAttack;
        private Renderer[] cachedRenderers;
        private Collider[] cachedColliders;
        private Transform followTarget;
        private bool isDormant = true;

        private void Awake()
        {
            EnsureAttackSetup();
            CacheComponents();
            CacheAnimatorParameters();
            EnsureAnimationEventReceiver();
            SetVisibleAndCollidable(false);
            if (animator != null) animator.enabled = false;
            IsAvailable = true;
        }

        /// <summary>
        /// Garante que o clone tem uma hitbox funcional. O modelo pode não ter
        /// qualquer Collider: é criado um BoxCollider Trigger dedicado no clone.
        /// </summary>
        private void EnsureAttackSetup()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);

            heavyAttack = GetComponentInChildren<EnemyHeavyAttack>(true);
            if (heavyAttack == null)
                heavyAttack = gameObject.AddComponent<EnemyHeavyAttack>();

            if (!string.IsNullOrWhiteSpace(strikeAttackName))
                heavyAttack.AddHeavyAttackName(strikeAttackName);

            hitbox = GetComponentInChildren<EnemyWeaponHitbox>(true);
            if (hitbox == null)
            {
                GameObject hitboxObject = new GameObject("ZakarClone_AttackHitbox");
                hitboxObject.transform.SetParent(transform, false);
                hitboxObject.transform.localPosition = Vector3.zero;
                hitboxObject.transform.localRotation = Quaternion.identity;
                hitboxObject.transform.localScale = Vector3.one;

                BoxCollider box = hitboxObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = attackHitboxSize;
                box.center = attackHitboxCenter;

                hitbox = hitboxObject.AddComponent<EnemyWeaponHitbox>();
            }
            else if (!HasTriggerCollider(hitbox))
            {
                BoxCollider box = hitbox.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = attackHitboxSize;
                box.center = attackHitboxCenter;
            }

            // Garante que os callbacks OnTriggerEnter/Stay são entregues pelo Unity.
            // O Rigidbody é cinemático e só é criado quando o prefab não possui nenhum
            // Rigidbody na hierarquia do próprio clone (não reutiliza o Rigidbody do Boss).
            if (GetComponentInChildren<Rigidbody>(true) == null)
            {
                Rigidbody body = gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }

            // Corrige o owner mesmo quando os clones estão dentro de um ClonePool
            // e assegura a ligação ao EnemyHeavyAttack deste clone.
            hitbox.ConfigureAttackContext(transform, heavyAttack);
        }

        private static bool HasTriggerCollider(EnemyWeaponHitbox weaponHitbox)
        {
            if (weaponHitbox == null) return false;
            Collider[] colliders = weaponHitbox.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null && colliders[i].isTrigger)
                    return true;
            return false;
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
            triggerHashes.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
                if (parameters[i].type == AnimatorControllerParameterType.Trigger)
                    triggerHashes.Add(parameters[i].nameHash);
        }

        private void EnsureAnimationEventReceiver()
        {
            if (animator == null) return;
            ZakarCloneAnimationEventReceiver receiver =
                animator.GetComponent<ZakarCloneAnimationEventReceiver>();
            if (receiver == null)
                receiver = animator.gameObject.AddComponent<ZakarCloneAnimationEventReceiver>();
            receiver.Bind(this);
        }

        public void OnAnimationSwoosh()
        {
            // O prefab pode não ter AudioSource/clip de swoosh. Recebe o evento
            // sem warnings e sem inventar uma fonte sonora.
        }

        public void OnAnimationKickEnable()
        {
            // A janela de dano é controlada pelo ZakarCloneSiege.
        }

        public void OnAnimationKickDisable()
        {
            // A janela de dano é fechada pelo ZakarCloneSiege.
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

            // PlayerHealth já trata ataques pesados bloqueados (redução + knockdown).
            // Um golpe normal bloqueado não deve provocar knockdown adicional.
            if (health.WasLastHitBlocked) return;

            PlayerBrain brain = health.GetComponentInParent<PlayerBrain>();
            if (brain == null) brain = PlayerBrain.Instance;
            if (brain != null) brain.TriggerKnockdown();
        }

        public void SetDormantTarget(Transform target)
        {
            followTarget = target;
            ReturnToDormant();
        }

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
            foreach (int hash in triggerHashes)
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
            if (triggerHashes.Contains(hash))
            {
                animator.ResetTrigger(hash);
                animator.SetTrigger(hash);
            }
        }
    }
}