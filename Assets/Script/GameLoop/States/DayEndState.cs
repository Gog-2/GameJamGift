using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class DayEndState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IDayEndView _dayEndView;
        private readonly IDayService _dayService;
        private CancellationToken _activeCt;

        public GameStateId Id => GameStateId.DayEnd;

        public DayEndState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IDayEndView dayEndView,
            IDayService dayService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _dayEndView = dayEndView;
            _dayService = dayService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _activeCt = ct;
            await _backgroundView.SetLocationAsync(LocationId.DayEnd, ct);

            _dayEndView.NextDayRequested += OnNextDayRequested;
            _dayEndView.Refresh();
            await _dayEndView.ShowAsync(ct);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _dayEndView.NextDayRequested -= OnNextDayRequested;
            await _dayEndView.HideAsync(ct);
        }

        private void OnNextDayRequested()
        {
            if (_stateMachine.IsTransitioning)
            {
                return;
            }

            if (_dayService.IsFinalDay)
            {
                _stateMachine.TransitionToAsync(GameStateId.GameOver, _activeCt).Forget();
                return;
            }

            _dayService.AdvanceDay();
            _stateMachine.TransitionToAsync(GameStateId.DayStart, _activeCt).Forget();
        }
    }
}
