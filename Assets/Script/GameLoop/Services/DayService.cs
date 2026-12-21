using System;
using System.Collections.Generic;
using Script.GameLoop.Configs;
using Script.Player.Inventory;
using Script.Player.Inventory.Configs;

namespace Script.GameLoop.Services
{
    public sealed class DayService : IDayService
    {
        private readonly IReadOnlyList<DayNewsConfigSO> _dailyNews;

        public event Action<int> DayChanged;

        public int CurrentDay { get; private set; }
        public int MaxDays { get; }
        public bool IsFinalDay => CurrentDay >= MaxDays;
        public DayNewsConfigSO CurrentNews { get; private set; }
        public TypeItem? DiscountedItemType =>
            CurrentNews != null && CurrentNews.HasDiscount
                ? CurrentNews.DiscountedItemType
                : null;

        public DayService(GameRulesConfigSO rules)
            : this(rules.MaxDays, rules.DailyNews)
        {
        }

        public DayService(int maxDays, IReadOnlyList<DayNewsConfigSO> dailyNews = null)
        {
            if (maxDays < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDays));
            }

            MaxDays = maxDays;
            _dailyNews = dailyNews;
            CurrentDay = 1;
            UpdateCurrentNews();
        }

        public int GetEffectivePrice(ItemConfigSO item)
        {
            if (CurrentNews != null && CurrentNews.HasDiscount && item.ItemType == CurrentNews.DiscountedItemType)
            {
                if (item.Price <= 0)
                {
                    return 0;
                }

                int discounted = (int)Math.Round(item.Price * CurrentNews.PriceMultiplier, MidpointRounding.AwayFromZero);
                return Math.Max(1, discounted);
            }

            return item.Price;
        }

        public bool AdvanceDay()
        {
            if (IsFinalDay)
            {
                return false;
            }

            CurrentDay++;
            UpdateCurrentNews();
            DayChanged?.Invoke(CurrentDay);
            return true;
        }

        public void Reset()
        {
            CurrentDay = 1;
            UpdateCurrentNews();
            DayChanged?.Invoke(CurrentDay);
        }

        private void UpdateCurrentNews()
        {
            if (_dailyNews == null || _dailyNews.Count == 0)
            {
                CurrentNews = null;
                return;
            }

            int index = CurrentDay - 1;
            CurrentNews = index >= 0 && index < _dailyNews.Count ? _dailyNews[index] : null;
        }
    }
}
