using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;

namespace Script.GameLoop.States
{
    public sealed class ShopState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IShopView _shopView;
        private readonly IShopService _shopService;
        private CancellationToken _activeCt;

        public GameStateId Id => GameStateId.Shop;

        public ShopState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IShopView shopView,
            IShopService shopService)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _shopView = shopView;
            _shopService = shopService;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _activeCt = ct;
            await _backgroundView.SetLocationAsync(LocationId.Shop, ct);

            _shopView.BuyRequested += OnBuyRequested;
            _shopView.BackRequested += OnBackRequested;
            _shopView.Refresh();
            await _shopView.ShowAsync(ct);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _shopView.BuyRequested -= OnBuyRequested;
            _shopView.BackRequested -= OnBackRequested;
            await _shopView.HideAsync(ct);
        }

        private void OnBuyRequested(string itemId)
        {
            if (_shopService.TryPurchase(itemId, out _))
            {
                _shopView.Refresh();
            }
        }

        private void OnBackRequested()
        {
            _stateMachine.TransitionToAsync(GameStateId.PhoneHub, _activeCt).Forget();
        }
    }
}
