using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "WorkUpgradeConfig", menuName = "GameJamGift/GameLoop/Work Upgrade Config")]
    public sealed class WorkUpgradeConfigSO : ScriptableObject
    {
        [SerializeField] private string _upgradeId;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField, Min(0)] private int _cost;
        [SerializeField] private Sprite _icon;

        [Header("Shift Modifiers")]
        [SerializeField] private float _shiftDurationBonusSeconds;
        [SerializeField] private int _rewardPerItemBonus;
        [SerializeField] private float _conveyorSpeedMultiplierDelta;
        [SerializeField] private float _spawnIntervalDeltaSeconds;

        public string UpgradeId => _upgradeId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public int Cost => _cost;
        public Sprite Icon => _icon;
        public float ShiftDurationBonusSeconds => _shiftDurationBonusSeconds;
        public int RewardPerItemBonus => _rewardPerItemBonus;
        public float ConveyorSpeedMultiplierDelta => _conveyorSpeedMultiplierDelta;
        public float SpawnIntervalDeltaSeconds => _spawnIntervalDeltaSeconds;
    }
}
