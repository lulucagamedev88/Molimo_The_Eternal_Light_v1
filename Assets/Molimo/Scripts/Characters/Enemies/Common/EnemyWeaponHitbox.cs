using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox reutilizável para armas corpo a corpo de inimigos (lâminas, machados, etc.).
    ///
    /// Colocar num filho do osso da arma. A caixa de deteção acompanha a Transform da arma
    /// e só causa dano enquanto estiver ativa (BeginSwing até EndSwing).
    /// Cada alvo é atingido no máximo UMA vez por golpe.
    ///
    /// A deteção usa Physics.OverlapBox no FixedUpdate: não precisa de Rigidbody nem de
    /// collider trigger na arma, e não depende da Layer Collision Matrix.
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

        [Header("Forma da hitbox (espaço local deste objeto)")]
        [Tooltip("Centro da caixa, relativo a este objeto.")]
        [SerializeField] private Vector3 center = Vector3.zero;

        [Tooltip("Tamanho da caixa (X = largura, Y = altura, Z = comprimento), antes da escala do objeto.")]
        [SerializeField] private Vector3 size = new Vector3(0.3f, 0.3f, 1.2f);

        [Header("Dano")]
        [Tooltip("Dano aplicado a cada alvo atingido.")]
        [Min(0f)][SerializeField] private float damage = 10f;

        [Tooltip("Layers que podem ser atingidas (normalmente só a layer do Player).")]
        [SerializeField] private LayerMask targetLayers;

        [Tooltip("Se ativo, também deteta colliders marcados como Trigger.")]
        [SerializeField] private bool includeTriggers;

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

        private const int MaxOverlaps = 16;

        private readonly Collider[] _buffer = new Collider[MaxOverlaps];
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
        }

        private void OnDisable()
        {
            EndSwing();
        }

        private void FixedUpdate()
        {
            if (!_active) return;

            Transform t = transform;
            Vector3 worldCenter = t.TransformPoint(center);

            QueryTriggerInteraction triggers = includeTriggers
                ? QueryTriggerInteraction.Collide
                : QueryTriggerInteraction.Ignore;

            int count = Physics.OverlapBoxNonAlloc(worldCenter, GetHalfExtents(), _buffer, t.rotation, targetLayers, triggers);

            for (int i = 0; i < count; i++)
            {
                Collider col = _buffer[i];
                if (col == null) continue;

                PlayerHealth health = ResolveHealth(col);
                if (health == null || !_alreadyHit.Add(health)) continue;

                health.TakeDamage(damage, _ownerObject);
                Hit?.Invoke(health, col.bounds.ClosestPoint(worldCenter));
            }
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

        private Vector3 GetHalfExtents()
        {
            Vector3 scale = transform.lossyScale;

            return new Vector3(
                Mathf.Abs(size.x * scale.x),
                Mathf.Abs(size.y * scale.y),
                Mathf.Abs(size.z * scale.z)) * 0.5f;
        }

        private static PlayerHealth ResolveHealth(Collider col)
        {
            PlayerHealth health = col.GetComponentInParent<PlayerHealth>();

            if (health == null && col.attachedRigidbody != null)
                health = col.attachedRigidbody.GetComponentInChildren<PlayerHealth>();

            return health;
        }

        // ---------------------------------------------------------------
        // GIZMOS
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            Transform t = transform;

            Gizmos.matrix = Matrix4x4.TRS(t.TransformPoint(center), t.rotation, Vector3.one);
            Gizmos.color = _active ? Color.red : new Color(1f, 0.6f, 0f, 1f);
            Gizmos.DrawWireCube(Vector3.zero, GetHalfExtents() * 2f);
        }
    }
}