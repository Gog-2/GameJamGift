using Script.Player.Inventory;
using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "DayNewsConfig", menuName = "GameJamGift/GameLoop/Day News Config")]
    public sealed class DayNewsConfigSO : ScriptableObject
    {
        [SerializeField] private string _headline;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private bool _hasDiscount;
        [SerializeField] private TypeItem _discountedItemType;
        [SerializeField, Range(0.1f, 2f)] private float _priceMultiplier = 1f;

        public string Headline => _headline;
        public string Description => _description;
        public bool HasDiscount => _hasDiscount;
        public TypeItem DiscountedItemType => _discountedItemType;
        public float PriceMultiplier => _priceMultiplier;
    }
}
