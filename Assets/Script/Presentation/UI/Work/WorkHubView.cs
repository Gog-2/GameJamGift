using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.Presentation.Audio;
using Script.Presentation.UI.Phone;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Work
{
    public sealed class WorkHubView : MonoBehaviour, IWorkHubView
    {
        [SerializeField] private PhoneRootAnimator _phoneAnimator;
        [SerializeField] private GameObject _screenRoot;
        [SerializeField] private TMP_Text _balanceText;

        [Header("Tabs")]
        [SerializeField] private Button _shiftsTabButton;
        [SerializeField] private Button _upgradesTabButton;
        [SerializeField] private GameObject _shiftsContentRoot;
        [SerializeField] private GameObject _upgradesContentRoot;
        [SerializeField] private Image _shiftsTabImage;
        [SerializeField] private Image _upgradesTabImage;

        [Header("Lists")]
        [SerializeField] private Transform _shiftsContainer;
        [SerializeField] private WorkShiftCardView _shiftCardTemplate;
        [SerializeField] private Transform _upgradesContainer;
        [SerializeField] private WorkUpgradeCardView _upgradeCardTemplate;

        [Header("Buttons")]
        [SerializeField] private Button _startShiftButton;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _hardwareHomeButton;

        [Header("Colors")]
        [SerializeField] private Color _activeTabColor = new Color(0.55f, 0.82f, 0.72f, 1f);
        [SerializeField] private Color _inactiveTabColor = new Color(0.76f, 0.85f, 0.89f, 1f);
        [SerializeField] private Color _selectedShiftColor = new Color(0.72f, 0.94f, 0.78f, 1f);
        [SerializeField] private Color _normalShiftColor = Color.white;

        public event Action<string> UpgradeBuyRequested;
        public event Action<string> ShiftSelected;
        public event Action StartShiftRequested;
        public event Action BackRequested;

        private readonly List<WorkShiftCardView> _spawnedShifts = new();
        private readonly List<WorkUpgradeCardView> _spawnedUpgrades = new();
        private IWorkService _workService;
        private IWalletService _walletService;
        private GameAudioController _audioController;
        private bool _hidePhoneOnExit;
        private bool _listenersBound;

        public void Initialize(IWorkService workService, IWalletService walletService, GameAudioController audioController)
        {
            _workService = workService;
            _walletService = walletService;
            _audioController = audioController;
            _shiftCardTemplate.gameObject.SetActive(false);
            _upgradeCardTemplate.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            _balanceText.text = _walletService.Balance.ToString();
            RefreshShifts();
            RefreshUpgrades();
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            _hidePhoneOnExit = false;
            _screenRoot.SetActive(true);
            ShowShiftsTab();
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

            _screenRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void RefreshShifts()
        {
            int index = 0;
            WorkShiftConfigSO selected = _workService.SelectedShift;

            foreach (WorkShiftConfigSO shift in _workService.AvailableShifts)
            {
                WorkShiftCardView card;
                if (index < _spawnedShifts.Count)
                {
                    card = _spawnedShifts[index];
                }
                else
                {
                    card = Instantiate(_shiftCardTemplate, _shiftsContainer);
                    _spawnedShifts.Add(card);
                }

                bool isSelected = selected != null && selected.ShiftId == shift.ShiftId;
                card.gameObject.SetActive(true);
                card.Bind(shift, isSelected, _selectedShiftColor, _normalShiftColor, HandleShiftSelected);
                index++;
            }

            for (int i = index; i < _spawnedShifts.Count; i++)
            {
                _spawnedShifts[i].gameObject.SetActive(false);
            }
        }

        private void RefreshUpgrades()
        {
            int index = 0;
            foreach (WorkUpgradeConfigSO upgrade in _workService.AllUpgrades)
            {
                WorkUpgradeCardView card;
                if (index < _spawnedUpgrades.Count)
                {
                    card = _spawnedUpgrades[index];
                }
                else
                {
                    card = Instantiate(_upgradeCardTemplate, _upgradesContainer);
                    _spawnedUpgrades.Add(card);
                }

                bool isPurchased = _workService.IsUpgradePurchased(upgrade.UpgradeId);
                bool canBuy = _workService.CanBuyUpgrade(upgrade.UpgradeId);
                card.gameObject.SetActive(true);
                card.Bind(upgrade, isPurchased, canBuy, HandleUpgradeBuyClicked);
                index++;
            }

            for (int i = index; i < _spawnedUpgrades.Count; i++)
            {
                _spawnedUpgrades[i].gameObject.SetActive(false);
            }
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            _shiftsTabButton.onClick.AddListener(OnShiftsTabClicked);
            _upgradesTabButton.onClick.AddListener(OnUpgradesTabClicked);
            _startShiftButton.onClick.AddListener(HandleStartShiftClicked);
            _backButton.onClick.AddListener(HandleBackClicked);
            _hardwareHomeButton.onClick.AddListener(HandleBackClicked);
            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _shiftsTabButton.onClick.RemoveListener(OnShiftsTabClicked);
            _upgradesTabButton.onClick.RemoveListener(OnUpgradesTabClicked);
            _startShiftButton.onClick.RemoveListener(HandleStartShiftClicked);
            _backButton.onClick.RemoveListener(HandleBackClicked);
            _hardwareHomeButton.onClick.RemoveListener(HandleBackClicked);
            _listenersBound = false;
        }

        private void OnShiftsTabClicked()
        {
            _audioController.PlayClick();
            ShowShiftsTab();
        }

        private void OnUpgradesTabClicked()
        {
            _audioController.PlayClick();
            ShowUpgradesTab();
        }

        private void ShowShiftsTab()
        {
            _shiftsContentRoot.SetActive(true);
            _upgradesContentRoot.SetActive(false);
            _shiftsTabImage.color = _activeTabColor;
            _upgradesTabImage.color = _inactiveTabColor;
        }

        private void ShowUpgradesTab()
        {
            _shiftsContentRoot.SetActive(false);
            _upgradesContentRoot.SetActive(true);
            _shiftsTabImage.color = _inactiveTabColor;
            _upgradesTabImage.color = _activeTabColor;
        }

        private void HandleShiftSelected(string shiftId)
        {
            _audioController.PlayClick();
            ShiftSelected?.Invoke(shiftId);
        }

        private void HandleUpgradeBuyClicked(string upgradeId)
        {
            _audioController.PlayClick();
            UpgradeBuyRequested?.Invoke(upgradeId);
        }

        private void HandleStartShiftClicked()
        {
            _audioController.PlayClick();
            _hidePhoneOnExit = true;
            StartShiftRequested?.Invoke();
        }

        private void HandleBackClicked()
        {
            _audioController.PlayClick();
            _hidePhoneOnExit = false;
            BackRequested?.Invoke();
        }
    }
}
