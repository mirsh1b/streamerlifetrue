using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    public enum DeskMatSize { Small = 0, Large = 1 }
    public enum DeliveryKind { None = 0, Microphone = 1, DeskMat = 2, Equipment = 3 }

    public sealed class DeskMatProduct
    {
        internal DeskMatProduct(string id, string name, string style, DeskMatSize size,
            int priceRubles, int widthCm, int depthCm, bool purchasable = true)
        {
            Id = id; Name = name; Style = style; Size = size; PriceRubles = priceRubles;
            WidthCm = widthCm; DepthCm = depthCm; IsPurchasable = purchasable;
        }
        public string Id { get; }
        public string Name { get; }
        public string Style { get; }
        public DeskMatSize Size { get; }
        public int PriceRubles { get; }
        public int WidthCm { get; }
        public int DepthCm { get; }
        public bool IsPurchasable { get; }
    }

    // Fictional retailer catalog, prices anchored to Dec 2026 Russian retail examples.
    // These are visual products, no aim multiplier, real payment or arena-credit conversion.
    public static class DeskMatCatalog
    {
        public const string StarterId = "mat_starter";
        private static readonly DeskMatProduct Starter = new DeskMatProduct(StarterId,
            "Старый коврик", "Исходный", DeskMatSize.Small, 0, 34, 27, false);
        private static readonly DeskMatProduct[] Available =
        {
            new DeskMatProduct("mat_small_ink", "Коврик «Чернила»", "Чернила", DeskMatSize.Small, 399, 34, 27),
            new DeskMatProduct("mat_small_wave", "Коврик «Волна»", "Волна", DeskMatSize.Small, 499, 34, 27),
            new DeskMatProduct("mat_small_grid", "Коврик «Сетка»", "Сетка", DeskMatSize.Small, 599, 34, 27),
            new DeskMatProduct("mat_small_amber", "Коврик «Янтарь»", "Янтарь", DeskMatSize.Small, 699, 34, 27),
            new DeskMatProduct("mat_desk_ink", "Большой коврик «Чернила»", "Чернила", DeskMatSize.Large, 899, 110, 46),
            new DeskMatProduct("mat_desk_wave", "Большой коврик «Волна»", "Волна", DeskMatSize.Large, 1199, 110, 46),
            new DeskMatProduct("mat_desk_grid", "Большой коврик «Сетка»", "Сетка", DeskMatSize.Large, 1399, 110, 46),
            new DeskMatProduct("mat_desk_amber", "Большой коврик «Янтарь»", "Янтарь", DeskMatSize.Large, 1599, 110, 46)
        };

        // Starter is a real pre-owned item, not an item for sale.
        public static IReadOnlyList<DeskMatProduct> Items { get; } = Array.AsReadOnly(Available);
        public static DeskMatProduct Get(string id)
        {
            if (string.Equals(id, StarterId, StringComparison.Ordinal)) return Starter;
            foreach (DeskMatProduct product in Available)
                if (string.Equals(id, product.Id, StringComparison.Ordinal)) return product;
            return null;
        }
    }
}
