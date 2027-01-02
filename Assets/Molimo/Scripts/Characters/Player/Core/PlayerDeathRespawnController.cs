using System.Collections;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public sealed class PlayerDeathRespawnController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerBrain playerBrain;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerRespawnCheckpointTracker checkpointTracker;
        [SerializeField] private MolimoHealthContainer energyContainer;
        [SerializeField] private GridScreenTransition screenTransition;
        [SerializeField] private GameObject recoveryOrbPrefab;
        [SerializeField] private Transform fallbackSpawnPoint;

        [Header("Flow")]
        [SerializeField, Min(0f)] private float deathAnimationDelay = 1.5f;
        [SerializeField, Min(0f)] private float respawnHoldDuration = 0.5f;
        [SerializeField] private float recoveryOrbHeight = 1f;

        private bool _handlingDeath;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
        }

        private void Start()
        {
            ResolveReferences();
            Subscribe();
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnDeath -= HandlePlayerDied;
        }

        private void ResolveReferences()
        {
            if (playerBrain == null) playerBrain = GetComponent<PlayerBrain>();
            if (playerBrain == null) playerBrain = GetComponentInParent<PlayerBrain>();
            if (playerHealth == null && playerBrain != null) playerHealth = playerBrain.GetHealthState();
            if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
            if (checkpointTracker == null && playerBrain != null)
                checkpointTracker = playerBrain.GetComponentInChildren<PlayerRespawnCheckpointTracker>();
            if (energyContainer == null) energyContainer = FindAnyObjectByType<MolimoHealthContainer>();
            if (screenTransition == null) screenTransition = FindAnyObjectByType<GridScreenTransition>();
        }

        private void Subscribe()
        {
            if (playerHealth == null) return;
            playerHealth.OnDeath -= HandlePlayerDied;
            playerHealth.OnDeath += HandlePlayerDied;
        }

        private void HandlePlayerDied()
        {
            if (_handlingDeath) return;

            ResolveReferences();
            if (playerBrain == null) return;

            _handlingDeath = true;
            Vector3 deathPosition = playerBrain.transform.position;
            DropHalfEnergy(deathPosition);
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(deathAnimationDelay);

            bool covered = false;
            bool revealed = false;
            try
            {
                if (screenTransition != null)
                {
                    yield return screenTransition.Cover();
                    covered = true;
                }
                else
                {
                    yield return new WaitForSecondsRealtime(0.5f);
                }

                if (TryGetRespawnPoint(out Vector3 position, out Quaternion rotation))
                {
                    if (playerBrain != null && !playerBrain.IsAlive)
                        playerBrain.ReviveAt(position, rotation);
                }
                else
                {
                    Debug.LogWarning("[PlayerDeathRespawnController] No respawn point; reviving at current position.", this);
                    if (playerBrain != null && !playerBrain.IsAlive) playerBrain.Revive();
                }

                if (respawnHoldDuration > 0f) yield return new WaitForSecondsRealtime(respawnHoldDuration);

                if (covered && screenTransition != null)
                {
                    yield return screenTransition.Reveal();
                    revealed = true;
                }
            }
            finally
            {
                if (covered && screenTransition != null && !revealed)
                {
                    try { StartCoroutine(screenTransition.Reveal()); }
                    catch {  }
                }
                _handlingDeath = false;
            }
        }

        private bool TryGetRespawnPoint(out Vector3 position, out Quaternion rotation)
        {
            if (checkpointTracker != null)
            {
                checkpointTracker.GetRespawnPoint(0f, out position, out rotation);
                return true;
            }

            if (fallbackSpawnPoint != null)
            {
                position = fallbackSpawnPoint.position;
                rotation = fallbackSpawnPoint.rotation;
                return true;
            }

            position = default;
            rotation = default;
            return false;
        }

        private void DropHalfEnergy(Vector3 deathPosition)
        {
            if (energyContainer == null || recoveryOrbPrefab == null) return;

            int lost = energyContainer.CurrentHP / 2;
            if (lost <= 0 || !energyContainer.TryConsumeHP(lost)) return;

            GameObject orb = Instantiate(
                recoveryOrbPrefab,
                deathPosition + Vector3.up * recoveryOrbHeight,
                Quaternion.identity);
            orb.name = "RecoverableLights";

            MolimoCollectableHP collectable = orb.GetComponentInChildren<MolimoCollectableHP>(true);
            if (collectable != null)
            {
                collectable.SetHealCharge(lost);
                collectable.SetAttractionEnabled(false);
            }

            RecoverableLights recovery = orb.GetComponent<RecoverableLights>();
            if (recovery == null) recovery = orb.AddComponent<RecoverableLights>();
            recovery.Configure(lost, energyContainer, deathPosition);
        }
    }
}
