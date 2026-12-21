using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;

namespace Script.GameLoop.Ports
{
    public interface IDateView
    {
        event Action<string> GirlSelected;
        event Action<string> GiftDroppedOnCharacter;
        event Action TalkWithoutGiftRequested;

        void ShowGirlSelection(IReadOnlyCollection<GirlConfigSO> girls);
        void ShowDateStage(GirlConfigSO girl, bool hasGiftsAvailable);
        void SetGiftPhaseInteractable(bool interactable);
        void RefreshRelationshipBar(string girlId);
        UniTask ShowAsync(CancellationToken ct);
        UniTask HideAsync(CancellationToken ct);
    }
}
