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
    /// Nota de grafia: o método correto é HitDisable (não "HitDesenable").
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Animation Event Relay")]
    public class ZakarAnimationEventRelay : MonoBehaviour
    {
        [Tooltip("EnemyWeaponHitbox da espada (Attack_01 / Combo_All).")]
        [SerializeField] private EnemyWeaponHitbox swordHitbox;
        [Tooltip("EnemyWeaponHitbox do pé (Kick — esfera no corpo do Zakar).")]
        [SerializeField] private EnemyWeaponHitbox kickHitbox;
        [Tooltip("Controller do Zakar (mesmo objeto; avisado do fim do ataque).")]
        [SerializeField] private ZakarBossController boss;

        private EnemyWeaponHitbox[] allHitboxes;
        private GameObject swordTrailReplica;
        private ParticleSystem[] swordTrailReplicaSystems;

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

        /// <summary>
        /// Clona o ParticleSystem real da espada da Kim, em vez de criar um efeito diferente.
        /// A réplica fica parentada à hitbox da espada do Zakar e mantém os materiais/configuração originais.
        /// </summary>
        private bool ResolveSwordTrailReplica()
        {
            if (swordTrailReplicaSystems != null && swordTrailReplicaSystems.Length > 0)
                return true;
            if (swordHitbox == null) return false;

            WeaponHitBox[] playerWeapons = FindObjectsByType<WeaponHitBox>();
            for (int i = 0; i < playerWeapons.Length; i++)
            {
                WeaponHitBox playerWeapon = playerWeapons[i];
                if (playerWeapon == null || playerWeapon.GetComponentInParent<PlayerBrain>() == null)
                    continue;

                ParticleSystem playerTrail = playerWeapon.SwordTrail;
                if (playerTrail == null) continue;

                swordTrailReplica = Instantiate(playerTrail.gameObject, swordHitbox.transform, false);
                swordTrailReplica.name = "Zakar_PlayerSwordTrail_Replica";
                swordTrailReplica.transform.localRotation = playerWeapon.SwordTrailBaseRotation;
                ParticleSystemRenderer sourceRenderer = playerTrail.GetComponent<ParticleSystemRenderer>();
                ParticleSystemRenderer replicaRenderer = swordTrailReplica.GetComponent<ParticleSystemRenderer>();
                if (sourceRenderer != null && replicaRenderer != null)
                    replicaRenderer.flip = playerWeapon.SwordTrailBaseFlip;

                // Normalmente o trail é um filho dedicado. Se estiver no próprio objeto da
                // WeaponHitBox da Kim, remove da cópia os componentes de combate/colisão:
                // queremos apenas o ParticleSystem visual, nunca uma segunda hitbox no boss.
                WeaponHitBox copiedWeapon = swordTrailReplica.GetComponent<WeaponHitBox>();
                if (copiedWeapon != null) Destroy(copiedWeapon);
                Collider[] copiedColliders = swordTrailReplica.GetComponents<Collider>();
                for (int j = 0; j < copiedColliders.Length; j++)
                {
                    copiedColliders[j].enabled = false;
                    Destroy(copiedColliders[j]);
                }

                swordTrailReplicaSystems = swordTrailReplica.GetComponentsInChildren<ParticleSystem>(true);
                for (int j = 0; j < swordTrailReplicaSystems.Length; j++)
                    swordTrailReplicaSystems[j].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return swordTrailReplicaSystems.Length > 0;
            }

            return false;
        }

        /// <summary>Animation Event no início de cada corte: ativa a réplica exata do trail da Kim.</summary>
        public void PlaySwordSlashVFX()
        {
            if (!ResolveSwordTrailReplica()) return;
            for (int i = 0; i < swordTrailReplicaSystems.Length; i++)
            {
                swordTrailReplicaSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                swordTrailReplicaSystems[i].Play(true);
            }
        }

        /// <summary>Animation Event no fim da janela visual do corte.</summary>
        public void StopSwordSlashVFX()
        {
            if (swordTrailReplicaSystems == null) return;
            for (int i = 0; i < swordTrailReplicaSystems.Length; i++)
                if (swordTrailReplicaSystems[i] != null)
                    swordTrailReplicaSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>Animation Event no contacto do pé durante Z_Walk.</summary>
        public void PlayFootstepSound(SoundData sound)
        {
            if (boss != null) boss.PlayFootstepSound(sound);
        }

        /// <summary>Animation Event: som da espada (swoosh) com SoundData no
        /// objectReferenceParameter do evento (podes escolher o som por swing).</summary>
        public void PlaySwooshSound(SoundData sound)
        {
            if (boss != null) boss.PlaySoundOneShot(sound);
        }

        /// <summary>Animation Event: som da espada (swoosh) sem parâmetro —
        /// toca um aleatório do attackSwooshSounds do ZakarBossController.</summary>
        public void PlaySwooshSound()
        {
            if (boss != null) boss.PlaySwooshSound();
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
