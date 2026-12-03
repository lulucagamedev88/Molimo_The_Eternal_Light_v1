using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public enum ExplorationState
    {
        Explored = 0,
        Discovered = 1,
        Unknown = 2
    }

    public enum MapMarkerType
    {
        KimCurrentPosition = 0,
        MainObjective = 1,
        PointOfInterest = 2,
        ImportantArea = 3,
        LockedRegion = 4
    }

    public enum CompassDirection
    {
        North = 0,
        South = 1,
        East = 2,
        West = 3
    }

    [Serializable]
    public class MapRegionData
    {
        public string regionId;
        public string displayName = "Setor Demonstrativo";
        public ExplorationState explorationState = ExplorationState.Explored;
        [TextArea(2, 4)]
        public string shortDescription = "Área cartográfica demonstrativa preparada para o mapa definitivo.";
        [Tooltip("Coordenadas normalizadas (0..1) na área cartográfica: x, y, width, height.")]
        public Rect normalizedBounds = new Rect(0.35f, 0.35f, 0.25f, 0.25f);
        public Sprite regionIcon;
        public bool isLocked;
    }

    [Serializable]
    public class MapMarkerData
    {
        public string markerId;
        public string displayName = "Marcador Demonstrativo";
        public MapMarkerType markerType = MapMarkerType.PointOfInterest;
        public string regionId;
        [Tooltip("Posição normalizada (0..1) independente da textura final de fundo.")]
        public Vector2 normalizedPosition = new Vector2(0.5f, 0.5f);
        [TextArea(2, 3)]
        public string description = "Marcador configurável preparado para integração futura.";
        public Sprite customSprite;
    }
}
