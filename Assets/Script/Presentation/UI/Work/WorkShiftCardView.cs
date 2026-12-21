using System;
using Script.GameLoop.Configs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Work
{
    public sealed class WorkShiftCardView : MonoBehaviour
    {
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Button _selectButton;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _detailsText;

        private string _shiftId;
        private Action<string> _onSelected;
        private bool _bound;

        public void Bind(
            WorkShiftConfigSO shift,
            bool isSelected,
            Color selectedColor,
            Color normalColor,
            Action<string> onSelected)
        {
            _shiftId = shift.ShiftId;
            _onSelected = onSelected;

            _titleText.text = shift.DisplayName;
            _detailsText.text = $"{shift.DurationSeconds:0} сек, +{shift.BaseRewardPerItem} / шт., x{shift.ConveyorSpeedMultiplier:0.0}";
            _backgroundImage.color = isSelected ? selectedColor : normalColor;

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
            _onSelected?.Invoke(_shiftId);
        }
    }
}
