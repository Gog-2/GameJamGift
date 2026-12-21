using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;
using Script.Player.Inventory.Services;

namespace Script.GameLoop.States
{
    public sealed class GameOverState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IGameOverView _gameOverView;
        private readonly IDayService _dayService;
        private readonly IWalletService _walletService;
        private readonly IWorkService _workService;
        private readonly IRelationshipService _relationshipService;
        private readonly IInventoryService _inventoryService;
        private CancellationToken _activeCt;

        public GameStateId Id => GameStateId.GameOver;

        public GameOverState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IGameOverView gameOverView,
            IDayService dayService,
            IWalletService walletService,
            IWorkService workService,
            IRelationshipService relationshipService,
            IInventoryService inventoryService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _gameOverView = gameOverView;
            _dayService = dayService;
            _walletService = walletService;
            _workService = workService;
            _relationshipService = relationshipService;
            _inventoryService = inventoryService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _activeCt = ct;
            await _backgroundView.SetLocationAsync(LocationId.GameOver, ct);

            _gameOverView.RestartRequested += OnRestartRequested;
            _gameOverView.Refresh();
            await _gameOverView.ShowAsync(ct);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _gameOverView.RestartRequested -= OnRestartRequested;
            await _gameOverView.HideAsync(ct);
        }

        private void OnRestartRequested()
        {
            if (_stateMachine.IsTransitioning)
            {
                return;
            }

            _dayService.Reset();
            _walletService.Reset();
            _workService.Reset();
            _relationshipService.Reset();
            _inventoryService.Clear();

            _stateMachine.TransitionToAsync(GameStateId.DayStart, _activeCt).Forget();
        }
    }
}
