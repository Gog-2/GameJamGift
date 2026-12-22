using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using Script.Presentation.Audio;
using Script.Presentation.UI.Phone;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Shop
{
    public sealed class ShopView : MonoBehaviour, IShopView
    {
        [Header("Catalog Screen")]
        [SerializeField] private PhoneRootAnimator _phoneAnimator;
        [SerializeField] private GameObject _screenRoot;
        [SerializeField] private TMP_Text _balanceText;
        [SerializeField] private GameObject _discountBannerRoot;
        [SerializeField] private TMP_Text _discountText;
        [SerializeField] private Transform _itemsContainer;
        [SerializeField] private ShopItemCardView _cardTemplate;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _hardwareHomeButton;

        [Header("Product Detail Screen")]
        [SerializeField] private GameObject _detailScreenRoot;
        [SerializeField] private TMP_Text _detailBalanceText;
        [SerializeField] private Image _detailIconImage;
        [SerializeField] private TMP_Text _detailNameText;
        [SerializeField] private TMP_Text _detailMetaText;
        [SerializeField] private GameObject _detailDiscountBadgeRoot;
        [SerializeField] private TMP_Text _detailDiscountBadgeText;
        [SerializeField] private Button _detailBuyButton;
        [SerializeField] private TMP_Text _detailBuyPriceText;
        [SerializeField] private Button _detailBackButton;

        public event Action<string> BuyRequested;
        public event Action BackRequested;

        private readonly List<ShopItemCardView> _spawnedCards = new();
        private IShopService _shopService;
        private IDayService _dayService;
        private IWalletService _walletService;
        private IInventoryService _inventoryService;
        private GameAudioController _audioController;
        private string _selectedDetailItemId;
        private bool _listenersBound;

        public void Initialize(
            IShopService shopService,
            IDayService dayService,
            IWalletService walletService,
            IInventoryService inventoryService,
            GameAudioController audioController)
        {
            _shopService = shopService;
            _dayService = dayService;
            _walletService = walletService;
            _inventoryService = inventoryService;
            _audioController = audioController;
            _cardTemplate.gameObject.SetActive(false);
            _detailScreenRoot.SetActive(false);
        }

        public void Refresh()
        {
            string balance = _walletService.Balance.ToString();
            _balanceText.text = balance;
            _detailBalanceText.text = balance;

            DayNewsConfigSO news = _dayService.CurrentNews;
            if (news != null && news.HasDiscount)
            {
                int percent = Mathf.RoundToInt((1f - news.PriceMultiplier) * 100f);
                _discountBannerRoot.SetActive(true);
                _discountText.text = percent > 0
                    ? $"Скидка дня: {ItemTypeLabels.GetRussianLabel(news.DiscountedItemType)} -{percent}%"
                    : $"Наценка дня: {ItemTypeLabels.GetRussianLabel(news.DiscountedItemType)} +{Mathf.Abs(percent)}%";
            }
            else
            {
                _discountBannerRoot.SetActive(false);
            }

            int index = 0;
            foreach (ItemConfigSO config in _shopService.AvailableItems)
            {
                ShopItemCardView card;
                if (index < _spawnedCards.Count)
                {
                    card = _spawnedCards[index];
                }
                else
                {
                    card = Instantiate(_cardTemplate, _itemsContainer);
                    _spawnedCards.Add(card);
                }

                int effectivePrice = _shopService.GetPrice(config);
                int ownedAmount = _inventoryService.GetAmount(config.ItemId);
                bool hasDiscount = effectivePrice < config.Price;
                bool canPurchase = _shopService.CanPurchase(config.ItemId);

                card.gameObject.SetActive(true);
                card.Bind(config, effectivePrice, ownedAmount, hasDiscount, canPurchase, HandleBuyClicked, HandleCardClicked);
                index++;
            }

            for (int i = index; i < _spawnedCards.Count; i++)
            {
                _spawnedCards[i].gameObject.SetActive(false);
            }

            if (_detailScreenRoot.activeSelf && !string.IsNullOrEmpty(_selectedDetailItemId))
            {
                if (TryFindItemById(_selectedDetailItemId, out ItemConfigSO selectedConfig))
                {
                    RefreshDetail(selectedConfig);
                }
                else
                {
                    CloseDetail();
                }
            }
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            _selectedDetailItemId = null;
            _detailScreenRoot.SetActive(false);

            _screenRoot.SetActive(true);
            BindListeners();
            Refresh();
            RebuildCatalogLayout();
            await _phoneAnimator.ShowPhoneAsync(ct);
        }

        public UniTask HideAsync(CancellationToken ct)
        {
            UnbindListeners();
            _selectedDetailItemId = null;
            _detailScreenRoot.SetActive(false);

            _screenRoot.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            _backButton.onClick.AddListener(HandleBackClicked);
            _hardwareHomeButton.onClick.AddListener(HandleBackClicked);
            _detailBackButton.onClick.AddListener(HandleDetailBackClicked);
            _detailBuyButton.onClick.AddListener(HandleDetailBuyClicked);

            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _backButton.onClick.RemoveListener(HandleBackClicked);
            _hardwareHomeButton.onClick.RemoveListener(HandleBackClicked);
            _detailBackButton.onClick.RemoveListener(HandleDetailBackClicked);
            _detailBuyButton.onClick.RemoveListener(HandleDetailBuyClicked);

            _listenersBound = false;
        }

        private void HandleBuyClicked(string itemId)
        {
            _audioController.PlayClick();
            BuyRequested?.Invoke(itemId);
        }

        private void HandleCardClicked(string itemId)
        {
            _audioController.PlayClick();
            if (!TryFindItemById(itemId, out ItemConfigSO config))
            {
                return;
            }

            _selectedDetailItemId = itemId;
            _screenRoot.SetActive(false);
            _detailScreenRoot.SetActive(true);
            RefreshDetail(config);
        }

        private void HandleDetailBuyClicked()
        {
            _audioController.PlayClick();
            BuyRequested?.Invoke(_selectedDetailItemId);
        }

        private void HandleDetailBackClicked()
        {
            _audioController.PlayClick();
            CloseDetail();
        }

        private void CloseDetail()
        {
            _selectedDetailItemId = null;
            _detailScreenRoot.SetActive(false);

            _screenRoot.SetActive(true);
            Refresh();
            RebuildCatalogLayout();
        }

        private void RefreshDetail(ItemConfigSO config)
        {
            int effectivePrice = _shopService.GetPrice(config);
            int ownedAmount = _inventoryService.GetAmount(config.ItemId);
            bool hasDiscount = effectivePrice < config.Price;
            bool hasMarkup = effectivePrice > config.Price;
            bool canPurchase = _shopService.CanPurchase(config.ItemId);

            _detailBalanceText.text = _walletService.Balance.ToString();
            _detailIconImage.sprite = config.Icon;
            _detailIconImage.enabled = config.Icon != null;
            _detailNameText.text = config.ItemName;

            string category = ItemTypeLabels.GetRussianLabel(config.ItemType);
            _detailMetaText.text = hasDiscount || hasMarkup
                ? $"{category}\nОбычная цена: {config.Price}\nВ наличии: {ownedAmount} шт."
                : $"{category}\nВ наличии: {ownedAmount} шт.";

            bool showBadge = hasDiscount || hasMarkup;
            _detailDiscountBadgeRoot.SetActive(showBadge);
            if (showBadge && config.Price > 0)
            {
                int percent = Mathf.RoundToInt((1f - (float)effectivePrice / config.Price) * 100f);
                _detailDiscountBadgeText.text = percent > 0
                    ? $"Скидка дня -{percent}%"
                    : $"Наценка дня +{Mathf.Abs(percent)}%";
            }

            _detailBuyPriceText.text = $"Купить • {effectivePrice}";
            _detailBuyButton.interactable = canPurchase;
        }

        private bool TryFindItemById(string itemId, out ItemConfigSO item)
        {
            foreach (ItemConfigSO config in _shopService.AvailableItems)
            {
                if (string.Equals(config.ItemId, itemId, StringComparison.Ordinal))
                {
                    item = config;
                    return true;
                }
            }

            item = null;
            return false;
        }

        private void RebuildCatalogLayout()
        {
            Canvas.ForceUpdateCanvases();
            _discountText.ForceMeshUpdate();

            if (_discountBannerRoot.transform is RectTransform bannerRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(bannerRect);
                if (bannerRect.parent is RectTransform screenAreaRect)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(screenAreaRect);
                }
            }

            if (_itemsContainer is RectTransform contentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            }
        }

        private void HandleBackClicked()
        {
            _audioController.PlayClick();
            BackRequested?.Invoke();
        }
    }
}
