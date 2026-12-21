using System;
using Script.Player.Inventory.Configs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Shop
{
    public sealed class ShopItemCardView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _metaText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private Button _openDetailButton;

        private string _itemId;
        private Action<string> _onBuyClicked;
        private Action<string> _onCardClicked;
        private bool _bound;

        public void Bind(
            ItemConfigSO config,
            int effectivePrice,
            int ownedAmount,
            bool hasDiscount,
            bool canPurchase,
            Action<string> onBuyClicked,
            Action<string> onCardClicked = null)
        {
            _itemId = config.ItemId;
            _onBuyClicked = onBuyClicked;
            _onCardClicked = onCardClicked;

            _iconImage.sprite = config.Icon;
            _iconImage.enabled = config.Icon != null;
            _nameText.text = config.ItemName;

            string category = ItemTypeLabels.GetRussianLabel(config.ItemType);
            _metaText.text = hasDiscount
                ? $"{category} • Было {config.Price}\nЕсть: {ownedAmount}"
                : $"{category}\nВ наличии: {ownedAmount}";

            _priceText.text = effectivePrice.ToString();
            _buyButton.interactable = canPurchase;

            if (!_bound)
            {
                _buyButton.onClick.AddListener(HandleBuyClicked);
                _openDetailButton.onClick.AddListener(HandleCardClicked);
                _bound = true;
            }
        }

        private void OnDestroy()
        {
            if (_bound)
            {
                _buyButton.onClick.RemoveListener(HandleBuyClicked);
                _openDetailButton.onClick.RemoveListener(HandleCardClicked);
                _bound = false;
            }
        }

        private void HandleBuyClicked()
        {
            _onBuyClicked?.Invoke(_itemId);
        }

        private void HandleCardClicked()
        {
            _onCardClicked?.Invoke(_itemId);
        }
    }
}
