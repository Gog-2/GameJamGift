namespace Script.GameLoop.Ports
{
    public readonly struct WorkShiftModifiers
    {
        public readonly float ShiftDurationSeconds;
        public readonly int BaseRewardPerItem;
        public readonly float ConveyorSpeedMultiplier;
        public readonly float SpawnIntervalSeconds;

        public WorkShiftModifiers(
            float shiftDurationSeconds,
            int baseRewardPerItem,
            float conveyorSpeedMultiplier,
            float spawnIntervalSeconds)
        {
            ShiftDurationSeconds = shiftDurationSeconds;
            BaseRewardPerItem = baseRewardPerItem;
            ConveyorSpeedMultiplier = conveyorSpeedMultiplier;
            SpawnIntervalSeconds = spawnIntervalSeconds;
        }
    }
}
