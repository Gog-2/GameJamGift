using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.Player.Inventory.Services;
using Script.Presentation.UI.Date;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Phone
{
    public sealed class PhoneHubView : MonoBehaviour, IPhoneHubView
    {
        [Header("Phone")]
        [SerializeField] private PhoneRootAnimator _phoneAnimator;
        [SerializeField] private GameObject _homeScreen;
        [SerializeField] private GameObject _homeStatusScreen;
        [SerializeField] private GameObject _dateSelectScreen;
        [SerializeField] private PhoneInventoryView _phoneInventoryView;

        [Header("Home HUD")]
        [SerializeField] private TMP_Text _dayText;
        [SerializeField] private Image _dayProgressFillImage;
        [SerializeField] private TMP_Text _balanceText;

        [Header("Home Status Screen")]
        [SerializeField] private RectTransform _homeStatusContentRect;
        [SerializeField] private TMP_Text _newsHeadlineText;
        [SerializeField] private TMP_Text _newsDescText;
        [SerializeField] private Transform _relationshipsContainer;
        [SerializeField] private GirlRelationshipRowView _relationshipRowTemplate;

        [Header("Date Select Screen")]
        [SerializeField] private RectTransform _dateSelectContentRect;
        [SerializeField] private Transform _dateGirlsContainer;
        [SerializeField] private DateGirlCardView _dateGirlCardTemplate;
        [SerializeField] private Button _dateSelectBackButton;

        [Header("Buttons")]
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _workButton;
        [SerializeField] private Button _dateButton;
        [SerializeField] private Button _homeStatusButton;
        [SerializeField] private Button _homeStatusBackButton;
        [SerializeField] private Button _hardwareHomeButton;

        public event Action ShopRequested;
        public event Action WorkHubRequested;
        public event Action DateRequested;
        public event Action<string> DateGirlSelected;

        private readonly List<GirlRelationshipRowView> _spawnedRows = new();
        private readonly List<DateGirlCardView> _spawnedDateCards = new();
        private IDayService _dayService;
        private IWalletService _walletService;
        private IRelationshipService _relationshipService;
        private bool _hidePhoneOnExit;
        private bool _listenersBound;

        public void Initialize(
            IDayService dayService,
            IWalletService walletService,
            IRelationshipService relationshipService,
            IInventoryService inventoryService,
            IItemCatalogService catalogService)
        {
            _dayService = dayService;
            _walletService = walletService;
            _relationshipService = relationshipService;
            _phoneAnimator.Initialize();
            _phoneInventoryView.Initialize(catalogService, inventoryService);
            _relationshipRowTemplate.gameObject.SetActive(false);
            _dateGirlCardTemplate.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            _dayText.text = $"День {_dayService.CurrentDay} / {_dayService.MaxDays}";
            _dayProgressFillImage.fillAmount = Mathf.Clamp01((float)_dayService.CurrentDay / _dayService.MaxDays);
            _balanceText.text = _walletService.Balance.ToString();

            DayNewsConfigSO news = _dayService.CurrentNews;
            if (news != null)
            {
                _newsHeadlineText.text = string.IsNullOrEmpty(news.Headline) ? "Новости дня" : news.Headline;
                if (news.HasDiscount)
                {
                    int percent = Mathf.RoundToInt((1f - news.PriceMultiplier) * 100f);
                    string discountLine = percent > 0
                        ? $"Скидка дня: {ItemTypeLabels.GetRussianLabel(news.DiscountedItemType)} -{percent}%"
                        : $"Наценка дня: {ItemTypeLabels.GetRussianLabel(news.DiscountedItemType)} +{Mathf.Abs(percent)}%";
                    _newsDescText.text = string.IsNullOrEmpty(news.Description)
                        ? discountLine
                        : $"{news.Description}\n{discountLine}";
                }
                else
                {
                    _newsDescText.text = news.Description;
                }
            }
            else
            {
                _newsHeadlineText.text = "Обычный день";
                _newsDescText.text = "Сегодня в магазине стандартные цены.";
            }

            RefreshRelationships();
            RefreshDateGirls();
            _phoneInventoryView.Refresh();
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            _hidePhoneOnExit = false;
            ShowHomeScreen();
            BindListeners();
            Refresh();
            await _phoneAnimator.ShowPhoneAsync(ct);
        }

        public async UniTask HideAsync(CancellationToken ct)
        {
            UnbindListeners();
            bool shouldHidePhone = _hidePhoneOnExit;
            _hidePhoneOnExit = false;

            if (shouldHidePhone)
            {
                await _phoneAnimator.HidePhoneAsync(ct);
            }

            _homeScreen.SetActive(false);
            _homeStatusScreen.SetActive(false);
            _dateSelectScreen.SetActive(false);
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void RefreshRelationships()
        {
            int index = 0;
            foreach (GirlConfigSO girl in _relationshipService.AllGirls)
            {
                GirlRelationshipRowView row;
                if (index < _spawnedRows.Count)
                {
                    row = _spawnedRows[index];
                }
                else
                {
                    row = Instantiate(_relationshipRowTemplate, _relationshipsContainer);
                    _spawnedRows.Add(row);
                }

                row.gameObject.SetActive(true);
                row.Bind(
                    girl.DisplayName,
                    girl.ResolveIconSprite(),
                    _relationshipService.GetPoints(girl.GirlId),
                    girl.MaxPoints,
                    _relationshipService.GetNormalizedProgress(girl.GirlId),
                    girl.PositiveThresholdRatio);
                index++;
            }

            for (int i = index; i < _spawnedRows.Count; i++)
            {
                _spawnedRows[i].gameObject.SetActive(false);
            }
        }

        private void RefreshDateGirls()
        {
            int index = 0;
            foreach (GirlConfigSO girl in _relationshipService.AllGirls)
            {
                DateGirlCardView card;
                if (index < _spawnedDateCards.Count)
                {
                    card = _spawnedDateCards[index];
                }
                else
                {
                    card = Instantiate(_dateGirlCardTemplate, _dateGirlsContainer);
                    _spawnedDateCards.Add(card);
                }

                card.gameObject.SetActive(true);
                card.Bind(
                    girl,
                    _relationshipService.GetPoints(girl.GirlId),
                    _relationshipService.GetNormalizedProgress(girl.GirlId),
                    HandleDateGirlSelected);
                index++;
            }

            for (int i = index; i < _spawnedDateCards.Count; i++)
            {
                _spawnedDateCards[i].gameObject.SetActive(false);
            }
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            _shopButton.onClick.AddListener(OnShopClicked);
            _workButton.onClick.AddListener(OnWorkClicked);
            _dateButton.onClick.AddListener(OpenDateSelect);
            _homeStatusButton.onClick.AddListener(OpenHomeStatus);
            _homeStatusBackButton.onClick.AddListener(ShowHomeScreen);
            _dateSelectBackButton.onClick.AddListener(ShowHomeScreen);
            _hardwareHomeButton.onClick.AddListener(ShowHomeScreen);
            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _shopButton.onClick.RemoveListener(OnShopClicked);
            _workButton.onClick.RemoveListener(OnWorkClicked);
            _dateButton.onClick.RemoveListener(OpenDateSelect);
            _homeStatusButton.onClick.RemoveListener(OpenHomeStatus);
            _homeStatusBackButton.onClick.RemoveListener(ShowHomeScreen);
            _dateSelectBackButton.onClick.RemoveListener(ShowHomeScreen);
            _hardwareHomeButton.onClick.RemoveListener(ShowHomeScreen);
            _listenersBound = false;
        }

        private void OnShopClicked()
        {
            _hidePhoneOnExit = false;
            ShopRequested?.Invoke();
        }

        private void OnWorkClicked()
        {
            _hidePhoneOnExit = false;
            WorkHubRequested?.Invoke();
        }

        private void HandleDateGirlSelected(string girlId)
        {
            _hidePhoneOnExit = true;
            DateGirlSelected?.Invoke(girlId);
        }

        private void OpenDateSelect()
        {
            _homeScreen.SetActive(false);
            _homeStatusScreen.SetActive(false);
            _dateSelectScreen.SetActive(true);
            RefreshDateGirls();
            RebuildScrollLayout(_dateSelectContentRect);
        }

        private void OpenHomeStatus()
        {
            _homeScreen.SetActive(false);
            _dateSelectScreen.SetActive(false);
            _homeStatusScreen.SetActive(true);
            Refresh();
            RebuildHomeStatusLayout();
        }

        private void RebuildHomeStatusLayout()
        {
            Canvas.ForceUpdateCanvases();
            _newsHeadlineText.ForceMeshUpdate();
            _newsDescText.ForceMeshUpdate();

            if (_newsDescText.transform.parent is RectTransform newsCardRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(newsCardRect);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_homeStatusContentRect);
        }

        private void ShowHomeScreen()
        {
            _homeStatusScreen.SetActive(false);
            _dateSelectScreen.SetActive(false);
            _homeScreen.SetActive(true);
        }

        private static void RebuildScrollLayout(RectTransform contentRect)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }
    }
}
