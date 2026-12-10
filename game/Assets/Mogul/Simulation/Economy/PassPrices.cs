using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>What a pass covers (game-play-lift-pass-types-periods design §1): a number of days, or the whole season.</summary>
    public enum PassKind
    {
        Days = 0,
        Season = 1,
    }

    /// <summary>One lift pass type (lift-pass-pricing spec): a stable id, a display name, its kind and its length in days.</summary>
    public readonly struct PassType
    {
        public PassType(string id, string name, int days, int defaultPriceTaler, PassKind kind = PassKind.Days)
        {
            Id = id;
            Name = name;
            Days = days;
            DefaultPriceTaler = defaultPriceTaler;
            Kind = kind;
        }

        /// <summary>Never changes between versions; saves key prices by it.</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>The days the pass covers; 0 for the season pass.</summary>
        public int Days { get; }

        public int DefaultPriceTaler { get; }

        /// <summary>Days for the 1/3/5/7-day passes, Season for the season pass.</summary>
        public PassKind Kind { get; }
    }

    /// <summary>
    /// The prices of the five lift passes the resort sells (lift-pass-pricing spec, game-play-economy design §6,
    /// game-play-lift-pass-types-periods design §1), in whole Taler from 0 to 999: the 1/3/5/7-day passes and the season
    /// pass. Prices are kept in an array sized from <see cref="Types"/>, so a later pass type only adds an entry.
    /// </summary>
    public sealed class PassPrices
    {
        public const string OneDayId = "pass-1d";
        public const string ThreeDayId = "pass-3d";
        public const string FiveDayId = "pass-5d";
        public const string SevenDayId = "pass-7d";
        public const string SeasonId = "pass-season";
        public static int MinPrice => BalanceCatalogue.Shipped.PlayerPrices.LiftPassMin;
        public static int MaxPrice => BalanceCatalogue.Shipped.PlayerPrices.LiftPassMax;

        private static IReadOnlyList<PassType> _types;
        private static IReadOnlyList<PassType> _dayTypes;

        /// <summary>The five pass types in panel order, with their default prices from the balance file.</summary>
        public static IReadOnlyList<PassType> Types => _types ??= new[]
        {
            new PassType(OneDayId, "1 day", 1, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(OneDayId)),
            new PassType(ThreeDayId, "3 days", 3, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(ThreeDayId)),
            new PassType(FiveDayId, "5 days", 5, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(FiveDayId)),
            new PassType(SevenDayId, "7 days", 7, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(SevenDayId)),
            new PassType(SeasonId, "Season", 0, BalanceCatalogue.Shipped.PlayerPrices.LiftPassDefault(SeasonId), PassKind.Season),
        };

        /// <summary>The 1/3/5/7-day passes in that order (what <c>PassPlanner</c> combines); never the season pass.</summary>
        public static IReadOnlyList<PassType> DayPassTypes
        {
            get
            {
                if (_dayTypes == null)
                {
                    var days = new List<PassType>();
                    foreach (var t in Types)
                    {
                        if (t.Kind == PassKind.Days)
                        {
                            days.Add(t);
                        }
                    }

                    _dayTypes = days;
                }

                return _dayTypes;
            }
        }

        private readonly int[] _prices = new int[Types.Count];

        public PassPrices() => ResetToDefaults();

        /// <summary>Raised after a price changed, with the pass id.</summary>
        public event Action<string> Changed;

        /// <summary>The base price of pass <paramref name="id"/>.</summary>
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

        /// <summary>The base prices of the day passes in <see cref="DayPassTypes"/> order (1, 3, 5, 7 days).</summary>
        public int[] DayPassPrices()
        {
            var days = DayPassTypes;
            var prices = new int[days.Count];
            for (var i = 0; i < days.Count; i++)
            {
                prices[i] = Get(days[i].Id);
            }

            return prices;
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

        /// <summary>
        /// Restores saved prices; unknown ids are ignored and missing ones get their default (a save from before the
        /// season pass gets the default season price).
        /// </summary>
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

        /// <summary>The pass type with id <paramref name="id"/>.</summary>
        public static PassType TypeOf(string id) => Types[IndexOf(id)];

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
