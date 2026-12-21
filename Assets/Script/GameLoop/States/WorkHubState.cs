using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class WorkHubState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IWorkHubView _workHubView;
        private readonly IWorkService _workService;
        private CancellationToken _activeCt;

        public GameStateId Id => GameStateId.WorkHub;

        public WorkHubState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IWorkHubView workHubView,
            IWorkService workService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _workHubView = workHubView;
            _workService = workService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _activeCt = ct;
            await _backgroundView.SetLocationAsync(LocationId.WorkHub, ct);

            _workHubView.UpgradeBuyRequested += OnUpgradeBuyRequested;
            _workHubView.ShiftSelected += OnShiftSelected;
            _workHubView.StartShiftRequested += OnStartShiftRequested;
            _workHubView.BackRequested += OnBackRequested;
            _workHubView.Refresh();
            await _workHubView.ShowAsync(ct);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _workHubView.UpgradeBuyRequested -= OnUpgradeBuyRequested;
            _workHubView.ShiftSelected -= OnShiftSelected;
            _workHubView.StartShiftRequested -= OnStartShiftRequested;
            _workHubView.BackRequested -= OnBackRequested;
            await _workHubView.HideAsync(ct);
        }

        private void OnUpgradeBuyRequested(string upgradeId)
        {
            if (_workService.TryBuyUpgrade(upgradeId))
            {
                _workHubView.Refresh();
            }
        }

        private void OnShiftSelected(string shiftId)
        {
            if (_workService.SelectShift(shiftId))
            {
                _workHubView.Refresh();
            }
        }

        private void OnStartShiftRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.WorkShift, _activeCt).Forget();
        }

        private void OnBackRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.PhoneHub, _activeCt).Forget();
        }
    }
}
