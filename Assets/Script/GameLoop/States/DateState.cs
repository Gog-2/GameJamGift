using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;
using Script.Player.Inventory.Services;

namespace Script.GameLoop.States
{
    public sealed class DateState : IGameState
    {
        private readonly IGameLoopStateMachine _stateMachine;
        private readonly IBackgroundView _backgroundView;
        private readonly IDateView _dateView;
        private readonly IInventoryService _inventoryService;
        private readonly IRelationshipService _relationshipService;
        private readonly IDialogueRunner _dialogueRunner;

        private CancellationToken _rootCt;
        private CancellationTokenSource _stateCts;
        private GirlConfigSO _selectedGirl;
        private bool _isSequenceRunning;

        public GameStateId Id => GameStateId.Date;

        public DateState(
            IGameLoopStateMachine stateMachine,
            IBackgroundView backgroundView,
            IDateView dateView,
            IInventoryService inventoryService,
            IRelationshipService relationshipService,
            IDialogueRunner dialogueRunner)
        {
            _stateMachine = stateMachine;
            _backgroundView = backgroundView;
            _dateView = dateView;
            _inventoryService = inventoryService;
            _relationshipService = relationshipService;
            _dialogueRunner = dialogueRunner;
        }

        public async UniTask EnterAsync(CancellationToken ct)
        {
            _rootCt = ct;
            DisposeStateCts();
            _stateCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _selectedGirl = _relationshipService.SelectedDateGirl;
            _isSequenceRunning = false;

            _dateView.GirlSelected += OnGirlSelected;
            _dateView.GiftDroppedOnCharacter += OnGiftDroppedOnCharacter;
            _dateView.TalkWithoutGiftRequested += OnTalkWithoutGiftRequested;

            if (_selectedGirl != null)
            {
                await _backgroundView.SetLocationAsync(_selectedGirl.DateLocation, _stateCts.Token);
                _dateView.ShowDateStage(_selectedGirl, _inventoryService.UniqueItemCount > 0);
                _dateView.RefreshRelationshipBar(_selectedGirl.GirlId);
                _dateView.SetGiftPhaseInteractable(true);
                await _dateView.ShowAsync(_stateCts.Token);
                return;
            }

            await _backgroundView.SetLocationAsync(LocationId.Cafe, _stateCts.Token);
            _dateView.ShowGirlSelection(_relationshipService.AllGirls);
            await _dateView.ShowAsync(_stateCts.Token);
        }

        public async UniTask ExitAsync(CancellationToken ct)
        {
            _dateView.GirlSelected -= OnGirlSelected;
            _dateView.GiftDroppedOnCharacter -= OnGiftDroppedOnCharacter;
            _dateView.TalkWithoutGiftRequested -= OnTalkWithoutGiftRequested;

            DisposeStateCts();

            _relationshipService.ClearSelectedDateGirl();
            _selectedGirl = null;
            _isSequenceRunning = false;
            await _dateView.HideAsync(ct);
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

        private void OnGirlSelected(string girlId)
        {
            if (_isSequenceRunning)
            {
                return;
            }

            if (!_relationshipService.TryGetGirlConfig(girlId, out var girl))
            {
                return;
            }

            SelectGirlAsync(girl, _stateCts.Token).Forget();
        }

        private async UniTaskVoid SelectGirlAsync(GirlConfigSO girl, CancellationToken ct)
        {
            try
            {
                _selectedGirl = girl;
                await _backgroundView.SetLocationAsync(girl.DateLocation, ct);
                _dateView.ShowDateStage(girl, _inventoryService.UniqueItemCount > 0);
                _dateView.RefreshRelationshipBar(girl.GirlId);
                _dateView.SetGiftPhaseInteractable(true);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnGiftDroppedOnCharacter(string itemId)
        {
            if (_isSequenceRunning || _selectedGirl == null)
            {
                return;
            }

            if (!_inventoryService.TryRemoveItem(itemId, 1))
            {
                return;
            }

            RunDateSequenceAsync(itemId, _stateCts.Token).Forget();
        }

        private void OnTalkWithoutGiftRequested()
        {
            if (_isSequenceRunning || _selectedGirl == null)
            {
                return;
            }

            RunDateSequenceAsync(null, _stateCts.Token).Forget();
        }

        private async UniTaskVoid RunDateSequenceAsync(string giftItemId, CancellationToken ct)
        {
            _isSequenceRunning = true;
            _dateView.SetGiftPhaseInteractable(false);

            try
            {
                string girlId = _selectedGirl.GirlId;

                if (!string.IsNullOrEmpty(giftItemId))
                {
                    await _dialogueRunner.PlayGiftReactionAsync(girlId, giftItemId, ct);
                    _dateView.RefreshRelationshipBar(girlId);
                }

                DialoguePoolType poolType = _relationshipService.SelectDialoguePool(girlId);
                await _dialogueRunner.PlayPoolDialogueAsync(girlId, poolType, ct);

                _relationshipService.MarkMet(girlId);
                _dateView.RefreshRelationshipBar(girlId);

                ct.ThrowIfCancellationRequested();
                _rootCt.ThrowIfCancellationRequested();

                // Pass _rootCt instead of _stateCts.Token: ExitAsync cancels _stateCts before DayEndState.EnterAsync runs.
                await _stateMachine.TransitionToAsync(GameStateId.DayEnd, _rootCt);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _isSequenceRunning = false;
            }
        }
    }
}
