using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox reutilizável para armas corpo a corpo de inimigos.
    /// Requer um Collider em modo Trigger no mesmo objeto ou num filho.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyWeaponHitbox : MonoBehaviour
    {
        [Header("Dono")]
        [SerializeField] private Transform owner;

        [Header("Dano")]
        [Min(0f)][SerializeField] private float damage = 10f;
        [SerializeField] private LayerMask targetLayers;

        // Multiplicador do golpe atual (ex.: Combo_All enfurecido, Kick de punição).
        // O dano base fica aqui; o controller do boss só ajusta o multiplicador por golpe.
        private float _damageMultiplier = 1f;

        [Header("Segurança")]
        [Tooltip("Tempo máximo (s) que a janela de dano pode ficar aberta. 0 = sem limite. " +
                 "Rede de segurança contra clips cujo estado sai do Animator ANTES do evento " +
                 "HitDisable/KickDisable — nesse caso a espada ficava a causar dano com o boss " +
                 "parado/em locomoção, sem executar ataques. As janelas legítimas duram < 1s.")]
        [Min(0f)][SerializeField] private float maxWindowSeconds = 3f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private float _windowOpenTime;

        public event Action<PlayerHealth, Vector3> Hit;
        public bool IsActive => _active;
        public bool CanClash => _heavyAttack == null || _heavyAttack.IsClashAllowed;
        public float Damage => damage;

        private readonly HashSet<PlayerHealth> _alreadyHit = new HashSet<PlayerHealth>();
        private readonly HashSet<Collider> _reportedWhileClosed = new HashSet<Collider>();
        private readonly Collider[] _overlapBuffer = new Collider[64];
        private Collider[] _ownColliders;
        private GameObject _ownerObject;
        private bool _active;
        private EnemyHeavyAttack _heavyAttack;

        private void Reset()
        {
            owner = transform.root;
        }

        private void Awake()
        {
            _ownerObject = owner != null ? owner.gameObject : transform.root.gameObject;
            _heavyAttack = GetComponentInParent<EnemyHeavyAttack>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            BindChildTriggerRelays();

            // Só ativa o sistema de Clash em inimigos cujo Animator tenha o Trigger
            // "Clash". Evita adicionar o controlador a armas/inimigos sem essa animação.
            Animator ownerAnimator = GetComponentInParent<Animator>();
            if (ownerAnimator != null && HasClashTrigger(ownerAnimator) &&
                ownerAnimator.GetComponent<EnemySwordClashController>() == null)
            {
                // Um único controlador por Animator, mesmo quando o boss tem várias hitboxes
                // (espada, kick e dash). Evita disparos/empurrões duplicados.
                ownerAnimator.gameObject.AddComponent<EnemySwordClashController>();
            }

            if (!HasTriggerCollider())
                Debug.LogWarning($"[{nameof(EnemyWeaponHitbox)}] '{name}' não tem Collider Trigger; não causará dano.", this);
            else if (debugLogs)
                Debug.Log($"[{nameof(EnemyWeaponHitbox)}] '{name}' pronta (dano {damage}, owner '{_ownerObject.name}').", this);
        }

        /// <summary>Permite ao controlador do clone corrigir owner e fonte do ataque pesado.</summary>
        private static bool HasClashTrigger(Animator targetAnimator)
        {
            AnimatorControllerParameter[] parameters = targetAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
                if (parameters[i].name == "Clash" &&
                    parameters[i].type == AnimatorControllerParameterType.Trigger)
                    return true;

            return false;
        }


        public void ConfigureAttackContext(Transform attackOwner, EnemyHeavyAttack heavyAttack)
        {
            if (attackOwner != null) _ownerObject = attackOwner.gameObject;
            if (heavyAttack != null) _heavyAttack = heavyAttack;
        }

        private void OnDisable() => EndSwing();

        private void OnTriggerEnter(Collider other) => TryHit(other);
        private void OnTriggerStay(Collider other) => TryHit(other);

        private void FixedUpdate()
        {
            // Rede de segurança: janela aberta há demasiado tempo fecha sozinha.
            // Acontece quando o estado de ataque sai do clip antes do HitDisable
            // (Exit Time do Animator antes do evento) — a espada ficava "ligada".
            if (_active && maxWindowSeconds > 0f && Time.time - _windowOpenTime >= maxWindowSeconds)
            {
                Debug.LogWarning($"[{nameof(EnemyWeaponHitbox)}] Janela de dano de '{name}' aberta há mais de " +
                                 $"{maxWindowSeconds}s — fechada automaticamente. Verifica os Animation Events " +
                                 "HitEnable/HitDisable (ou KickEnable/KickDisable) do clip e o Exit Time do estado.", this);
                EndSwing();
            }

            if (!_active) return;

            // Fallback determinístico para armas que se deslocam por Transform
            // durante coroutines. Não depende de OnTriggerEnter nem da matriz
            // de colisões entre Layers; continua a respeitar Target Layers.
            if (_ownColliders == null || _ownColliders.Length == 0) return;
            int mask = targetLayers.value == 0 ? Physics.AllLayers : targetLayers.value;

            for (int i = 0; i < _ownColliders.Length; i++)
            {
                Collider own = _ownColliders[i];
                if (own == null || !own.enabled || !own.isTrigger) continue;

                Vector3 center = own.bounds.center;
                Vector3 halfExtents = own.bounds.extents;
                int overlapCount = Physics.OverlapBoxNonAlloc(
                    center, halfExtents, _overlapBuffer, Quaternion.identity, mask,
                    QueryTriggerInteraction.Collide);

                for (int j = 0; j < overlapCount; j++)
                {
                    Collider other = _overlapBuffer[j];
                    if (other == null || other == own) continue;
                    TryHit(other);
                }
            }
        }

        public void NotifyTriggerEnter(Collider other) => TryHit(other);
        public void NotifyTriggerStay(Collider other) => TryHit(other);

        private void BindChildTriggerRelays()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger || c.gameObject == gameObject) continue;

                EnemyWeaponHitboxTriggerRelay relay = c.GetComponent<EnemyWeaponHitboxTriggerRelay>();
                if (relay == null) relay = c.gameObject.AddComponent<EnemyWeaponHitboxTriggerRelay>();
                relay.Bind(this);
            }
        }

        private void TryHit(Collider col)
        {
            if (col == null) return;

            if (!_active)
            {
                if (debugLogs && _reportedWhileClosed.Add(col) && ResolveHealth(col) != null)
                    Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Contacto com '{col.name}' mas a janela está FECHADA.", this);
                return;
            }

            if (!MatchesTargetLayers(col))
            {
                if (debugLogs && ResolveHealth(col) != null)
                    Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Layer de '{col.name}' rejeitada por Target Layers.", this);
                return;
            }

            PlayerHealth health = ResolveHealth(col);
            if (health == null || !_alreadyHit.Add(health)) return;

            Vector3 hitPoint = col.bounds.ClosestPoint(transform.position);
            bool isHeavy = _heavyAttack != null && _heavyAttack.IsHeavyAttackActive;

            health.TakeDamage(damage * _damageMultiplier, _ownerObject, isHeavy);

            // Recuo específico do Zakar: apenas combos e Kick. Ataques simples
            // continuam sem empurrar o Player.
            if (_heavyAttack != null)
                health.ApplyZakarAttackRecoil(_ownerObject, _heavyAttack.CurrentAttackName);

            if (health.WasLastHitBlocked)
            {
                ShieldFeedbackController shieldFeedback = health.GetComponentInChildren<ShieldFeedbackController>();
                shieldFeedback?.PlayBlockedImpact(hitPoint);
            }

            if (debugLogs)
                Debug.Log($"[{nameof(EnemyWeaponHitbox)}] HIT em '{health.name}' com {damage} de dano" +
                          (isHeavy ? " (ATAQUE PESADO)" : string.Empty) + ".", this);

            Hit?.Invoke(health, hitPoint);
        }

        private bool MatchesTargetLayers(Collider col)
        {
            return targetLayers == 0 || (targetLayers.value & (1 << col.gameObject.layer)) != 0;
        }

        public void BeginSwing()
        {
            _alreadyHit.Clear();
            _reportedWhileClosed.Clear();
            _windowOpenTime = Time.time;
            _active = true;
            if (debugLogs) Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Janela ABERTA ('{name}').", this);
        }

        public void EndSwing()
        {
            if (!_active && _reportedWhileClosed.Count == 0) return;
            _active = false;
            if (debugLogs) Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Janela FECHADA ('{name}').", this);
        }

        public void SetDamage(float value) => damage = Mathf.Max(0f, value);

        /// <summary>Multiplicador do golpe atual (Combo_All/Kick). Repor em 1 no fim do golpe.</summary>
        public void SetDamageMultiplier(float value) => _damageMultiplier = Mathf.Max(0f, value);

        private bool HasTriggerCollider()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null && colliders[i].isTrigger)
                    return true;
            return false;
        }

        private static PlayerHealth ResolveHealth(Collider col)
        {
            PlayerHealth health = col.GetComponentInParent<PlayerHealth>();
            if (health != null) return health;

            if (col.attachedRigidbody != null)
            {
                health = col.attachedRigidbody.GetComponent<PlayerHealth>();
                if (health == null)
                    health = col.attachedRigidbody.GetComponentInChildren<PlayerHealth>();
                if (health != null) return health;
            }

            // Em alguns rigs o collider está num ramo separado do PlayerHealth,
            // mas continua sob o PlayerBrain que mantém a referência autoritativa.
            PlayerBrain brain = col.GetComponentInParent<PlayerBrain>();
            if (brain == null && col.attachedRigidbody != null)
                brain = col.attachedRigidbody.GetComponentInParent<PlayerBrain>();

            return brain != null ? brain.GetHealthState() : null;
        }

        private void OnDrawGizmosSelected()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            foreach (Collider c in colliders)
            {
                if (c == null || !c.enabled) continue;
                Gizmos.color = c.isTrigger ? new Color(1f, 0.2f, 0.1f, 0.9f) : new Color(1f, 0.6f, 0f, 0.5f);
                if (c is BoxCollider box)
                {
                    Gizmos.matrix = c.transform.localToWorldMatrix;
                    Gizmos.DrawWireCube(box.center, box.size);
                }
                else
                {
                    Gizmos.matrix = Matrix4x4.identity;
                    Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
                }
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}