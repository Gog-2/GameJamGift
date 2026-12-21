using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class WorkShiftState : IGameState, IPostEnterState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IWorkService _workService;
        private readonly IWorkShiftActivity _workShiftActivity;
        private readonly IWalletService _walletService;
        private CancellationToken _rootCt;
        private CancellationTokenSource _stateCts;

        public GameStateId Id => GameStateId.WorkShift;

        public WorkShiftState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IWorkService workService,
            IWorkShiftActivity workShiftActivity,
            IWalletService walletService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _workService = workService;
            _workShiftActivity = workShiftActivity;
            _walletService = walletService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _rootCt = ct;
            DisposeStateCts();
            _stateCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            await _backgroundView.SetLocationAsync(LocationId.WorkShift, _stateCts.Token);
        }

        public async UniTask OnAfterEnterAsync(CancellationToken ct)
        {
            var token = _stateCts.Token;
            WorkShiftModifiers modifiers = _workService.BuildShiftModifiers();
            WorkShiftResult result = await _workShiftActivity.RunShiftAsync(modifiers, token);

            token.ThrowIfCancellationRequested();
            _rootCt.ThrowIfCancellationRequested();

            if (result.EarnedMoney > 0)
            {
                _walletService.Add(result.EarnedMoney);
            }

            // Pass _rootCt instead of _stateCts.Token: ExitAsync cancels _stateCts before DayEndState.EnterAsync runs.
            await _stateMachine.TransitionToAsync(GameStateId.DayEnd, _rootCt);
        }

        public UniTask ExitAsync(CancellationToken ct)
        {
            DisposeStateCts();
            return UniTask.CompletedTask;
        }

        private void DisposeStateCts()
        {
            if (_stateCts == null)
            {
                return;
            }

            _stateCts.Cancel();
            _stateCts.Dispose();
            _stateCts = null;
        }
    }
}
