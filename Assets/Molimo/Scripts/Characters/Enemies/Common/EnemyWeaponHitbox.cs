using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox reutilizável para armas corpo a corpo de inimigos (lâminas, machados, etc.).
    ///
    /// Colocar num filho do osso da arma, juntamente com um Collider em modo Trigger
    /// (desenhado manualmente por quem configura a arma — o tamanho/forma vem desse Collider).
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
        [Tooltip("Inimigo dono da arma. É enviado ao PlayerHealth como origem do dano. Se vazio, usa a raiz deste objeto.")]
        [SerializeField] private Transform owner;

        [Header("Dano")]
        [Tooltip("Dano aplicado a cada alvo atingido.")]
        [Min(0f)][SerializeField] private float damage = 10f;

        [Tooltip("Layers que podem ser atingidas (normalmente só a layer do Player). " +
                 "Se ficar em Nothing, qualquer collider que tenha PlayerHealth pode ser atingido.")]
        [SerializeField] private LayerMask targetLayers;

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

        private GameObject _ownerObject;
        private bool _active;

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

            if (!HasTriggerCollider())
                Debug.LogWarning($"[{nameof(EnemyWeaponHitbox)}] '{name}' não tem nenhum Collider em modo Trigger " +
                                 "nele ou nos filhos — a hitbox não vai causar dano.", this);
        }

        private void OnDisable()
        {
            EndSwing();
        }

        // ---------------------------------------------------------------
        // DETEÇÃO (colliders trigger colocados manualmente na arma)
        // ---------------------------------------------------------------

        private void OnTriggerEnter(Collider other)
        {
            TryHit(other);
        }

        private void OnTriggerStay(Collider other)
        {
            // Cobre o caso da arma já estar sobreposta ao alvo quando o golpe começa.
            TryHit(other);
        }

        private void TryHit(Collider col)
        {
            if (!_active) return;
            if (col == null) return;
            if (!MatchesTargetLayers(col)) return;

            PlayerHealth health = ResolveHealth(col);
            if (health == null || !_alreadyHit.Add(health)) return;

            health.TakeDamage(damage, _ownerObject);
            Hit?.Invoke(health, col.bounds.ClosestPoint(transform.position));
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
            _active = true;
        }

        /// <summary>Fecha a janela de dano. Pode ser chamado várias vezes sem efeitos secundários.</summary>
        public void EndSwing()
        {
            _active = false;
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
    }
}
