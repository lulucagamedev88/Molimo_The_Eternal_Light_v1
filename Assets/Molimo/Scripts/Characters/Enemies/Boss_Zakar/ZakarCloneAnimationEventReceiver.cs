using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Receives legacy Animation Events emitted by the Zakar animation clips.
    /// The clone siege owns damage timing, so these events are intentionally
    /// acknowledged without opening or closing the combat hitbox.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZakarCloneAnimationEventReceiver : MonoBehaviour
    {
        private ZakarClone owner;

        public void Bind(ZakarClone clone)
        {
            owner = clone;
        }

        // Exact method names used by Animation Events in Z_Kick.
        public void PlaySwooshSound()
        {
            if (owner != null) owner.OnAnimationSwoosh();
        }

        public void KickEnable()
        {
            if (owner != null) owner.OnAnimationKickEnable();
        }

        public void KickDisable()
        {
            if (owner != null) owner.OnAnimationKickDisable();
        }
    }
}