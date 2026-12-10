using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>One lift pass type (lift-pass-pricing spec): a stable id, a display name and its length in days.</summary>
    public readonly struct PassType
    {
        public PassType(string id, string name, int days, int defaultPriceTaler)
        {
            Id = id;
            Name = name;
            Days = days;
            DefaultPriceTaler = defaultPriceTaler;
        }

        /// <summary>Never changes between versions; saves key prices by it.</summary>
        public string Id { get; }

        public string Name { get; }

        public int Days { get; }

        public int DefaultPriceTaler { get; }
    }

    /// <summary>
    /// The prices of the four lift passes the resort sells (lift-pass-pricing spec, game-play-economy design §6), in
    /// whole Taler from 0 to 999. Nothing reads them yet except the save; the visitor simulation will sell them.
    /// </summary>
    public sealed class PassPrices
    {
        public const string OneDayId = "pass-1d";
        public const string ThreeDayId = "pass-3d";
        public const string FiveDayId = "pass-5d";
        public const string SevenDayId = "pass-7d";
        public static int MinPrice => BalanceCatalogue.Shipped.PlayerPrices.LiftPassMin;
        public static int MaxPrice => BalanceCatalogue.Shipped.PlayerPrices.LiftPassMax;

        private static IReadOnlyList<PassType> _types;

        /// <summary>The four pass types in panel order, with their default prices from the balance file.</summary>
        public static IReadOnlyList<PassType> Types => _types ??= new[]
        {
            new PassType(OneDayId, "1 day", 1, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(OneDayId)),
            new PassType(ThreeDayId, "3 days", 3, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(ThreeDayId)),
            new PassType(FiveDayId, "5 days", 5, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(FiveDayId)),
            new PassType(SevenDayId, "7 days", 7, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(SevenDayId)),
        };

        private readonly int[] _prices = new int[4];

        public PassPrices() => ResetToDefaults();

        /// <summary>Raised after a price changed, with the pass id.</summary>
        public event Action<string> Changed;

        /// <summary>The price of pass <paramref name="id"/>.</summary>
        public int Get(string id) => _prices[IndexOf(id)];

        /// <summary>Sets a price, clamped to 0–999; returns the price set.</summary>
        public int Set(string id, int priceTaler)
        {
            var i = IndexOf(id);
            var clamped = Clamp(priceTaler);
            if (_prices[i] != clamped)
            {
                _prices[i] = clamped;
                Changed?.Invoke(id);
            }

            return clamped;
        }

        public void ResetToDefaults()
        {
            for (var i = 0; i < Types.Count; i++)
            {
                _prices[i] = Types[i].DefaultPriceTaler;
            }
        }

        /// <summary>A copy of the prices keyed by pass id (for saving).</summary>
        public Dictionary<string, int> ToDictionary()
        {
            var all = new Dictionary<string, int>(Types.Count);
            for (var i = 0; i < Types.Count; i++)
            {
                all[Types[i].Id] = _prices[i];
            }

            return all;
        }

        /// <summary>Restores saved prices; unknown ids are ignored and missing ones get their default.</summary>
        public void Restore(IReadOnlyDictionary<string, int> prices)
        {
            ResetToDefaults();
            if (prices == null)
            {
                return;
            }

            for (var i = 0; i < Types.Count; i++)
            {
                if (prices.TryGetValue(Types[i].Id, out var price))
                {
                    _prices[i] = Clamp(price);
                }
            }
        }

        public static int Clamp(int priceTaler) => Math.Min(MaxPrice, Math.Max(MinPrice, priceTaler));

        public static bool IsKnown(string id) => Find(id) >= 0;

        /// <summary>The whole-Taler price per day, rounded half up (Tl 190 for 5 days is Tl 38 / day).</summary>
        public static int PerDay(int priceTaler, int days) =>
            days <= 0 ? priceTaler : (int)Math.Floor(priceTaler / (double)days + 0.5);

        private static int Find(string id)
        {
            for (var i = 0; i < Types.Count; i++)
            {
                if (Types[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int IndexOf(string id)
        {
            var i = Find(id);
            return i >= 0 ? i : throw new KeyNotFoundException($"No lift pass '{id}'.");
        }
    }
}
