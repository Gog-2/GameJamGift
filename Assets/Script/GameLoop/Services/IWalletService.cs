using System;

namespace Script.GameLoop.Services
{
    public interface IWalletService
    {
        event Action<int> BalanceChanged;

        int Balance { get; }
        int EarnedToday { get; }
        int SpentToday { get; }

        bool CanAfford(int amount);
        bool TrySpend(int amount);
        void Add(int amount);
        void ResetDailyStats();
        void Reset();
    }
}
