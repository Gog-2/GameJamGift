using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Script.GameLoop.Csv;
using Script.Player.Inventory.Configs;
using UnityEditor;
using UnityEngine;

namespace Script.GameLoop.Tests
{
    public sealed class CsvAndContentValidationTests
    {
        private const string DialoguesRoot = "Assets/Data/Dialogues";
        private const string ItemCatalogPath = "Assets/Data/Inventory/ItemCatalog.asset";
        private const string EndMarker = "Конец";

        [Test]
        public void CsvReader_HandlesBomQuotesCommasEscapesAndEmptyLines()
        {
            const string csv = "\uFEFFGift,Reaction,Liked,Points\r\n" +
                               "\r\n" +
                               "Book,\"Тени, \"\"Альбиона\"\" 2!\",TRUE,10\r\n" +
                               "ChocalateStrawberry,\"Сладкое? Это что, откуп?\",FALSE,-3\n";

            List<string[]> rows = CsvReader.Parse(csv);

            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(new[] { "Gift", "Reaction", "Liked", "Points" }, rows[0]);
            Assert.AreEqual(new[] { "Book", "Тени, \"Альбиона\" 2!", "TRUE", "10" }, rows[1]);
            Assert.AreEqual(new[] { "ChocalateStrawberry", "Сладкое? Это что, откуп?", "FALSE", "-3" }, rows[2]);
        }

        [Test]
        public void GiftCsvFiles_HaveValidRowsAndPoints()
        {
            string[] giftCsvFiles = Directory.GetFiles(DialoguesRoot, "*_gift.csv", SearchOption.AllDirectories);
            Assert.IsNotEmpty(giftCsvFiles, $"No *_gift.csv files found under {DialoguesRoot}");

            for (int f = 0; f < giftCsvFiles.Length; f++)
            {
                string path = giftCsvFiles[f].Replace('\\', '/');
                TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                Assert.IsNotNull(asset, $"Failed to load TextAsset at {path}");

                List<string[]> rows = CsvReader.Parse(asset.text);
                Assert.GreaterOrEqual(rows.Count, 2, $"{path} must contain header and at least one gift row");

                for (int i = 1; i < rows.Count; i++)
                {
                    string[] row = rows[i];
                    Assert.GreaterOrEqual(row.Length, 4, $"{path} row {i + 1} has fewer than 4 columns");
                    Assert.IsNotEmpty(row[0].Trim(), $"{path} row {i + 1} has empty Gift id");
                    Assert.IsNotEmpty(row[1].Trim(), $"{path} row {i + 1} has empty Reaction");
                    Assert.IsTrue(bool.TryParse(row[2].Trim(), out _), $"{path} row {i + 1} invalid Liked '{row[2]}'");
                    Assert.IsTrue(int.TryParse(row[3].Trim(), out _), $"{path} row {i + 1} invalid Points '{row[3]}'");
                }
            }
        }

        [Test]
        public void GiftCsvKeys_ExistInItemCatalog_OnceBuilderPopulatesCatalog()
        {
            ItemCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogSO>(ItemCatalogPath);
            Assert.IsNotNull(catalog, $"Missing ItemCatalog at {ItemCatalogPath}");

            var catalogIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ItemConfigSO item in catalog.Items)
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.ItemId))
                {
                    catalogIds.Add(item.ItemId.Trim());
                }
            }

            if (catalogIds.Count <= 1 && catalogIds.Contains("1"))
            {
                Assert.Ignore("Run 'GameJamGift/Build Full Game Scene & SO Assets' first to replace placeholder Item1 in ItemCatalog.asset.");
            }

            string[] giftCsvFiles = Directory.GetFiles(DialoguesRoot, "*_gift.csv", SearchOption.AllDirectories);
            for (int f = 0; f < giftCsvFiles.Length; f++)
            {
                string path = giftCsvFiles[f].Replace('\\', '/');
                TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                List<string[]> rows = CsvReader.Parse(asset.text);

                for (int i = 1; i < rows.Count; i++)
                {
                    string giftId = rows[i][0].Trim();
                    Assert.IsTrue(
                        catalogIds.Contains(giftId),
                        $"{path} row {i + 1}: Gift '{giftId}' is missing from {ItemCatalogPath}");
                }
            }
        }

        [Test]
        public void DialogueCsvFiles_HaveResolvableTransitionsAndReachEnd()
        {
            string[] allCsvFiles = Directory.GetFiles(DialoguesRoot, "*.csv", SearchOption.AllDirectories);
            int checkedDialogues = 0;

            for (int f = 0; f < allCsvFiles.Length; f++)
            {
                string path = allCsvFiles[f].Replace('\\', '/');
                if (path.EndsWith("_gift.csv", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                checkedDialogues++;
                TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                Assert.IsNotNull(asset, $"Failed to load TextAsset at {path}");

                List<string[]> rows = CsvReader.Parse(asset.text);
                Assert.GreaterOrEqual(rows.Count, 2, $"{path} must contain header and dialogue rows");

                var nodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var choicePrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool hasEnd = false;

                for (int i = 1; i < rows.Count; i++)
                {
                    string[] row = rows[i];
                    Assert.GreaterOrEqual(row.Length, 5, $"{path} row {i + 1} has fewer than 5 columns");

                    string id = row[0].Trim();
                    Assert.IsNotEmpty(id, $"{path} row {i + 1} has empty node id");
                    nodeIds.Add(id);

                    string character = row[1].Trim();
                    int dotIndex = id.IndexOf('.');
                    if (string.IsNullOrEmpty(character) && dotIndex > 0)
                    {
                        choicePrefixes.Add(id.Substring(0, dotIndex + 1));
                    }

                    string costRaw = row[3].Trim();
                    if (!string.IsNullOrEmpty(costRaw))
                    {
                        Assert.IsTrue(int.TryParse(costRaw, out _), $"{path} row {i + 1} invalid Choice cost '{costRaw}'");
                    }
                }

                for (int i = 1; i < rows.Count; i++)
                {
                    string nextLine = rows[i][4].Trim();
                    if (string.Equals(nextLine, EndMarker, StringComparison.OrdinalIgnoreCase))
                    {
                        hasEnd = true;
                        continue;
                    }

                    bool targetExists = nodeIds.Contains(nextLine) ||
                                        choicePrefixes.Contains(nextLine.Contains('.')
                                            ? nextLine.Substring(0, nextLine.IndexOf('.') + 1)
                                            : nextLine + ".");

                    Assert.IsTrue(targetExists, $"{path} row {i + 1}: Next Line '{nextLine}' does not match any node or choice group");
                }

                Assert.IsTrue(hasEnd, $"{path} must contain at least one transition to '{EndMarker}'");
            }

            Assert.Greater(checkedDialogues, 0, $"No dialogue CSV files found under {DialoguesRoot}");
        }
    }
}
