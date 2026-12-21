using System;

namespace Script.GameLoop.Services
{
    public sealed class WalletService : IWalletService
    {
        private readonly int _startingMoney;

        public event Action<int> BalanceChanged;

        public int Balance { get; private set; }
        public int EarnedToday { get; private set; }
        public int SpentToday { get; private set; }

        public WalletService(int startingMoney)
        {
            if (startingMoney < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingMoney));
            }

            _startingMoney = startingMoney;
            Balance = startingMoney;
        }

        public bool CanAfford(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            return Balance >= amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (Balance < amount)
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            Balance -= amount;
            SpentToday += amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void Add(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0)
            {
                return;
            }

            Balance += amount;
            EarnedToday += amount;
            BalanceChanged?.Invoke(Balance);
        }

        public void ResetDailyStats()
        {
            EarnedToday = 0;
            SpentToday = 0;
        }

        public void Reset()
        {
            Balance = _startingMoney;
            EarnedToday = 0;
            SpentToday = 0;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
