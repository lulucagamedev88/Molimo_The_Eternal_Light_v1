using Unity.Cinemachine;
using UnityEngine;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// FEEDBACK do escudo do Player: SFX de impacto + VFX de faíscas (Sparks) quando
    /// o escudo recebe um impacto durante o block. Antes "ShieldSoundController" —
    /// renomeado porque agora também controla a VFX da Shield.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public class ShieldFeedbackController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("PlayerCombat consultado para saber se o Player está em Block. if empty, is searched automaticamente.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Container of the sounds (Player_SFX). if empty, is localizado/created in the root shared com o PlayerSoundController.")]
        [SerializeField] private Transform sfxContainer;

        [Header("Shield Impact VFX (elemento +)")]
        [Tooltip("Particle Systems de faíscas (Sparks) tocados a cada impacto no escudo durante o block. " +
                 "Cada impacto faz Stop (não acumular/loop) + Play.")]
        [SerializeField] private ParticleSystem[] impactVFX;

        [Tooltip("Move o Particle System para o ponto de impacto ao tocar (desligue se o VFX " +
                 "estiver preso a um osso do escudo e quiseres que fique lá).")]
        [SerializeField] private bool moveVFXToImpactPoint = true;

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("Componente CinemachineImpulseSource no escudo (no mesmo GameObject deste componente). " +
                 "Gera o tremor da câmara em cada impacto durante o block. Se ficar vazio, é resolvido " +
                 "automaticamente neste GameObject.")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Header("Shield Impact (elemento +)")]
        [Tooltip("Variações de som de impacto no escudo. Só toca quando o Player está em Block.")]
        [SerializeField] private SoundData[] shieldImpactSounds;

        [Header("Filtros")]
        [Tooltip("Layers que podem tocar o som de impacto (inimigos). vazio = qualquer collider que tocar no escudo.")]
        [SerializeField] private LayerMask enemyLayerMask;

        [Header("Regras de Reprodução")]
        [Tooltip("Só toca quando o Player está em Block (combat.IsBlocking). Desligue para tocar sempre que algo tocar no escudo.")]
        [SerializeField] private bool onlyWhenBlocking = true;

        [Tooltip("Intervalo mínimo entre impactos (segundos). Evita spam quando o inimigo desliza contra o escudo.")]
        [SerializeField, Min(0f)] private float minIntervalBetweenSounds = 0.08f;

        [Header("Settings Gerais")]
        [Tooltip("Carrega os clips in memory in the Start (elimina hitch of the 1.º Play).")]
        [SerializeField] private bool preloadClipsOnStart = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private SFXPool _sfxPool;
        private float _lastPlayTime = -Mathf.Infinity;

        private void Awake()
        {
            if (combat == null) combat = GetComponentInParent<PlayerCombat>();
            if (combat == null) combat = GetComponentInChildren<PlayerCombat>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void Start()
        {
            if (!preloadClipsOnStart) return;

            if (shieldImpactSounds == null) return;

            for (int i = 0; i < shieldImpactSounds.Length; i++)
                shieldImpactSounds[i]?.GetClip();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null) return;

            Vector3 point = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;

            ProcessContact(collision.collider, point);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;

            Vector3 point = SupportsClosestPoint(other)
                ? other.ClosestPoint(transform.position)
                // MeshCollider não convexo (ex.: cenário) não suporta ClosestPoint — o Unity
                // LOGA um erro (não lança exceção, por isso o try/catch antigo nunca apanha).
                // bounds.ClosestPoint funciona com qualquer collider e chega para posicionar o som 3D.
                : other.bounds.ClosestPoint(transform.position);

            ProcessContact(other, point);
        }

        private static bool SupportsClosestPoint(Collider col)
        {
            if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
                return true;

            return col is MeshCollider mesh && mesh.convex;
        }

        private void ProcessContact(Collider other, Vector3 impactPoint)
        {
            if (onlyWhenBlocking && (combat == null || !combat.IsBlocking))
                return;

            if (!IsAllowedLayer(other.gameObject.layer))
                return;

            if (Time.time - _lastPlayTime < minIntervalBetweenSounds)
                return;

            _lastPlayTime = Time.time;

            if (debugLogs)
                Debug.Log($"[ShieldFeedbackController] ShieldImpact → {other.name} (Blocking={combat != null && combat.IsBlocking})", this);

            PlayImpactVFX(impactPoint);
            PlayRandomSound(impactPoint);
            PlayImpactShake();
        }

        private bool IsAllowedLayer(int layer)
        {
            return enemyLayerMask.value == 0 || (enemyLayerMask.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// Toca o som + VFX de impacto do escudo quando a EnemyWeaponHitbox de um inimigo bate no
        /// escudo do Player (a hitbox chama este método em runtime — não precisa de Animation Events).
        /// O chamador já validou o block, por isso aqui NÃO se consulta IsBlocking nem a layer mask.
        /// </summary>
        public void PlayBlockedImpact(Vector3 impactPoint)
        {
            if (Time.time - _lastPlayTime < minIntervalBetweenSounds)
                return;

            _lastPlayTime = Time.time;

            if (debugLogs)
                Debug.Log($"[ShieldFeedbackController] ShieldImpact via EnemyWeaponHitbox (block ativo) em {impactPoint}", this);

            PlayImpactVFX(impactPoint);
            PlayRandomSound(impactPoint);
            PlayImpactShake();
        }

        // ---------------------------------------------------------------
        // CAMERA SHAKE (Cinemachine Impulse)
        // ---------------------------------------------------------------

        /// <summary>
        /// Gera o tremor da câmara via CinemachineImpulseSource (no escudo) em cada impacto.
        /// Chamado automaticamente nos impactos durante o block, mas também pode ser usado
        /// por Animation Events. A câmara ativa precisa de um CinemachineImpulseListener.
        /// </summary>
        public void PlayImpactShake()
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse();
        }

        // ---------------------------------------------------------------
        // VFX DO ESCUDO (Sparks) — também disponível para Animation Events
        // ---------------------------------------------------------------

        /// <summary>
        /// Liga as faíscas (Sparks) do escudo: Stop (para não acumular/loop) + Play em cada
        /// Particle System. Chamada automaticamente nos impactos durante o block, mas também
        /// pode ser usada por Animation Events (com o ponto de impacto aproximado).
        /// </summary>
        public void PlayImpactVFX(Vector3 impactPoint)
        {
            if (impactVFX == null) return;

            for (int i = 0; i < impactVFX.Length; i++)
            {
                ParticleSystem ps = impactVFX[i];
                if (ps == null) continue;

                if (moveVFXToImpactPoint)
                    ps.transform.position = impactPoint;

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }

        /// <summary>Desliga as faíscas do escudo (Stop + Clear). Disponível para Animation Events.</summary>
        public void StopImpactVFX()
        {
            if (impactVFX == null) return;

            for (int i = 0; i < impactVFX.Length; i++)
                impactVFX[i]?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void PlayRandomSound(Vector3 spawnPosition)
        {
            if (shieldImpactSounds == null || shieldImpactSounds.Length == 0) return;

            SoundData soundData = shieldImpactSounds[Random.Range(0, shieldImpactSounds.Length)];
            if (soundData == null || soundData.GetClip() == null) return;

            EnsureSFXPool();
            if (_sfxPool == null) return;

            _sfxPool.Play(soundData, spawnPosition);
        }

        private void EnsureSFXPool()
        {
            if (_sfxPool != null) return;
            EnsureSFXContainer();
            if (sfxContainer == null) return;
            _sfxPool = SFXPool.GetOrCreate(sfxContainer);
        }

        private void EnsureSFXContainer()
        {
            if (sfxContainer != null) return;

            Transform root = transform.root;
            Transform found = root.Find("Player_SFX");

            if (found != null)
            {
                sfxContainer = found;
            }
            else if (root != transform)
            {
                var go = new GameObject("Player_SFX");
                go.transform.SetParent(root, false);
                sfxContainer = go.transform;
            }
        }
    }
}
