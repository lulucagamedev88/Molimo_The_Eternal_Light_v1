using UnityEngine;
using UnityEngine.Serialization;

namespace MolimoByLulucaGameDev
{

    public class WeaponVFX : MonoBehaviour
    {

        [Header("SwordTrail")]
        [FormerlySerializedAs("particleSystem")]
        [SerializeField] private ParticleSystem swordTrail;

        [Header("Impact")]
        [SerializeField] private ParticleSystem impact;

        private void Awake()
        {
            if (swordTrail == null)
                swordTrail = GetComponentInChildren<ParticleSystem>(true);

            if (swordTrail == null)
            {
                Debug.LogWarning("[WeaponVFX] SwordTrail not assigned.", this);
            }
            else
            {
                ConfigureSwordVFX();
                swordTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDisable()
        {
            StopSwordVFX();
            StopImpact();
        }

        private void ConfigureSwordVFX()
        {
            if (swordTrail == null) return;

            var main = swordTrail.main;
            main.playOnAwake = false;
            main.loop = false;
        }

        public void PlaySwordVFX()
        {
            if (swordTrail == null) return;

            swordTrail.Clear(true);
            swordTrail.Play(true);
        }

        public void StopSwordVFX()
        {
            if (swordTrail == null) return;

            swordTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void PlayImpact()
        {
            if (impact == null)
            {
                Debug.LogWarning("[WeaponVFX] Impact not assigned.", this);
                return;
            }

            impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            impact.Play(true);
        }

        public void StopImpact()
        {
            if (impact == null) return;

            impact.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        [ContextMenu("Test Play SwordVFX")]
        private void TestPlaySwordVFX()
        {
            if (Application.isPlaying)
                PlaySwordVFX();
        }

        [ContextMenu("Test Stop SwordVFX")]
        private void TestStopSwordVFX()
        {
            if (Application.isPlaying)
                StopSwordVFX();
        }

        [ContextMenu("Test Play Impact")]
        private void TestPlayImpact()
        {
            if (Application.isPlaying)
                PlayImpact();
        }

        [ContextMenu("Test Stop Impact")]
        private void TestStopImpact()
        {
            if (Application.isPlaying)
                StopImpact();
        }
    }
}
