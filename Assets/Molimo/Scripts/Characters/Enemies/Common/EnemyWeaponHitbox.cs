using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox reutilizável para armas corpo a corpo de inimigos (lâminas, machados, etc.).
    ///
    /// Colocar no osso da arma (ou num filho dela). O Collider em modo Trigger é desenhado
    /// manualmente por quem configura a arma e PODE estar:
    ///   a) no MESMO GameObject que esta hitbox, ou
    ///   b) num FILHO (ex.: um objeto "HitPoint" na ponta da lâmina).
    /// No caso (b) a hitbox liga automaticamente um EnemyWeaponHitboxTriggerRelay ao filho
    /// no Awake, porque o Unity só entrega callbacks de trigger ao GameObject que tem o Collider.
    ///
    /// A deteção usa OnTriggerEnter/OnTriggerStay: só causa dano enquanto a janela de dano
    /// estiver aberta (BeginSwing até EndSwing). Cada alvo é atingido no máximo UMA vez por golpe.
    ///
    /// Nota: eventos de trigger exigem um Rigidbody em pelo menos um dos dois objetos
    /// (o Player já tem Rigidbody, por isso basta o Collider trigger na arma).
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyWeaponHitbox : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // CONFIGURAÇÃO
        // ---------------------------------------------------------------

        [Header("Dono")]
        [Tooltip("Inimigo dono da arma. É enviado ao PlayerHealth como origem do dano. Se vazio, usa a raiz deste objeto. " +
                 "REGRA: apontar para o CORPO do inimigo (raiz, ex.: Satanon) — nunca para o HitPoint ou outro filho da arma.")]
        [SerializeField] private Transform owner;

        [Header("Dano")]
        [Tooltip("Dano aplicado a cada alvo atingido. É ESTE valor que fere o Player — configurar aqui, não no controller.")]
        [Min(0f)][SerializeField] private float damage = 10f;

        [Tooltip("Layers que podem ser atingidas (normalmente só a layer do Player). " +
                 "Se ficar em Nothing, qualquer collider que tenha PlayerHealth pode ser atingido.")]
        [SerializeField] private LayerMask targetLayers;

        [Header("Debug")]
        [Tooltip("Escreve na consola quando a janela abre/fecha, quando um collider do Player é visto " +
                 "com a janela fechada e quando o layer mask rejeita um alvo. Usar para diagnosticar " +
                 "porque é que o Player não leva dano.")]
        [SerializeField] private bool debugLogs = false;

        // ---------------------------------------------------------------
        // EVENTOS E PROPRIEDADES
        // ---------------------------------------------------------------

        /// <summary>Emitido quando um alvo é atingido (mesmo que o Player bloqueie). Parâmetros: alvo e ponto de impacto aproximado.</summary>
        public event Action<PlayerHealth, Vector3> Hit;

        public bool IsActive => _active;
        public float Damage => damage;

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private readonly HashSet<PlayerHealth> _alreadyHit = new HashSet<PlayerHealth>();

        // Colliders já reportados com a janela fechada (evita spam no OnTriggerStay).
        private readonly HashSet<Collider> _reportedWhileClosed = new HashSet<Collider>();

        private GameObject _ownerObject;
        private bool _active;

        // Ataque pesado (opcional): se existir um EnemyHeavyAttack no enemy, o golpe atual
        // pode ser pesado e o PlayerHealth causa knockdown + dano mesmo com block.
        private EnemyHeavyAttack _heavyAttack;

        // ---------------------------------------------------------------
        // CICLO DE VIDA
        // ---------------------------------------------------------------

        private void Reset()
        {
            owner = transform.root;
        }

        private void Awake()
        {
            _ownerObject = owner != null ? owner.gameObject : transform.root.gameObject;
            _heavyAttack = GetComponentInParent<EnemyHeavyAttack>();

            // IMPORTANTE: os callbacks de trigger só chegam ao GameObject que TEM o Collider.
            // Se o Collider trigger estiver num filho (ex.: HitPoint), liga relays aos filhos.
            BindChildTriggerRelays();

            if (!HasTriggerCollider())
                Debug.LogWarning($"[{nameof(EnemyWeaponHitbox)}] '{name}' não tem nenhum Collider em modo Trigger " +
                                 "nele ou nos filhos — a hitbox não vai causar dano. Adiciona um BoxCollider " +
                                 "(ou outro) com IsTrigger ativo na arma.", this);
            else if (debugLogs)
                Debug.Log($"[{nameof(EnemyWeaponHitbox)}] '{name}' pronta (dano {damage}, owner " +
                          $"'{_ownerObject.name}').");
        }

        private void OnDisable()
        {
            EndSwing();
        }

        // ---------------------------------------------------------------
        // DETEÇÃO (colliders trigger colocados manualmente na arma)
        // ---------------------------------------------------------------

        // Callbacks diretos: cobrem o caso do Collider trigger estar no MESMO GameObject que a hitbox.
        private void OnTriggerEnter(Collider other)
        {
            TryHit(other);
        }

        private void OnTriggerStay(Collider other)
        {
            // Cobre o caso da arma já estar sobreposta ao alvo quando o golpe começa.
            TryHit(other);
        }

        // ---------------------------------------------------------------
        // RELAY DE TRIGGERS DOS FILHOS (ex.: HitPoint)
        // ---------------------------------------------------------------

        /// <summary>Chamado pelo EnemyWeaponHitboxTriggerRelay num filho com Collider trigger.</summary>
        public void NotifyTriggerEnter(Collider other)
        {
            TryHit(other);
        }

        /// <summary>Chamado pelo EnemyWeaponHitboxTriggerRelay num filho com Collider trigger.</summary>
        public void NotifyTriggerStay(Collider other)
        {
            TryHit(other);
        }

        // Liga um relay a cada GameObject filho com Collider trigger, para os callbacks
        // chegarem à hitbox mesmo quando o Collider não está neste GameObject.
        private void BindChildTriggerRelays()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger || c.gameObject == gameObject) continue;

                EnemyWeaponHitboxTriggerRelay relay = c.GetComponent<EnemyWeaponHitboxTriggerRelay>();
                if (relay == null)
                    relay = c.gameObject.AddComponent<EnemyWeaponHitboxTriggerRelay>();

                relay.Bind(this);

                if (debugLogs)
                    Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Relay ligado ao trigger '{c.gameObject.name}'.", this);
            }
        }

        private void TryHit(Collider col)
        {
            if (col == null) return;

            if (!_active)
            {
                // Diagnóstico: há contacto com o alvo mas a janela está fechada
                // (falta o Animation Event WeaponHitboxEnable no clip, ou está fora da frame).
                if (debugLogs && _reportedWhileClosed.Add(col) && ResolveHealth(col) != null)
                    Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Contacto com '{col.name}' mas a janela de dano " +
                              "está FECHADA — falta o Animation Event WeaponHitboxEnable (ou a frame do golpe " +
                              "não coincide com o contacto).", this);
                return;
            }

            if (!MatchesTargetLayers(col))
            {
                if (debugLogs && ResolveHealth(col) != null)
                    Debug.Log($"[{nameof(EnemyWeaponHitbox)}] '{col.name}' (layer '{LayerMask.LayerToName(col.gameObject.layer)}') " +
                              "rejeitado pelo Target Layers.", this);
                return;
            }

            PlayerHealth health = ResolveHealth(col);
            if (health == null || !_alreadyHit.Add(health)) return;

            // Ponto de impacto aproximado (bounds do collider atingido vs. posição da arma).
            Vector3 hitPoint = col.bounds.ClosestPoint(transform.position);

            bool isHeavy = _heavyAttack != null && _heavyAttack.IsHeavyAttackActive;

            health.TakeDamage(damage, _ownerObject, isHeavy);

            // Som + VFX (faíscas) de impacto do escudo: a arma bateu no Player e ele está em block.
            if (health.IsBlocking)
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
            // Máscara vazia (Nothing) = aceitar qualquer collider que resolva para PlayerHealth.
            if (targetLayers == 0) return true;
            return (targetLayers.value & (1 << col.gameObject.layer)) != 0;
        }

        // ---------------------------------------------------------------
        // API PÚBLICA
        // ---------------------------------------------------------------

        /// <summary>Abre a janela de dano. Limpa a lista de alvos já atingidos.</summary>
        public void BeginSwing()
        {
            _alreadyHit.Clear();
            _reportedWhileClosed.Clear();
            _active = true;

            if (debugLogs)
                Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Janela de dano ABERTA ('{name}').", this);
        }

        /// <summary>Fecha a janela de dano. Pode ser chamado várias vezes sem efeitos secundários.</summary>
        public void EndSwing()
        {
            if (!_active && _reportedWhileClosed.Count == 0) return;
            _active = false;

            if (debugLogs)
                Debug.Log($"[{nameof(EnemyWeaponHitbox)}] Janela de dano FECHADA ('{name}').", this);
        }

        /// <summary>Altera o dano em tempo de execução (por exemplo, por tipo de ataque).</summary>
        public void SetDamage(float value)
        {
            damage = Mathf.Max(0f, value);
        }

        // ---------------------------------------------------------------
        // INTERNO
        // ---------------------------------------------------------------

        private bool HasTriggerCollider()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && colliders[i].isTrigger) return true;
            }
            return false;
        }

        private static PlayerHealth ResolveHealth(Collider col)
        {
            PlayerHealth health = col.GetComponentInParent<PlayerHealth>();

            if (health == null && col.attachedRigidbody != null)
                health = col.attachedRigidbody.GetComponentInChildren<PlayerHealth>();

            return health;
        }

        // ---------------------------------------------------------------
        // GIZMOS (setup: ver o volume real da hitbox na Scene view)
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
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
