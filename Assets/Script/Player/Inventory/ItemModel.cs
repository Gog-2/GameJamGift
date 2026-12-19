using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Script.Player.Inventory
{
    [Serializable]
    [JsonObject(MemberSerialization.OptIn)]
    public class ItemModel
    {
        [JsonProperty("itemId")]
        public string ItemId { get; private set; }

        [JsonProperty("itemName")]
        public string ItemName { get; private set; }

        [JsonProperty("itemType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TypeItem ItemType { get; private set; }

        [JsonProperty("amount")]
        public int Amount { get; private set; }

        [JsonConstructor]
        public ItemModel(string itemId, string itemName, TypeItem itemType, int amount)
        {
            ItemId = itemId;
            ItemName = itemName;
            ItemType = itemType;
            Amount = amount;
        }

        internal void IncreaseAmount(int delta)
        {
            checked
            {
                Amount += delta;
            }
        }

        internal void DecreaseAmount(int delta)
        {
            Amount -= delta;
        }

        public ItemModel Clone()
        {
            return new ItemModel(ItemId, ItemName, ItemType, Amount);
        }
    }
}
