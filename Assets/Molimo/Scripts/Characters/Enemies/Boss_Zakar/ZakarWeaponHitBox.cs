using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Hitbox da ESPADA do Zakar — réplica da EnemyWeaponHitbox com o PODER TOTAL
    /// do SFX da espada e o encaminhamento do VFX estilizado. Vive na espada
    /// (objeto separado do Animator); como os Animation Events só disparam no
    /// GameObject do Animator, a ponte é o ZakarAnimationEventRelay:
    ///   PlaySwooshSound / PlaySoundOneShot  -> SFX da espada (SoundData por evento)
    ///   PlaySlashByIndex                    -> corte estilizado do SlashVFXController
    /// NOTA: o VFX da espada é o SlashVFXController (cortes estilizados +
    /// SlashCenter) — NÃO há mais trail ParticleSystem nem réplica da Kim aqui.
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

        [Header("=== VFX da espada (cortes estilizados) ===")]
        [Tooltip("SlashVFXController (cortes estilizados por índice — Simple Stylized Slash Pack 2). Vazio = procurado no Zakar (parent) e nos filhos.")]
        [SerializeField] private SlashVFXController slashController;

        private AudioSource fallbackAudioSource;
        private SFXPool sfxPool;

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
        // VFX (cortes estilizados via SlashVFXController)
        // ---------------------------------------------------------------

        /// <summary>Animation Event (via relay): corte ESTILIZADO por índice do array
        /// Golpes do SlashVFXController (ex.: 0 = diagonal, 1 = horizontal...).
        /// Usa o SlashCenter do Zakar — o único caminho de VFX da espada.</summary>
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

    }
}
