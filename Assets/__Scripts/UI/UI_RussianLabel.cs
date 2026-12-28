using BasketBounce.Systems;
using TMPro;
using UnityEngine;

namespace BasketBounce.UI
{
    public class UI_RussianLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField, TextArea, Tooltip("Leave empty for text supplied by a controller.")]
        string russianText;
        [SerializeField] TMP_FontAsset russianFont;
        [SerializeField, Min(0), Tooltip("Set to zero to keep the original wrapping and font size.")]
        float singleLineMaxSize;

        void Awake()
        {
            if (!GameLanguage.IsRussian) return;

            if (russianFont != null)
            {
                label.font = russianFont;
                label.fontStyle |= FontStyles.UpperCase;
            }

            if (singleLineMaxSize > 0)
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontSizeMax = singleLineMaxSize;
                label.fontSizeMin = singleLineMaxSize * 0.6f;
                label.enableAutoSizing = true;
            }

            if (!string.IsNullOrEmpty(russianText))
                label.text = russianText;
        }
    }
}
