using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ponte entre os Animation Events dos clips do Zakar e as hitboxes de combate.
    /// TEM de viver no MESMO GameObject que o Animator do Zakar (é onde o Unity
    /// procura as funções dos eventos). Métodos para usar nos eventos:
    ///   HitEnable / HitDisable   -> janela de dano da ESPADA (Attack_01, Combo_All)
    ///   KickEnable / KickDisable -> janela de dano do PÉ (Kick — esfera no corpo)
    ///   AttackEnd                -> fim do ataque (devolve a locomoção ao controller)
    ///   SwordStepForward         -> avanço curto sincronizado com o golpe
    /// VFX e SFX da ESPADA: este relay é apenas a PONTE — o controlo real vive no
    /// ZakarWeaponHitBox (na própria espada), que é configurável por evento:
    ///   PlaySwooshSound / PlaySoundOneShot      -> encaminha para a ZakarWeaponHitBox
    ///   PlaySwordSlashVFX / StopSwordSlashVFX   -> encaminha para a ZakarWeaponHitBox
    /// Nota de grafia: o método correto é HitDisable (não "HitDesenable").
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Animation Event Relay")]
    public class ZakarAnimationEventRelay : MonoBehaviour
    {
        [Tooltip("EnemyWeaponHitbox da espada (Attack_01 / Combo_All). Deve ser uma ZakarWeaponHitBox — é ela que controla o SFX/VFX da espada.")]
        [SerializeField] private EnemyWeaponHitbox swordHitbox;
        [Tooltip("EnemyWeaponHitbox do pé (Kick — esfera no corpo do Zakar).")]
        [SerializeField] private EnemyWeaponHitbox kickHitbox;
        [Tooltip("Controller do Zakar (mesmo objeto; avisado do fim do ataque).")]
        [SerializeField] private ZakarBossController boss;

        private EnemyWeaponHitbox[] allHitboxes;
        private ZakarWeaponHitBox swordWeapon;

        private void Awake()
        {
            // Cache every hitbox under the boss, including Dash and future attack hitboxes.
            // The named sword/kick references remain dedicated to their Animation Events.
            allHitboxes = GetComponentsInChildren<EnemyWeaponHitbox>(true);

            if (boss == null) boss = GetComponent<ZakarBossController>();

            if (swordHitbox == null || kickHitbox == null)
            {
                EnemyWeaponHitbox[] boxes = GetComponentsInChildren<EnemyWeaponHitbox>();
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] == swordHitbox || boxes[i] == kickHitbox) continue;
                    if (swordHitbox == null) swordHitbox = boxes[i];
                    else if (kickHitbox == null) kickHitbox = boxes[i];
                }
            }

            swordWeapon = ResolveSwordWeapon();
        }

        private void OnDisable()
        {
            ForceCloseAll();
            StopSwordSlashVFX();
        }

        /// <summary>Animation Event: abre a janela de dano da espada.</summary>
        public void HitEnable()
        {
            if (swordHitbox != null) swordHitbox.BeginSwing();
        }

        /// <summary>Animation Event: fecha a janela de dano da espada.</summary>
        public void HitDisable()
        {
            if (swordHitbox != null) swordHitbox.EndSwing();
        }

        /// <summary>Animation Event: abre a janela de dano do pé (esfera).</summary>
        public void KickEnable()
        {
            if (kickHitbox != null) kickHitbox.BeginSwing();
        }

        /// <summary>Animation Event: fecha a janela de dano do pé (esfera).</summary>
        public void KickDisable()
        {
            if (kickHitbox != null) kickHitbox.EndSwing();
        }

        /// <summary>Animation Event dos ataques e combos: inicia o avanço curto sincronizado com o movimento; também usado pelo Kick.</summary>
        public void SwordStepForward()
        {
            if (boss != null) boss.NotifySwordStepForward();
        }

        /// <summary>Animation Event no fim do clip: devolve a locomoção ao Zakar.</summary>
        public void AttackEnd()
        {
            if (boss != null) boss.NotifyAttackAnimationEnded();
        }

        // ---------------------------------------------------------------
        // PONTE — VFX/SFX da espada (controlo real na ZakarWeaponHitBox)
        // ---------------------------------------------------------------

        private ZakarWeaponHitBox ResolveSwordWeapon()
        {
            if (swordHitbox != null)
            {
                ZakarWeaponHitBox weapon = swordHitbox as ZakarWeaponHitBox;
                if (weapon != null) return weapon;
            }
            return GetComponentInChildren<ZakarWeaponHitBox>(true);
        }

        private ZakarWeaponHitBox EnsureSwordWeapon(string forEvent)
        {
            if (swordWeapon == null) swordWeapon = ResolveSwordWeapon();
            if (swordWeapon == null)
                Debug.LogWarning("[ZakarAnimationEventRelay] " + forEvent + ": a espada não tem ZakarWeaponHitBox. " +
                                 "Adiciona o componente ZakarWeaponHitBox à espada — é ele que controla o SFX/VFX da espada.", this);
            return swordWeapon;
        }

        /// <summary>Animation Event no início de cada corte: liga o VFX do corte (controlado pela ZakarWeaponHitBox).</summary>
        public void PlaySwordSlashVFX()
        {
            ZakarWeaponHitBox weapon = EnsureSwordWeapon("PlaySwordSlashVFX");
            if (weapon != null) weapon.PlaySwordSlashVFX();
        }

        /// <summary>Animation Event no fim da janela visual do corte.</summary>
        public void StopSwordSlashVFX()
        {
            // Sem warning aqui: o OnDisable do relay corre mesmo sem arma configurada.
            if (swordWeapon == null) swordWeapon = ResolveSwordWeapon();
            if (swordWeapon != null) swordWeapon.StopSwordSlashVFX();
        }

        /// <summary>Animation Event: corte ESTILIZADO por índice (SlashSetup do
        /// SlashVFXController no Zakar). IntParameter do evento = índice do golpe.</summary>
        public void PlaySlashByIndex(int index)
        {
            ZakarWeaponHitBox weapon = EnsureSwordWeapon("PlaySlashByIndex");
            if (weapon != null) weapon.SpawnSlashByIndex(index);
        }

        /// <summary>Animation Event: som da espada (swoosh) com SoundData no
        /// objectReferenceParameter do evento (podes escolher o som por swing).</summary>
        public void PlaySwooshSound(SoundData sound)
        {
            ZakarWeaponHitBox weapon = EnsureSwordWeapon("PlaySwooshSound(SoundData)");
            if (weapon != null) weapon.PlaySwooshSound(sound);
        }

        /// <summary>Animation Event: som da espada (swoosh) sem parâmetro —
        /// toca um aleatório do Swoosh Sounds da ZakarWeaponHitBox.</summary>
        public void PlaySwooshSound()
        {
            ZakarWeaponHitBox weapon = EnsureSwordWeapon("PlaySwooshSound");
            if (weapon != null) weapon.PlaySwooshSound();
        }

        /// <summary>Animation Event: toca um SoundData específico na ZakarWeaponHitBox
        /// (ex.: o som do Clash no clip Z_Clash).</summary>
        public void PlaySoundOneShot(SoundData sound)
        {
            ZakarWeaponHitBox weapon = EnsureSwordWeapon("PlaySoundOneShot");
            if (weapon != null) weapon.PlaySoundOneShot(sound);
        }

        /// <summary>Animation Event no contacto do pé durante Z_Walk (som do CORPO —
        /// continua no controller, não é som da espada).</summary>
        public void PlayFootstepSound(SoundData sound)
        {
            if (boss != null) boss.PlayFootstepSound(sound);
        }

        /// <summary>Fecha todas as janelas de dano (morte, disable, segurança).</summary>
        public void ForceCloseAll()
        {
            // Never assume the sword and kick are the only damaging hitboxes.
            // This also closes inactive/hidden Dash hitboxes if they were opened earlier.
            if (allHitboxes == null || allHitboxes.Length == 0)
                allHitboxes = GetComponentsInChildren<EnemyWeaponHitbox>(true);

            for (int i = 0; i < allHitboxes.Length; i++)
            {
                if (allHitboxes[i] != null)
                    allHitboxes[i].EndSwing();
            }
        }

        /// <summary>Multiplicador de dano da espada para o golpe atual (Combo_All > 1).</summary>
        public void SetSwordDamageMultiplier(float value)
        {
            if (swordHitbox != null) swordHitbox.SetDamageMultiplier(value);
        }

        /// <summary>Multiplicador de dano do pé para o golpe atual (Kick de punição).</summary>
        public void SetKickDamageMultiplier(float value)
        {
            if (kickHitbox != null) kickHitbox.SetDamageMultiplier(value);
        }
    }
}
