using System;
using System.Collections.Generic;
using Script.GameLoop.Configs;
using UnityEngine;

namespace Script.GameLoop.Services
{
    public sealed class RelationshipService : IRelationshipService
    {
        private readonly Dictionary<string, GirlConfigSO> _configs;
        private readonly Dictionary<string, GirlRelationshipState> _states;
        private GirlConfigSO _selectedDateGirl;

        public event Action<string, int, int> PointsChanged;

        public IReadOnlyCollection<GirlConfigSO> AllGirls => _configs.Values;
        public GirlConfigSO SelectedDateGirl => _selectedDateGirl;

        public RelationshipService(GirlCatalogSO catalog)
            : this(catalog.Girls)
        {
        }

        public RelationshipService(IReadOnlyList<GirlConfigSO> girls)
        {
            _configs = new Dictionary<string, GirlConfigSO>(girls.Count, StringComparer.OrdinalIgnoreCase);
            _states = new Dictionary<string, GirlRelationshipState>(girls.Count, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < girls.Count; i++)
            {
                var girl = girls[i];
                _configs.Add(girl.GirlId, girl);
                _states.Add(girl.GirlId, new GirlRelationshipState(girl.GirlId));
            }
        }

        public GirlConfigSO GetGirlConfig(string girlId) => _configs[girlId];

        public bool TryGetGirlConfig(string girlId, out GirlConfigSO config) => _configs.TryGetValue(girlId, out config);

        public bool SelectDateGirl(string girlId)
        {
            if (string.IsNullOrWhiteSpace(girlId) || !_configs.TryGetValue(girlId, out var config))
            {
                return false;
            }

            _selectedDateGirl = config;
            return true;
        }

        public void ClearSelectedDateGirl()
        {
            _selectedDateGirl = null;
        }

        public int GetPoints(string girlId) => _states[girlId].Points;

        public int GetPointsDeltaToday(string girlId) => _states[girlId].PointsDeltaToday;

        public bool HasMet(string girlId) => _states[girlId].HasMet;

        public float GetNormalizedProgress(string girlId)
        {
            var config = _configs[girlId];
            var state = _states[girlId];
            if (config.MaxPoints <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01((float)state.Points / config.MaxPoints);
        }

        public void AddPoints(string girlId, int delta)
        {
            var state = _states[girlId];
            if (delta == 0)
            {
                return;
            }

            state.AddPoints(delta);
            PointsChanged?.Invoke(state.GirlId, state.Points, delta);
        }

        public void MarkMet(string girlId) => _states[girlId].MarkMet();

        public void MarkDialogueCompleted(string girlId, string dialogueId)
        {
            _states[girlId].MarkDialogueCompleted(dialogueId);
        }

        public bool IsDialogueCompleted(string girlId, string dialogueId)
        {
            return _states[girlId].IsDialogueCompleted(dialogueId);
        }

        public DialoguePoolType SelectDialoguePool(string girlId)
        {
            var config = _configs[girlId];
            var state = _states[girlId];

            if (!state.HasMet)
            {
                return DialoguePoolType.Initial;
            }

            return GetNormalizedProgress(girlId) >= config.PositiveThresholdRatio
                ? DialoguePoolType.Positive
                : DialoguePoolType.Neutral;
        }

        public void ResetDailyStats()
        {
            foreach (var state in _states.Values)
            {
                state.ResetDailyDelta();
            }
        }

        public void Reset()
        {
            _selectedDateGirl = null;
            foreach (var state in _states.Values)
            {
                state.Reset();
            }
        }
    }
}
