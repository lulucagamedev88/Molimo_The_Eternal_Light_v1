using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public sealed class TerminalCheckpoint : MonoBehaviour
    {
        [SerializeField] private bool activateOnTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!activateOnTrigger) return;

            PlayerBrain brain = other.GetComponentInParent<PlayerBrain>();
            if (brain != null) Activate(brain);
        }

        public void Activate()
        {
            Activate(PlayerBrain.Instance);
        }

        public void Activate(PlayerBrain brain)
        {
            if (brain == null) return;

            PlayerRespawnCheckpointTracker tracker = brain.GetComponentInChildren<PlayerRespawnCheckpointTracker>();
            if (tracker != null) tracker.ForceCheckpoint(transform);
        }
    }
}
