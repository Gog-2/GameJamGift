using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "WorkShiftConfig", menuName = "GameJamGift/GameLoop/Work Shift Config")]
    public sealed class WorkShiftConfigSO : ScriptableObject
    {
        [SerializeField] private string _shiftId;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField, Min(1f)] private float _durationSeconds = 30f;
        [SerializeField, Min(0)] private int _baseRewardPerItem = 10;
        [SerializeField, Min(0.1f)] private float _conveyorSpeedMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float _spawnIntervalSeconds = 1.5f;

        public string ShiftId => _shiftId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public float DurationSeconds => _durationSeconds;
        public int BaseRewardPerItem => _baseRewardPerItem;
        public float ConveyorSpeedMultiplier => _conveyorSpeedMultiplier;
        public float SpawnIntervalSeconds => _spawnIntervalSeconds;
    }
}
