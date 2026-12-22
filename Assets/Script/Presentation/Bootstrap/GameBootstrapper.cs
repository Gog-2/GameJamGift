using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;
using Script.GameLoop.States;
using Script.Player.Inventory;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using Script.Presentation.Audio;
using Script.Presentation.Background;
using Script.Presentation.UI.Date;
using Script.Presentation.UI.DaySummary;
using Script.Presentation.UI.Phone;
using Script.Presentation.UI.Shop;
using Script.Presentation.UI.Work;
using Script.Presentation.WorkFactory;
using UnityEngine;

namespace Script.Presentation.Bootstrap
{
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [Header("Configs")]
        [SerializeField] private ItemCatalogSO _itemCatalog;
        [SerializeField] private GameRulesConfigSO _gameRules;
        [SerializeField] private WorkUpgradeCatalogSO _workUpgradeCatalog;
        [SerializeField] private WorkShiftConfigSO[] _workShifts;
        [SerializeField] private GirlCatalogSO _girlCatalog;

        [Header("Scene References")]
        [SerializeField] private PlayerInventory _playerInventory;
        [SerializeField] private LocationBackgroundView _backgroundView;
        [SerializeField] private PhoneHubView _phoneHubView;
        [SerializeField] private ShopView _shopView;
        [SerializeField] private WorkHubView _workHubView;
        [SerializeField] private FactoryConveyorShiftActivity _workShiftActivity;
        [SerializeField] private DateView _dateView;
        [SerializeField] private DialogueBoxView _dialogueBoxView;
        [SerializeField] private DayEndView _dayEndView;
        [SerializeField] private GameOverView _gameOverView;
        [SerializeField] private GameAudioController _audioController;

        private GameLoopStateMachine _stateMachine;

        private void Awake()
        {
            var catalogService = new ItemCatalogService(_itemCatalog);
            var inventoryService = new InventoryService(catalogService);
            _playerInventory.Initialize(catalogService, inventoryService);

            var walletService = new WalletService(_gameRules.StartingMoney);
            var dayService = new DayService(_gameRules);
            var shopService = new ShopService(catalogService, inventoryService, walletService, dayService);
            var workService = new WorkService(walletService, _gameRules, _workUpgradeCatalog.Upgrades, _workShifts);
            var relationshipService = new RelationshipService(_girlCatalog);
            var dialogueRunner = new CsvDialogueRunner(relationshipService, _dialogueBoxView);

            _backgroundView.Initialize();
            _phoneHubView.Initialize(dayService, walletService, relationshipService, inventoryService, catalogService, _audioController);
            _shopView.Initialize(shopService, dayService, walletService, inventoryService, _audioController);
            _workHubView.Initialize(workService, walletService, _audioController);
            _workShiftActivity.Initialize();
            _dateView.Initialize(inventoryService, catalogService, relationshipService);
            _dialogueBoxView.Initialize();
            _dayEndView.Initialize(dayService, walletService, relationshipService);
            _gameOverView.Initialize(dayService, walletService, relationshipService);

            _stateMachine = new GameLoopStateMachine();
            _stateMachine.RegisterStates(new IGameState[]
            {
                new DayStartState(_stateMachine, _backgroundView, walletService, relationshipService),
                new PhoneHubState(_stateMachine, _backgroundView, _phoneHubView, relationshipService),
                new ShopState(_stateMachine, _backgroundView, _shopView, shopService),
                new WorkHubState(_stateMachine, _backgroundView, _workHubView, workService),
                new WorkShiftState(_stateMachine, _backgroundView, workService, _workShiftActivity, walletService),
                new DateState(_stateMachine, _backgroundView, _dateView, inventoryService, relationshipService, dialogueRunner),
                new DayEndState(_stateMachine, _backgroundView, _dayEndView, dayService),
                new GameOverState(_stateMachine, _backgroundView, _gameOverView, dayService, walletService, workService, relationshipService, inventoryService)
            });

            _audioController.Initialize(_stateMachine);
        }

        private void Start()
        {
            _stateMachine.TransitionToAsync(GameStateId.DayStart, destroyCancellationToken).Forget();
        }
    }
}
