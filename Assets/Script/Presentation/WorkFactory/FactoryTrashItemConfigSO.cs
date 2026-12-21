using UnityEngine;

namespace Script.Presentation.WorkFactory
{
    [CreateAssetMenu(fileName = "FactoryTrashItemConfig", menuName = "GameJamGift/WorkFactory/Trash Item Config")]
    public sealed class FactoryTrashItemConfigSO : ScriptableObject
    {
        [SerializeField] private string _itemId;
        [SerializeField] private string _displayName;
        [SerializeField] private TrashCategory _category;
        [SerializeField] private Sprite _sprite;
        [SerializeField, Min(0)] private int _bonusReward;

        public string ItemId => _itemId;
        public string DisplayName => _displayName;
        public TrashCategory Category => _category;
        public Sprite Sprite => _sprite;
        public int BonusReward => _bonusReward;
    }
}
