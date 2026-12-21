using Script.Player.Inventory;

namespace Script.Presentation.UI
{
    public static class ItemTypeLabels
    {
        public static string GetRussianLabel(TypeItem itemType)
        {
            switch (itemType)
            {
                case TypeItem.Games:
                    return "Игры";
                case TypeItem.Books:
                    return "Книги";
                case TypeItem.Figurine:
                    return "Фигурки";
                case TypeItem.Sweets:
                    return "Сладости";
                case TypeItem.Cosmetics:
                    return "Косметика";
                case TypeItem.Stationery:
                    return "Канцелярия";
                default:
                    return itemType.ToString();
            }
        }
    }
}
