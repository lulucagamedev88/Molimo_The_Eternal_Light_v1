using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Painel informativo compacto para a região ou marcador selecionado no World Map.
    /// Oculta automaticamente detalhes de regiões em estado Unknown.
    /// </summary>
    public class MolimoWorldMapInfoPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text regionNameText;
        [SerializeField] private TMP_Text explorationStateText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Image locationIconImage;
        [SerializeField] private Image stateAccentBorder;

        [Header("Textos de Estado")]
        [SerializeField] private string unknownTitleLabel = "Região Desconhecida";
        [SerializeField] private string unknownDescription = "Informação ainda não revelada. Explore esta zona para atualizar o mapa.";

        public void DisplayRegion(MapRegionData region)
        {
            if (region == null) return;

            bool isUnknown = region.explorationState == ExplorationState.Unknown;

            if (regionNameText != null)
            {
                regionNameText.text = isUnknown ? unknownTitleLabel : region.displayName;
                regionNameText.color = isUnknown ? MolimoPalette.SandDust : MolimoPalette.RoyalIvory;
            }

            if (explorationStateText != null)
            {
                explorationStateText.text = GetStateLabel(region.explorationState);
                explorationStateText.color = GetStateColor(region.explorationState);
            }

            if (descriptionText != null)
            {
                descriptionText.text = isUnknown ? unknownDescription : region.shortDescription;
            }

            if (locationIconImage != null)
            {
                locationIconImage.sprite = region.regionIcon;
                locationIconImage.enabled = !isUnknown && region.regionIcon != null;
            }

            if (stateAccentBorder != null)
            {
                stateAccentBorder.color = GetStateColor(region.explorationState);
            }
        }

        public void DisplayMarker(MapMarkerData marker, MapRegionData parentRegion)
        {
            if (marker == null) return;

            if (parentRegion != null && parentRegion.explorationState == ExplorationState.Unknown)
            {
                DisplayRegion(parentRegion);
                return;
            }

            if (regionNameText != null)
            {
                regionNameText.text = marker.displayName;
                regionNameText.color = marker.markerType == MapMarkerType.KimCurrentPosition
                    ? MolimoPalette.ChampagneGold
                    : MolimoPalette.RoyalIvory;
            }

            if (explorationStateText != null)
            {
                explorationStateText.text = parentRegion != null
                    ? GetStateLabel(parentRegion.explorationState)
                    : "MARCADOR ATIVO";
                explorationStateText.color = parentRegion != null
                    ? GetStateColor(parentRegion.explorationState)
                    : MolimoPalette.AntiqueGold;
            }

            if (descriptionText != null)
            {
                descriptionText.text = marker.description;
            }

            if (locationIconImage != null && marker.customSprite != null)
            {
                locationIconImage.sprite = marker.customSprite;
                locationIconImage.enabled = true;
            }
        }

        public static string GetStateLabel(ExplorationState state)
        {
            return state switch
            {
                ExplorationState.Explored => "EXPLORADA · EXPLORED",
                ExplorationState.Discovered => "DESCOBERTA · DISCOVERED",
                _ => "DESCONHECIDA · UNKNOWN"
            };
        }

        public static Color GetStateColor(ExplorationState state)
        {
            return state switch
            {
                ExplorationState.Explored => MolimoPalette.ChampagneGold,
                ExplorationState.Discovered => MolimoPalette.GuardianSage,
                _ => MolimoPalette.SandDust
            };
        }
    }
}
