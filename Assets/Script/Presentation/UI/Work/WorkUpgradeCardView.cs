using System;
using Script.GameLoop.Configs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Work
{
    public sealed class WorkUpgradeCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _effectText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _priceText;

        private string _upgradeId;
        private Action<string> _onBuyClicked;
        private bool _bound;

        public void Bind(
            WorkUpgradeConfigSO upgrade,
            bool isPurchased,
            bool canBuy,
            Action<string> onBuyClicked)
        {
            _upgradeId = upgrade.UpgradeId;
            _onBuyClicked = onBuyClicked;

            _titleText.text = upgrade.DisplayName;
            _effectText.text = upgrade.Description;

            if (isPurchased)
            {
                _priceText.text = "Куплено";
                _buyButton.interactable = false;
            }
            else
            {
                _priceText.text = upgrade.Cost.ToString();
                _buyButton.interactable = canBuy;
            }

            if (!_bound)
            {
                _buyButton.onClick.AddListener(HandleBuyClicked);
                _bound = true;
            }
        }

        private void OnDestroy()
        {
            if (_bound)
            {
                _buyButton.onClick.RemoveListener(HandleBuyClicked);
                _bound = false;
            }
        }

        private void HandleBuyClicked()
        {
            _onBuyClicked?.Invoke(_upgradeId);
        }
    }
}
