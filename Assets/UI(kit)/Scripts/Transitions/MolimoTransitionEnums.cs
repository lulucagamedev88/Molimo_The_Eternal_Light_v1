using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public enum TransitionPhase
    {
        IdleOpen = 0,
        Closing = 1,
        ClosedHold = 2,
        Opening = 3
    }

    public enum TransitionPropagationDirection
    {
        EdgesToCenter = 0,
        CenterToEdges = 1,
        LeftToRight = 2,
        RightToLeft = 3,
        TopToBottom = 4,
        BottomToTop = 5
    }

    [Serializable]
    public class MolimoTransitionSettings
    {
        [Min(0.1f)]
        public float durationSeconds = 1.4f;

        [Range(0.5f, 2.5f)]
        public float propagationSpeed = 1.0f;

        [Range(0.5f, 2.5f)]
        public float textureScale = 1.0f;

        [Range(0.15f, 1.0f)]
        public float veinsOpacity = 0.80f;

        [Range(0.5f, 1.6f)]
        public float contrastIntensity = 1.0f;

        public Color goldColor = new Color(0.788f, 0.620f, 0.298f, 1f);       // #C99E4C Ouro Antigo
        public Color backgroundColor = new Color(0.067f, 0.059f, 0.051f, 1f); // #110F0D Obsidiana
        public TransitionPropagationDirection direction = TransitionPropagationDirection.EdgesToCenter;
    }
}
