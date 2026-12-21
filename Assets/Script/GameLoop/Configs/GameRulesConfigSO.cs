using System.Collections.Generic;
using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "GameRulesConfig", menuName = "GameJamGift/GameLoop/Game Rules Config")]
    public sealed class GameRulesConfigSO : ScriptableObject
    {
        [SerializeField, Min(1)] private int _maxDays = 7;
        [SerializeField, Min(0)] private int _startingMoney = 100;

        [Header("Default Work Shift")]
        [SerializeField, Min(1f)] private float _defaultShiftDurationSeconds = 30f;
        [SerializeField, Min(0)] private int _defaultBaseRewardPerItem = 10;
        [SerializeField, Min(0.1f)] private float _defaultConveyorSpeedMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float _defaultSpawnIntervalSeconds = 1.5f;

        [Header("Daily News")]
        [SerializeField] private List<DayNewsConfigSO> _dailyNews = new();

        public int MaxDays => _maxDays;
        public int StartingMoney => _startingMoney;
        public float DefaultShiftDurationSeconds => _defaultShiftDurationSeconds;
        public int DefaultBaseRewardPerItem => _defaultBaseRewardPerItem;
        public float DefaultConveyorSpeedMultiplier => _defaultConveyorSpeedMultiplier;
        public float DefaultSpawnIntervalSeconds => _defaultSpawnIntervalSeconds;
        public IReadOnlyList<DayNewsConfigSO> DailyNews => _dailyNews;
    }
}
