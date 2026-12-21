using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Phone
{
    public sealed class GirlRelationshipRowView : MonoBehaviour
    {
        [SerializeField] private GameObject _iconRoot;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _pointsText;
        [SerializeField] private Image _fillImage;
        [SerializeField] private RectTransform _thresholdMarker;
        [SerializeField] private Color _normalFillColor = new Color(0.96f, 0.79f, 0.34f, 1f);
        [SerializeField] private Color _positiveFillColor = new Color(0.96f, 0.45f, 0.64f, 1f);

        public void Bind(
            string displayName,
            Sprite icon,
            int points,
            int maxPoints,
            float normalizedProgress,
            float positiveThresholdRatio)
        {
            float threshold = Mathf.Clamp01(positiveThresholdRatio);
            _iconRoot.SetActive(icon != null);
            _iconImage.sprite = icon;
            _nameText.text = displayName;
            _pointsText.text = $"{points} / {maxPoints}";
            _fillImage.fillAmount = normalizedProgress;
            _fillImage.color = normalizedProgress >= threshold ? _positiveFillColor : _normalFillColor;
            _thresholdMarker.anchorMin = new Vector2(threshold, 0f);
            _thresholdMarker.anchorMax = new Vector2(threshold, 1f);
            _thresholdMarker.anchoredPosition = Vector2.zero;
        }
    }
}
