using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class DayStartState : IGameState, IPostEnterState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IWalletService _walletService;
        private readonly IRelationshipService _relationshipService;

        public GameStateId Id => GameStateId.DayStart;

        public DayStartState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IWalletService walletService,
            IRelationshipService relationshipService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _walletService = walletService;
            _relationshipService = relationshipService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _walletService.ResetDailyStats();
            _relationshipService.ResetDailyStats();
            await _backgroundView.SetLocationAsync(LocationId.Bedroom, ct);
        }

        public async UniTask OnAfterEnterAsync(CancellationToken ct)
        {
            await _stateMachine.TransitionToAsync(GameStateId.PhoneHub, ct);
        }

        public UniTask ExitAsync(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }
    }
}
