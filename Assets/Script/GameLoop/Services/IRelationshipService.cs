using System;
using System.Collections.Generic;
using Script.GameLoop.Configs;

namespace Script.GameLoop.Services
{
    public interface IRelationshipService
    {
        event Action<string, int, int> PointsChanged;

        IReadOnlyCollection<GirlConfigSO> AllGirls { get; }
        GirlConfigSO SelectedDateGirl { get; }

        GirlConfigSO GetGirlConfig(string girlId);
        bool TryGetGirlConfig(string girlId, out GirlConfigSO config);
        bool SelectDateGirl(string girlId);
        void ClearSelectedDateGirl();
        int GetPoints(string girlId);
        int GetPointsDeltaToday(string girlId);
        float GetNormalizedProgress(string girlId);
        bool HasMet(string girlId);
        void AddPoints(string girlId, int delta);
        void MarkMet(string girlId);
        void MarkDialogueCompleted(string girlId, string dialogueId);
        bool IsDialogueCompleted(string girlId, string dialogueId);
        DialoguePoolType SelectDialoguePool(string girlId);
        void ResetDailyStats();
        void Reset();
    }
}
