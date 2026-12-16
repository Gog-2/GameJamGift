using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Script.Player.Inventory
{
    [Serializable]
    [JsonObject(MemberSerialization.OptIn)]
    public class InventorySaveData
    {
        [JsonProperty("items")]
        public List<ItemModel> Items { get; private set; }

        [JsonConstructor]
        public InventorySaveData(List<ItemModel> items)
        {
            Items = items;
        }
    }
}
