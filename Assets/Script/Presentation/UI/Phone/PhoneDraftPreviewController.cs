using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Phone
{
    public sealed class PhoneDraftPreviewController : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private GameObject _homeScreen;
        [SerializeField] private GameObject _homeInventoryScreen;
        [SerializeField] private GameObject _shopScreen;
        [SerializeField] private GameObject _workHubScreen;

        [Header("Navigation Buttons")]
        [SerializeField] private Button _openHomeInventoryButton;
        [SerializeField] private Button _openShopButton;
        [SerializeField] private Button _openWorkButton;
        [SerializeField] private Button _homeInventoryBackButton;
        [SerializeField] private Button _shopBackButton;
        [SerializeField] private Button _workBackButton;
        [SerializeField] private Button _hardwareHomeButton;

        [Header("WorkHub Tabs")]
        [SerializeField] private Button _shiftsTabButton;
        [SerializeField] private Button _upgradesTabButton;
        [SerializeField] private GameObject _shiftsContentRoot;
        [SerializeField] private GameObject _upgradesContentRoot;
        [SerializeField] private Image _shiftsTabImage;
        [SerializeField] private Image _upgradesTabImage;

        [Header("Tab Colors")]
        [SerializeField] private Color _activeTabColor = new Color(0.55f, 0.82f, 0.72f, 1f);
        [SerializeField] private Color _inactiveTabColor = new Color(0.76f, 0.85f, 0.89f, 1f);

        private void OnEnable()
        {
            _openHomeInventoryButton.onClick.AddListener(ShowHomeInventory);
            _openShopButton.onClick.AddListener(ShowShop);
            _openWorkButton.onClick.AddListener(ShowWorkHub);
            _homeInventoryBackButton.onClick.AddListener(ShowHome);
            _shopBackButton.onClick.AddListener(ShowHome);
            _workBackButton.onClick.AddListener(ShowHome);
            _hardwareHomeButton.onClick.AddListener(ShowHome);
            _shiftsTabButton.onClick.AddListener(ShowShiftsTab);
            _upgradesTabButton.onClick.AddListener(ShowUpgradesTab);
        }

        private void OnDisable()
        {
            _openHomeInventoryButton.onClick.RemoveListener(ShowHomeInventory);
            _openShopButton.onClick.RemoveListener(ShowShop);
            _openWorkButton.onClick.RemoveListener(ShowWorkHub);
            _homeInventoryBackButton.onClick.RemoveListener(ShowHome);
            _shopBackButton.onClick.RemoveListener(ShowHome);
            _workBackButton.onClick.RemoveListener(ShowHome);
            _hardwareHomeButton.onClick.RemoveListener(ShowHome);
            _shiftsTabButton.onClick.RemoveListener(ShowShiftsTab);
            _upgradesTabButton.onClick.RemoveListener(ShowUpgradesTab);
        }

        private void Start()
        {
            ShowHome();
            ShowShiftsTab();
        }

        public void ShowHome()
        {
            _homeScreen.SetActive(true);
            _homeInventoryScreen.SetActive(false);
            _shopScreen.SetActive(false);
            _workHubScreen.SetActive(false);
        }

        public void ShowHomeInventory()
        {
            _homeScreen.SetActive(false);
            _homeInventoryScreen.SetActive(true);
            _shopScreen.SetActive(false);
            _workHubScreen.SetActive(false);
        }

        public void ShowShop()
        {
            _homeScreen.SetActive(false);
            _homeInventoryScreen.SetActive(false);
            _shopScreen.SetActive(true);
            _workHubScreen.SetActive(false);
        }

        public void ShowWorkHub()
        {
            _homeScreen.SetActive(false);
            _homeInventoryScreen.SetActive(false);
            _shopScreen.SetActive(false);
            _workHubScreen.SetActive(true);
            ShowShiftsTab();
        }

        public void ShowShiftsTab()
        {
            _shiftsContentRoot.SetActive(true);
            _upgradesContentRoot.SetActive(false);
            _shiftsTabImage.color = _activeTabColor;
            _upgradesTabImage.color = _inactiveTabColor;
        }

        public void ShowUpgradesTab()
        {
            _shiftsContentRoot.SetActive(false);
            _upgradesContentRoot.SetActive(true);
            _shiftsTabImage.color = _inactiveTabColor;
            _upgradesTabImage.color = _activeTabColor;
        }
    }
}
