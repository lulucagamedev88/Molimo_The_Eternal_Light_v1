using TMPro;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Marca de água discreta no canto inferior direito do Menu Principal: "Luluca GameDev 2027".
    /// </summary>
    public class MolimoWatermark : MonoBehaviour
    {
        [SerializeField] private TMP_Text watermarkLabel;
        [SerializeField] private string textValue = "Luluca GameDev 2027";
        [SerializeField] [Range(0.2f, 0.7f)] private float opacity = 0.45f;

        private void Awake()
        {
            if (watermarkLabel == null) watermarkLabel = GetComponent<TMP_Text>();
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        private void Apply()
        {
            if (watermarkLabel == null) return;
            watermarkLabel.text = textValue;
            watermarkLabel.fontSize = 10f;
            watermarkLabel.alignment = TextAlignmentOptions.BottomRight;
            watermarkLabel.raycastTarget = false;
            Color c = new Color(0.651f, 0.584f, 0.471f, opacity); // #A69578 @ 45%
            watermarkLabel.color = c;
        }
    }
}
