namespace Script.GameLoop.Ports
{
    public readonly struct WorkShiftResult
    {
        public readonly int EarnedMoney;
        public readonly int SortedCount;
        public readonly int MissedCount;

        public WorkShiftResult(int earnedMoney, int sortedCount, int missedCount)
        {
            EarnedMoney = earnedMoney;
            SortedCount = sortedCount;
            MissedCount = missedCount;
        }
    }
}
