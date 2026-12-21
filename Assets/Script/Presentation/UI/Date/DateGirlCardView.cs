using System;
using Script.GameLoop.Configs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Date
{
    public sealed class DateGirlCardView : MonoBehaviour
    {
        [SerializeField] private Image _portraitImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _pointsText;
        [SerializeField] private Image _progressFill;
        [SerializeField] private RectTransform _thresholdMarker;
        [SerializeField] private Color _normalFillColor = new Color(0.96f, 0.79f, 0.34f, 1f);
        [SerializeField] private Color _positiveFillColor = new Color(0.96f, 0.45f, 0.64f, 1f);
        [SerializeField] private Button _selectButton;

        private string _girlId;
        private Action<string> _onSelected;
        private bool _bound;

        public void Bind(GirlConfigSO girl, int points, float normalizedProgress, Action<string> onSelected)
        {
            _girlId = girl.GirlId;
            _onSelected = onSelected;

            Sprite icon = girl.ResolveIconSprite();
            _portraitImage.sprite = icon;
            _portraitImage.enabled = icon != null;
            float threshold = Mathf.Clamp01(girl.PositiveThresholdRatio);
            _nameText.text = girl.DisplayName;
            _pointsText.text = $"{points} / {girl.MaxPoints}";
            _progressFill.fillAmount = normalizedProgress;
            _progressFill.color = normalizedProgress >= threshold ? _positiveFillColor : _normalFillColor;
            _thresholdMarker.anchorMin = new Vector2(threshold, 0f);
            _thresholdMarker.anchorMax = new Vector2(threshold, 1f);
            _thresholdMarker.anchoredPosition = Vector2.zero;

            if (!_bound)
            {
                _selectButton.onClick.AddListener(HandleSelected);
                _bound = true;
            }
        }

        private void OnDestroy()
        {
            if (_bound)
            {
                _selectButton.onClick.RemoveListener(HandleSelected);
                _bound = false;
            }
        }

        private void HandleSelected()
        {
            _onSelected?.Invoke(_girlId);
        }
    }
}
