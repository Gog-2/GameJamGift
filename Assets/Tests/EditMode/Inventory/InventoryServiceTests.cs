using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using UnityEngine;

namespace Script.Player.Inventory.Tests
{
    public sealed class InventoryServiceTests
    {
        private static readonly FieldInfo ItemIdField = typeof(ItemConfigSO).GetField("_itemId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemNameField = typeof(ItemConfigSO).GetField("_itemName", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemTypeField = typeof(ItemConfigSO).GetField("_itemType", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo PriceField = typeof(ItemConfigSO).GetField("_price", BindingFlags.NonPublic | BindingFlags.Instance);

        private readonly List<ItemConfigSO> _createdConfigs = new();
        private ItemConfigSO _gameConfig;
        private ItemConfigSO _bookConfig;
        private IItemCatalogService _catalogService;
        private InventoryService _inventoryService;

        [SetUp]
        public void SetUp()
        {
            _gameConfig = CreateConfig("game_retro", "Retro Console", TypeItem.Games, 150);
            _bookConfig = CreateConfig("book_scifi", "Sci-Fi Novel", TypeItem.Books, 45);
            _catalogService = new ItemCatalogService(new[] { _gameConfig, _bookConfig });
            _inventoryService = new InventoryService(_catalogService);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdConfigs.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(_createdConfigs[i]);
            }

            _createdConfigs.Clear();
        }

        [Test]
        public void AddItem_StacksExistingItem_AndFiresEvents()
        {
            int addedCalls = 0;
            int changedCalls = 0;
            int lastDelta = 0;
            ItemModel lastAddedModel = null;

            _inventoryService.ItemAdded += (model, delta) =>
            {
                addedCalls++;
                lastAddedModel = model;
                lastDelta = delta;
            };
            _inventoryService.InventoryChanged += () => changedCalls++;

            _inventoryService.AddItem("game_retro", 2);
            _inventoryService.AddItem(_gameConfig, 3);

            Assert.AreEqual(1, _inventoryService.UniqueItemCount);
            Assert.AreEqual(5, _inventoryService.GetAmount("game_retro"));
            Assert.IsTrue(_inventoryService.HasItem("game_retro", 5));
            Assert.AreEqual(2, addedCalls);
            Assert.AreEqual(2, changedCalls);
            Assert.AreEqual(3, lastDelta);
            Assert.AreSame(_inventoryService.GetItem("game_retro"), lastAddedModel);
        }

        [Test]
        public void RemoveItem_DecreasesAndRemovesAtZero()
        {
            _inventoryService.AddItem("book_scifi", 4);

            _inventoryService.RemoveItem("book_scifi", 1);
            Assert.AreEqual(3, _inventoryService.GetAmount("book_scifi"));
            Assert.AreEqual(1, _inventoryService.UniqueItemCount);

            _inventoryService.RemoveItem("book_scifi", 3);
            Assert.AreEqual(0, _inventoryService.GetAmount("book_scifi"));
            Assert.AreEqual(0, _inventoryService.UniqueItemCount);
            Assert.IsFalse(_inventoryService.TryGetItem("book_scifi", out _));
        }

        [Test]
        public void RemoveItem_ThrowsWhenInsufficientAmount()
        {
            _inventoryService.AddItem("game_retro", 2);

            Assert.Throws<InvalidOperationException>(() => _inventoryService.RemoveItem("game_retro", 3));
            Assert.AreEqual(2, _inventoryService.GetAmount("game_retro"));
        }

        [Test]
        public void TryRemoveItem_ReturnsFalseWithoutMutationWhenInsufficient()
        {
            _inventoryService.AddItem("game_retro", 2);
            int removedCalls = 0;
            _inventoryService.ItemRemoved += (_, _) => removedCalls++;

            bool missingResult = _inventoryService.TryRemoveItem("book_scifi", 1);
            bool insufficientResult = _inventoryService.TryRemoveItem("game_retro", 5);

            Assert.IsFalse(missingResult);
            Assert.IsFalse(insufficientResult);
            Assert.AreEqual(2, _inventoryService.GetAmount("game_retro"));
            Assert.AreEqual(0, removedCalls);
        }

        [Test]
        public void AddItem_ThrowsKeyNotFoundForUnknownId()
        {
            Assert.Throws<KeyNotFoundException>(() => _inventoryService.AddItem("unknown_gift", 1));
            Assert.AreEqual(0, _inventoryService.UniqueItemCount);
        }

        [Test]
        public void CatalogService_ThrowsOnDuplicateItemId()
        {
            var duplicate = CreateConfig("game_retro", "Duplicate Game", TypeItem.Games, 99);

            Assert.Throws<ArgumentException>(() => new ItemCatalogService(new[] { _gameConfig, duplicate }));
        }

        [Test]
        public void SaveLoad_NewtonsoftJsonRoundTrip_PreservesItemsAndSerializesEnumAsString()
        {
            _inventoryService.AddItem("game_retro", 2);
            _inventoryService.AddItem("book_scifi", 5);

            InventorySaveData exported = _inventoryService.ExportSaveData();
            string json = JsonConvert.SerializeObject(exported);

            StringAssert.Contains("\"Games\"", json);
            StringAssert.Contains("\"Books\"", json);

            InventorySaveData deserialized = JsonConvert.DeserializeObject<InventorySaveData>(json);
            var restoredInventory = new InventoryService(_catalogService);
            restoredInventory.ImportSaveData(deserialized);

            Assert.AreEqual(2, restoredInventory.UniqueItemCount);
            ItemModel restoredGame = restoredInventory.GetItem("game_retro");
            Assert.AreEqual("Retro Console", restoredGame.ItemName);
            Assert.AreEqual(TypeItem.Games, restoredGame.ItemType);
            Assert.AreEqual(2, restoredGame.Amount);

            ItemModel restoredBook = restoredInventory.GetItem("book_scifi");
            Assert.AreEqual("Sci-Fi Novel", restoredBook.ItemName);
            Assert.AreEqual(TypeItem.Books, restoredBook.ItemType);
            Assert.AreEqual(5, restoredBook.Amount);
        }

        [Test]
        public void ImportSaveData_ThrowsOnUnknownItemId()
        {
            var brokenSave = new InventorySaveData(new List<ItemModel>
            {
                new("non_existent", "Ghost", TypeItem.Figurine, 1)
            });

            Assert.Throws<KeyNotFoundException>(() => _inventoryService.ImportSaveData(brokenSave));
        }

        private ItemConfigSO CreateConfig(string id, string itemName, TypeItem itemType, int price)
        {
            var config = ScriptableObject.CreateInstance<ItemConfigSO>();
            ItemIdField.SetValue(config, id);
            ItemNameField.SetValue(config, itemName);
            ItemTypeField.SetValue(config, itemType);
            PriceField.SetValue(config, price);
            _createdConfigs.Add(config);
            return config;
        }
    }
}
