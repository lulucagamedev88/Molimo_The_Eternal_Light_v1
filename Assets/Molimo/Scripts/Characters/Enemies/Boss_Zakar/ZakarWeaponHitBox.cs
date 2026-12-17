using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox da ESPADA do Zakar — réplica da EnemyWeaponHitbox com o PODER TOTAL
    /// do SFX e do VFX da espada. Vive na espada (objeto separado do Animator);
    /// como os Animation Events só disparam no GameObject do Animator, a ponte é
    /// o ZakarAnimationEventRelay, que encaminha para cá:
    ///   PlaySwooshSound / PlaySoundOneShot      -> SFX da espada (SoundData por evento)
    ///   PlaySwordSlashVFX / StopSwordSlashVFX   -> VFX do corte
    /// TODO o controlo de som/vfx da espada vive AQUI — removido do corpo do Zakar
    /// (ZakarBossController e ZakarAnimationEventRelay só encaminham).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Weapon Hit Box")]
    public class ZakarWeaponHitBox : EnemyWeaponHitbox
    {
        [Header("=== SFX da espada (depositado no SFXEnemiesContainer) ===")]
        [Tooltip("Sons de swoosh da espada. O evento PlaySwooshSound SEM parâmetro toca um aleatório deste array.")]
        [SerializeField] private SoundData[] swooshSounds = new SoundData[0];
        [Tooltip("Container do pool de SFX dos inimigos. Vazio = procura 'SFXEnemiesContainer' na cena. Fallback: AudioSource na própria espada.")]
        [SerializeField] private Transform sfxEnemiesContainer;

        [Header("=== VFX da espada ===")]
        [Tooltip("Trail/corte da espada (ParticleSystem). Vazio = replica em runtime o trail da espada da Kim (comportamento anterior do relay).")]
        [SerializeField] private ParticleSystem slashVfx;
        [Tooltip("SlashVFXController (cortes estilizados por índice — Simple Stylized Slash Pack 2). Vazio = procurado no Zakar (parent) e nos filhos.")]
        [SerializeField] private SlashVFXController slashController;

        private AudioSource fallbackAudioSource;
        private SFXPool sfxPool;
        private GameObject trailReplica;
        private ParticleSystem[] slashSystems;

        // ---------------------------------------------------------------
        // SFX
        // ---------------------------------------------------------------

        /// <summary>Animation Event (via relay): swoosh aleatório do Swoosh Sounds.</summary>
        public void PlaySwooshSound() => PlaySwooshSoundInternal(GetRandomSwoosh());

        /// <summary>Animation Event (via relay): swoosh específico no objectReferenceParameter do evento.</summary>
        public void PlaySwooshSound(SoundData sound) => PlaySwooshSoundInternal(sound);

        /// <summary>Animation Event (via relay): toca um SoundData específico (ex.: Z_Clash).</summary>
        public void PlaySoundOneShot(SoundData sound) => PlaySwooshSoundInternal(sound);

        private SoundData GetRandomSwoosh()
        {
            if (swooshSounds == null || swooshSounds.Length == 0) return null;
            return swooshSounds[UnityEngine.Random.Range(0, swooshSounds.Length)];
        }

        private void PlaySwooshSoundInternal(SoundData sound)
        {
            if (sound == null || sound.clip == null) return;

            // SFX depositado no SFXEnemiesContainer (pool 3D partilhado dos inimigos),
            // tocado na posição da espada — Hierarquia limpa e o som sobrevive ao boss.
            if (sfxPool == null) EnsureSfxPool();
            if (sfxPool != null)
            {
                sfxPool.Play(sound, transform.position);
                return;
            }

            // Fallback: sem SFXEnemiesContainer na cena, AudioSource próprio da espada.
            if (fallbackAudioSource == null)
            {
                fallbackAudioSource = GetComponent<AudioSource>();
                if (fallbackAudioSource == null)
                {
                    fallbackAudioSource = gameObject.AddComponent<AudioSource>();
                    fallbackAudioSource.playOnAwake = false;
                    fallbackAudioSource.spatialBlend = 1f;
                }
            }
            fallbackAudioSource.pitch = sound.GetPitch();
            fallbackAudioSource.minDistance = sound.minDistance;
            fallbackAudioSource.maxDistance = sound.maxDistance;
            fallbackAudioSource.PlayOneShot(sound.clip, sound.volume);
        }

        private void EnsureSfxPool()
        {
            if (sfxEnemiesContainer == null)
            {
                GameObject found = GameObject.Find("SFXEnemiesContainer");
                if (found != null) sfxEnemiesContainer = found.transform;
            }
            if (sfxEnemiesContainer == null) return;
            sfxPool = SFXPool.GetOrCreate(sfxEnemiesContainer);
        }

        // ---------------------------------------------------------------
        // VFX
        // ---------------------------------------------------------------

        /// <summary>Animation Event (via relay): inicia o VFX do corte da espada.</summary>
        public void PlaySwordSlashVFX()
        {
            if (!ResolveSlashSystems()) return;
            for (int i = 0; i < slashSystems.Length; i++)
            {
                if (slashSystems[i] == null) continue;
                slashSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                slashSystems[i].Play(true);
            }
        }

        /// <summary>Animation Event (via relay): para o VFX do corte da espada.</summary>
        public void StopSwordSlashVFX()
        {
            if (slashSystems == null) return;
            for (int i = 0; i < slashSystems.Length; i++)
                if (slashSystems[i] != null)
                    slashSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>Animation Event (via relay): corte ESTILIZADO por índice do array
        /// Golpes do SlashVFXController (ex.: 0 = diagonal, 1 = horizontal...).
        /// Caminho independente do trail ParticleSystem — usa o SlashCenter do Zakar.</summary>
        public void SpawnSlashByIndex(int index)
        {
            SlashVFXController controller = slashController != null ? slashController : ResolveSlashController();
            if (controller != null) controller.SpawnSlash(index);
        }

        private SlashVFXController ResolveSlashController()
        {
            if (slashController != null) return slashController;
            slashController = GetComponentInParent<SlashVFXController>();
            if (slashController == null)
                slashController = GetComponentInChildren<SlashVFXController>(true);
            return slashController;
        }

        /// <summary>
        /// Resolve os ParticleSystems do corte: usa o Slash Vfx atribuído no Inspector;
        /// sem atributo, replica em runtime o trail da espada da Kim (lógica que antes
        /// vivia no ZakarAnimationEventRelay).
        /// </summary>
        private bool ResolveSlashSystems()
        {
            if (slashSystems != null && slashSystems.Length > 0) return true;

            if (slashVfx != null)
            {
                // Instância dedicada parentada à espada: é um efeito PRESO à arma,
                // não um one-shot solto (não vai para o VFXEnemiesContainer).
                GameObject instance = Instantiate(slashVfx.gameObject, transform, false);
                instance.name = "Zakar_SlashVFX";
                slashSystems = instance.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < slashSystems.Length; i++)
                    slashSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return slashSystems.Length > 0;
            }

            return ResolveKimTrailReplica();
        }

        /// <summary>Clona o ParticleSystem real da espada da Kim (materiais/config originais)
        /// e prende-o à espada do Zakar. Guard de segurança: nunca cria uma segunda hitbox.</summary>
        private bool ResolveKimTrailReplica()
        {
            if (trailReplica != null && slashSystems != null && slashSystems.Length > 0)
                return true;

            WeaponHitBox[] playerWeapons = FindObjectsByType<WeaponHitBox>();
            for (int i = 0; i < playerWeapons.Length; i++)
            {
                WeaponHitBox playerWeapon = playerWeapons[i];
                if (playerWeapon == null || playerWeapon.GetComponentInParent<PlayerBrain>() == null)
                    continue;

                ParticleSystem playerTrail = playerWeapon.SwordTrail;
                if (playerTrail == null) continue;

                trailReplica = Instantiate(playerTrail.gameObject, transform, false);
                trailReplica.name = "Zakar_PlayerSwordTrail_Replica";
                trailReplica.transform.localRotation = playerWeapon.SwordTrailBaseRotation;
                ParticleSystemRenderer sourceRenderer = playerTrail.GetComponent<ParticleSystemRenderer>();
                ParticleSystemRenderer replicaRenderer = trailReplica.GetComponent<ParticleSystemRenderer>();
                if (sourceRenderer != null && replicaRenderer != null)
                    replicaRenderer.flip = playerWeapon.SwordTrailBaseFlip;

                // Normalmente o trail é um filho dedicado. Se estiver no próprio objeto
                // da WeaponHitBox da Kim, remove da cópia os componentes de combate:
                // queremos apenas o ParticleSystem visual, nunca uma segunda hitbox.
                WeaponHitBox copiedWeapon = trailReplica.GetComponent<WeaponHitBox>();
                if (copiedWeapon != null) Destroy(copiedWeapon);
                Collider[] copiedColliders = trailReplica.GetComponents<Collider>();
                for (int j = 0; j < copiedColliders.Length; j++)
                {
                    copiedColliders[j].enabled = false;
                    Destroy(copiedColliders[j]);
                }

                slashSystems = trailReplica.GetComponentsInChildren<ParticleSystem>(true);
                for (int j = 0; j < slashSystems.Length; j++)
                    slashSystems[j].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return slashSystems.Length > 0;
            }

            return false;
        }

        private void OnDisable()
        {
            StopSwordSlashVFX();
        }
    }
}
