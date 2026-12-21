using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class PhoneHubState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IPhoneHubView _phoneHubView;
        private readonly IRelationshipService _relationshipService;
        private CancellationToken _activeCt;

        public GameStateId Id => GameStateId.PhoneHub;

        public PhoneHubState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IPhoneHubView phoneHubView,
            IRelationshipService relationshipService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _phoneHubView = phoneHubView;
            _relationshipService = relationshipService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _activeCt = ct;
            await _backgroundView.SetLocationAsync(LocationId.Bedroom, ct);

            _phoneHubView.ShopRequested += OnShopRequested;
            _phoneHubView.WorkHubRequested += OnWorkHubRequested;
            _phoneHubView.DateRequested += OnDateRequested;
            _phoneHubView.DateGirlSelected += OnDateGirlSelected;
            _phoneHubView.Refresh();
            await _phoneHubView.ShowAsync(ct);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _phoneHubView.ShopRequested -= OnShopRequested;
            _phoneHubView.WorkHubRequested -= OnWorkHubRequested;
            _phoneHubView.DateRequested -= OnDateRequested;
            _phoneHubView.DateGirlSelected -= OnDateGirlSelected;
            await _phoneHubView.HideAsync(ct);
        }

        private void OnShopRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.Shop, _activeCt).Forget();
        }

        private void OnWorkHubRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.WorkHub, _activeCt).Forget();
        }

        private void OnDateRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.Date, _activeCt).Forget();
        }

        private void OnDateGirlSelected(string girlId)
        {
            if (!_relationshipService.SelectDateGirl(girlId))
            {
                return;
            }

            _stateMachine.TransitionToAsync(GameStateId.Date, _activeCt).Forget();
        }
    }
}
