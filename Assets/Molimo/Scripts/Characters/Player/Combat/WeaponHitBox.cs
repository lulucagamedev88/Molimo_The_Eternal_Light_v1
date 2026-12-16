using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace MolimoByLulucaGameDev
{

    [System.Serializable]

    public class SwordImpactSoundData
    {
        [Tooltip("Identificador used in the Animation Event SwordImpact(string) (ex: Flesh, Metal, Stone, Wood)")]
        public string impactName;

        [Tooltip("variations of SoundData is this tipo of impact")]
        public SoundData[] sounds;
    }

    [RequireComponent(typeof(Collider))]
    public class WeaponHitBox : MonoBehaviour, ISwordClashContactHandler
    {

        [Header("settings of the attack")]
        [SerializeField] private float defaultDamage = 20f;
        [SerializeField] private float defaultKnockbackDistance = 0.5f;

        [Tooltip("FAILSAFE: fecha the window of hit if the DisableHit() never chegar (attack cancelado the middle). " +
                 "0 = desativado.")]
        [SerializeField] private float hitWindowSafetyTimeout = 1f;

        [Header("Filtros")]
        [SerializeField] private LayerMask breakableLayerMask;
        [SerializeField] private LayerMask enemyLayerMask;

        [Header("VFX — Trail da Espada")]
        [Tooltip("Rastro da lâmina, controlado pelos Animation Events (PlaySwordTrailHorizontal/Vertical/Reverse).")]
        [SerializeField] private ParticleSystem swordTrail;

        [SerializeField] private VFXOrientation defaultTrailOrientation = VFXOrientation.Horizontal;

        [Header("VFX — Impacto")]
        [Tooltip("Prefab de impacto (faíscas) instanciado ao acertar um alvo, um objeto quebrável ou no clash.")]
        [SerializeField] private GameObject impactPrefab;

        [Tooltip("Layers que disparam o VFX de impacto ao acertar. Vazio = nunca mostra impacto.")]
        [SerializeField] private LayerMask impactLayerMask;

        [Tooltip("Ponto fixo de impacto (opcional). Se vazio, usa o ponto mais próximo do alvo.")]
        [SerializeField] private Transform impactPointTransform;

        [Tooltip("Pai dos VFX instanciados. Vazio = procura 'VFX Container' na cena.")]
        [SerializeField] private Transform vfxContainer;

        [Header("SFX — Espada")]
        [Tooltip("Som de swing da espada.")]
        [SerializeField] private SoundData[] swingSounds;

        [Tooltip("Sons de impacto da lâmina, chamados por nome via Animation Event SwordImpact(string) (ex: Flesh, Metal, Stone, Wood).")]
        [SerializeField] private List<SwordImpactSoundData> swordImpactSounds = new List<SwordImpactSoundData>();

        [Tooltip("Som do clash de espadas, tocado no ponto de contato.")]
        [SerializeField] private SoundData[] clashSounds;

        [Tooltip("Container dos sons (Player_SFX). Se vazio, é localizado/criado na raiz compartilhada com o PlayerSoundController.")]
        [SerializeField] private Transform sfxContainer;

        [Tooltip("Se ativo, o som de swing toca ao abrir a hitbox. Desligue se usar o Animation Event 'PlaySwingSound'.")]
        [SerializeField] private bool autoPlaySwingOnHitOpen = true;

        [Header("Clash")]
        [SerializeField] private string clashTriggerName = "Clash";
        [SerializeField] private string clashStateName = "K_Clash_01";
        [SerializeField] private bool requireBothAttacking = true;
        [SerializeField, Min(0f)] private float clashCooldown = 0.5f;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private PlayerMovement playerMovement;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        public enum VFXOrientation { Horizontal, Vertical }

        // Exposto apenas para permitir que bosses reutilizem exatamente o mesmo trail da Kim.
        public ParticleSystem SwordTrail => swordTrail;
        public Quaternion SwordTrailBaseRotation => _swordTrailBaseRotation;
        public Vector3 SwordTrailBaseFlip => _swordTrailBaseFlip;

        private Collider _col;
        private SFXPool _sfxPool;
        private PlayerHaptics _haptics;
        private ParticleSystemRenderer _swordTrailRenderer;
        private Quaternion _swordTrailBaseRotation;
        private Vector3 _swordTrailBaseFlip;
        private float _lastClashTime = -Mathf.Infinity;
        private int _clashTriggerHash;
        private int _clashStateHash;

        private bool _isHitWindowActive;
        private float _hitWindowOpenTime;
        private float _currentDamage;
        private float _currentKnockbackDistance;

        private readonly HashSet<Object> _hitTargetsThisAttack = new HashSet<Object>();
        private readonly Dictionary<string, SoundData[]> _swordImpactLookup = new Dictionary<string, SoundData[]>();

        private void Awake()
        {
            _col = GetComponent<Collider>();
            if (_col != null)
            {
                _col.isTrigger = true;
                _col.enabled = false;
            }

            _currentDamage = defaultDamage;
            _currentKnockbackDistance = defaultKnockbackDistance;

            EnsureSFXContainer();
            EnsureVFXContainer();
            BuildSwordImpactLookup();
            InitializeSwordTrail();
            BindClashRelays();

            _clashTriggerHash = Animator.StringToHash(clashTriggerName);
            _clashStateHash = Animator.StringToHash(clashStateName);
            if (impulseSource == null) impulseSource = GetComponentInChildren<CinemachineImpulseSource>(true);
            if (playerMovement == null) playerMovement = GetComponentInParent<PlayerMovement>();
        }


        private void Start()
        {
            PreloadAndWarmupSounds();
        }

        private void Update()
        {
            if (!_isHitWindowActive || hitWindowSafetyTimeout <= 0f) return;
            if (Time.time - _hitWindowOpenTime <= hitWindowSafetyTimeout) return;

            if (debugLogs)
                Debug.LogWarning("[WeaponHitBox] window of hit closed by safety timeout (DisableHit not chegou).", this);

            DisableHit();
        }

        private void OnDisable()
        {

            if (_isHitWindowActive) DisableHit();
            DisableSwordTrail();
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

        private void EnsureSFXPool()
        {
            if (_sfxPool != null) return;
            EnsureSFXContainer();
            if (sfxContainer == null) return;
            _sfxPool = SFXPool.GetOrCreate(sfxContainer);
        }

        private void PreloadAndWarmupSounds()
        {
            List<SoundData> allSounds = new List<SoundData>();

            if (swingSounds != null) allSounds.AddRange(swingSounds);
            if (clashSounds != null) allSounds.AddRange(clashSounds);

            if (swordImpactSounds != null)
            {
                for (int i = 0; i < swordImpactSounds.Count; i++)
                {
                    SwordImpactSoundData entry = swordImpactSounds[i];
                    if (entry != null && entry.sounds != null)
                        allSounds.AddRange(entry.sounds);
                }
            }

            if (allSounds.Count == 0) return;

            SoundData[] soundArray = allSounds.ToArray();
            SFXPool.Preload(soundArray);

            EnsureSFXPool();
            _sfxPool?.Warmup(soundArray);
        }

        private void EnsureVFXContainer()
        {
            if (vfxContainer != null) return;

            GameObject found = GameObject.Find("VFX Container");
            if (found != null) vfxContainer = found.transform;
        }

        private static string NormalizeKey(string key)
        {
            return key.ToLowerInvariant().Replace(" ", "").Replace("_", "").Trim();
        }

        private void BuildSwordImpactLookup()
        {
            _swordImpactLookup.Clear();
            if (swordImpactSounds == null) return;

            for (int i = 0; i < swordImpactSounds.Count; i++)
            {
                SwordImpactSoundData data = swordImpactSounds[i];
                if (data == null || string.IsNullOrEmpty(data.impactName) || data.sounds == null) continue;

                string key = NormalizeKey(data.impactName);
                if (!_swordImpactLookup.ContainsKey(key)) _swordImpactLookup.Add(key, data.sounds);
            }
        }

        #region Hitbox Events

        public void SetCustomDamage(float damage) => _currentDamage = damage;
        /// <summary>true enquanto a janela de hit do Player está aberta (usado pela lógica de Clash integrada no próprio WeaponHitBox).</summary>
        public bool IsHitWindowActive => _isHitWindowActive;

        public void SetKnockbackDistance(float dist) => _currentKnockbackDistance = dist;

        public void EnableHit() => OpenHitWindow();

        public void EnableHitWithKnockback(float knockbackDistance)
        {
            _currentKnockbackDistance = Mathf.Max(0f, knockbackDistance);
            OpenHitWindow();
        }

        private void OpenHitWindow()
        {
            _isHitWindowActive = true;
            _hitWindowOpenTime = Time.time;
            _hitTargetsThisAttack.Clear();
            if (_col != null) _col.enabled = true;

            if (autoPlaySwingOnHitOpen) PlaySwingSound();
        }

        public void DisableHit()
        {
            _isHitWindowActive = false;
            _hitTargetsThisAttack.Clear();
            if (_col != null) _col.enabled = false;
            _currentDamage = defaultDamage;
            _currentKnockbackDistance = defaultKnockbackDistance;
        }
        #endregion

        #region VFX Events

        public void SlashVFX(string vfxName)
        {
            if (string.IsNullOrEmpty(vfxName)) return;

            if (debugLogs) Debug.Log($"[WeaponHitBox] SlashVFX '{vfxName}' → trail da espada.", this);

            EnableSwordTrail();
        }
        #endregion

        #region Impact VFX

        public void PlayImpact(Vector3 impactPoint, Quaternion rotation, int targetLayer)
        {
            if (impactPrefab == null) return;

            if (!IsOnLayer(impactLayerMask, targetLayer))
            {
                if (debugLogs) Debug.Log($"[WeaponHitBox] impacto ignorado: layer {targetLayer} não está no impactLayerMask.", this);
                return;
            }

            SpawnImpact(impactPoint, rotation);
        }

        public void PlayImpact()
        {
            if (impactPrefab == null)
            {
                if (debugLogs) Debug.LogWarning("[WeaponHitBox] PlayImpact ignorado: impactPrefab não atribuído no Inspector.", this);
                return;
            }

            Vector3 position = impactPointTransform != null ? impactPointTransform.position : transform.position;
            SpawnImpact(position, transform.rotation);
            if (debugLogs) Debug.Log($"[WeaponHitBox] faísca de impacto instanciada em {position}.", this);
        }

        private void SpawnImpact(Vector3 position, Quaternion rotation)
        {
            GameObject spawned = Instantiate(impactPrefab, position, rotation);

            if (vfxContainer != null)
                spawned.transform.SetParent(vfxContainer, true);

            ParticleSystem ps = spawned.GetComponentInChildren<ParticleSystem>();
            float destroyDelay = (ps != null) ? ps.main.duration + ps.main.startLifetime.constantMax : 2f;
            Destroy(spawned, destroyDelay);
        }
        #endregion

        #region Sound API

        public void PlaySwingSound() => PlayRandomSound(swingSounds, transform.position);

        public void SwordImpact(string impactName)
        {
            if (string.IsNullOrEmpty(impactName))
            {
                if (debugLogs) Debug.LogWarning("[WeaponHitBox] the campo String of SwordImpact is empty!", this);
                return;
            }

            if (!_swordImpactLookup.TryGetValue(NormalizeKey(impactName), out SoundData[] sounds) || sounds == null || sounds.Length == 0)
            {
                if (debugLogs) Debug.LogWarning($"[WeaponHitBox] none sound of SwordImpact found is '{impactName}'!", this);
                return;
            }

            Vector3 spawnPos = impactPointTransform != null ? impactPointTransform.position : transform.position;
            PlayRandomSound(sounds, spawnPos);
        }

        private void PlayRandomSound(SoundData[] soundArray, Vector3 spawnPosition)
        {
            if (soundArray == null || soundArray.Length == 0) return;

            SoundData soundData = soundArray[Random.Range(0, soundArray.Length)];
            if (soundData == null || soundData.GetClip() == null) return;

            EnsureSFXPool();
            if (_sfxPool == null) return;

            _sfxPool.Play(soundData, spawnPosition);
        }
        #endregion

        #region Sword Trail
        private void InitializeSwordTrail()
        {
            if (swordTrail == null) return;
            _swordTrailRenderer = swordTrail.GetComponent<ParticleSystemRenderer>();
            _swordTrailBaseRotation = swordTrail.transform.localRotation;
            if (_swordTrailRenderer != null) _swordTrailBaseFlip = _swordTrailRenderer.flip;
            swordTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void EnableSwordTrail() => EnableSwordTrail(defaultTrailOrientation, false);

        public void EnableSwordTrail(VFXOrientation orientation, bool reverse)
        {
            if (swordTrail == null || _swordTrailRenderer == null) return;
            float angle = orientation == VFXOrientation.Vertical ? 90f : 0f;
            swordTrail.transform.localRotation = Quaternion.Euler(0f, 0f, angle) * _swordTrailBaseRotation;
            Vector3 flip = _swordTrailBaseFlip;
            if (reverse)
            {
                if (orientation == VFXOrientation.Horizontal) flip.x = _swordTrailBaseFlip.x >= 0.5f ? 0f : 1f;
                else flip.y = _swordTrailBaseFlip.y >= 0.5f ? 0f : 1f;
            }
            _swordTrailRenderer.flip = flip;
            swordTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            swordTrail.Play(true);
        }

        public void DisableSwordTrail()
        {
            if (swordTrail != null) swordTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        #endregion

        #region Sword Clash
        private void BindClashRelays()
        {
            // IMPORTANTE: incluir o collider do PRÓPRIO GameObject. No rig da Kim o único
            // trigger da espada vive no mesmo objeto deste WeaponHitBox — saltá-lo deixava a
            // espada SEM SwordClashRelay e o lado do Player do Clash nunca disparava
            // (sem anim K_Clash_01, sem som/shake/pushback). O lado do enemy não salta
            // o dele, por isso este desvio assimétrico era exatamente o bug.
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger) continue;
                SwordClashRelay relay = c.GetComponent<SwordClashRelay>();
                if (relay == null) relay = c.gameObject.AddComponent<SwordClashRelay>();
                relay.Bind(this);
            }
        }

        public void ReportWeaponContact(GameObject selfWeapon, Collider other)
        {
            if (other == null || Time.time - _lastClashTime < clashCooldown) return;
            EnemyWeaponHitbox enemyHit = other.GetComponentInParent<EnemyWeaponHitbox>();
            if (enemyHit == null || !enemyHit.CanClash) return;
            if (requireBothAttacking && !(_isHitWindowActive && enemyHit.IsActive)) return;
            _lastClashTime = Time.time;
            Vector3 point = ComputeClashPoint(selfWeapon, other);
            PlayClashSoundAt(point);
            if (impulseSource != null) impulseSource.GenerateImpulseAt(point, Vector3.one);
            if (playerMovement != null) playerMovement.ApplyClashPushback(enemyHit.transform.root.position);
            Animator ownerAnimator = GetComponentInParent<Animator>();
            if (ownerAnimator != null)
            {
                ownerAnimator.SetTrigger(_clashTriggerHash);
                StartCoroutine(ClashWatchdog(ownerAnimator));
            }
            GetComponentInParent<IClashInterruptible>()?.InterruptAttack();
            if (debugLogs) Debug.Log("[WeaponHitBox] CLASH em " + point + ".", this);
        }

        private static Vector3 ComputeClashPoint(GameObject selfWeapon, Collider other)
        {
            Collider own = selfWeapon != null ? selfWeapon.GetComponent<Collider>() : null;
            return own != null ? (own.bounds.center + other.bounds.center) * 0.5f
                : ((selfWeapon != null ? selfWeapon.transform.position : other.transform.position) + other.bounds.center) * 0.5f;
        }

        private void PlayClashSoundAt(Vector3 point)
        {
            if (clashSounds == null || clashSounds.Length == 0) return;
            SoundData sound = clashSounds[Random.Range(0, clashSounds.Length)];
            if (sound == null || sound.GetClip() == null) return;
            EnsureSFXPool();
            _sfxPool?.Play(sound, point);
        }

        private IEnumerator ClashWatchdog(Animator ownerAnimator)
        {
            yield return null;
            yield return null;
            if (ownerAnimator == null) yield break;
            AnimatorStateInfo current = ownerAnimator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo next = ownerAnimator.IsInTransition(0) ? ownerAnimator.GetNextAnimatorStateInfo(0) : current;
            if (current.shortNameHash == _clashStateHash || next.shortNameHash == _clashStateHash) yield break;
            ownerAnimator.ResetTrigger(_clashTriggerHash);
            ownerAnimator.Play(_clashStateHash, 0, 0f);
        }
        #endregion

        #region Hit Handling
        private void OnTriggerEnter(Collider other) => ProcessTrigger(other);
        private void OnTriggerStay(Collider other) => ProcessTrigger(other);

        private void ProcessTrigger(Collider other)
        {
            if (!_isHitWindowActive || other == null) return;
            int otherLayer = other.gameObject.layer;

            if (IsOnLayer(enemyLayerMask, otherLayer)) HandleDamageableHit(other);
            else if (IsOnLayer(breakableLayerMask, otherLayer)) HandleBreakableHit(other);
        }

        private void HandleDamageableHit(Collider other)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();

            Object hitKey = GetHitKey(target as Object, other);
            if (!TryHit(hitKey, other, out _)) return;

            target?.TakeDamage(_currentDamage, _currentKnockbackDistance);

            ApplyKnockbackTo(other);

            if (_haptics == null) _haptics = GetComponentInParent<PlayerHaptics>(true);
            _haptics?.PlayHitLight();
        }

        private void ApplyKnockbackTo(Collider other)
        {
            if (_currentKnockbackDistance <= 0f) return;

            // O DashAttack do Zakar é uma investida comprometida: não recebe recuo do Player.
            ZakarBossController zakar = other.GetComponentInParent<ZakarBossController>();
            if (zakar != null && !zakar.CanReceivePlayerKnockback) return;

            IKnockbackReceiver receiver = other.GetComponentInParent<IKnockbackReceiver>();
            if (receiver == null) return;

            Transform attacker = transform.root;
            Vector3 dir = ((Component)receiver).transform.position - attacker.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = attacker.forward;

            receiver.ApplyKnockback(dir, _currentKnockbackDistance, 0f);
        }

        private void HandleBreakableHit(Collider other)
        {
            BreakableBox box = other.GetComponentInParent<BreakableBox>();

            Object hitKey = GetHitKey(box, other);
            if (!TryHit(hitKey, other, out Vector3 spawnPoint)) return;

            if (box != null) box.TakeDamage(_currentDamage, spawnPoint);
            else Destroy(other.gameObject);

            if (_haptics == null) _haptics = GetComponentInParent<PlayerHaptics>(true);
            _haptics?.PlayHitLight();
        }

        private bool TryHit(Object hitKey, Collider other, out Vector3 spawnPoint)
        {
            spawnPoint = Vector3.zero;
            if (hitKey == null || _hitTargetsThisAttack.Contains(hitKey)) return false;

            spawnPoint = impactPointTransform != null
                ? impactPointTransform.position
                : GetSafeImpactPoint(other);

            _hitTargetsThisAttack.Add(hitKey);

            PlayImpact(spawnPoint, Quaternion.identity, other.gameObject.layer);
            return true;
        }

        private static Object GetHitKey(Object preferred, Collider other)
        {
            if (preferred != null) return preferred;
            return other.attachedRigidbody != null ? (Object)other.attachedRigidbody : other.transform.root;
        }

        private Vector3 GetSafeImpactPoint(Collider other)
        {
            try { return other.ClosestPoint(transform.position); }
            catch { return other.transform.position; }
        }

        private static bool IsOnLayer(LayerMask mask, int layer) => (mask.value & (1 << layer)) != 0;
        #endregion
    }
}
