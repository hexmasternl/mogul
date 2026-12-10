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

        public PassPrices()
        {
            ResetToDefaults();
            ResetPercents();
        }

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


        // --- price periods (game-play-lift-pass-types-periods design §2) ------------------------------------------

        /// <summary>The limits, step and default of a price period percentage, from the balance file (50–200, 5, 100).</summary>
        public static int PercentMin => BalanceCatalogue.Shipped.PlayerPrices.PricePeriodPercent.MinTaler;

        public static int PercentMax => BalanceCatalogue.Shipped.PlayerPrices.PricePeriodPercent.MaxTaler;

        public static int PercentDefault => BalanceCatalogue.Shipped.PlayerPrices.PricePeriodPercent.DefaultTaler;

        public static int PercentStep => Math.Max(1, BalanceCatalogue.Shipped.PlayerPrices.PricePeriodStep);

        /// <summary>The save keys of the periods' percentages.</summary>
        public static string KeyOf(PricePeriod period) => period switch
        {
            PricePeriod.Low => "low",
            PricePeriod.Standard => "standard",
            _ => "peak",
        };

        private readonly int[] _percents = new int[3];

        /// <summary>Raised after a period percentage changed, with the period.</summary>
        public event Action<PricePeriod> PeriodChanged;

        /// <summary>The percentage of <paramref name="period"/>.</summary>
        public int GetPercent(PricePeriod period) => _percents[(int)period];

        /// <summary>Sets a period percentage, limited to 50–200 and rounded to a multiple of 5; returns the value set.</summary>
        public int SetPercent(PricePeriod period, int percent)
        {
            var clamped = ClampPercent(percent);
            if (_percents[(int)period] != clamped)
            {
                _percents[(int)period] = clamped;
                PeriodChanged?.Invoke(period);
            }

            return clamped;
        }

        /// <summary>Limits a percentage to 50–200 and rounds it to the nearest multiple of 5 (250 → 200, 117 → 115).</summary>
        public static int ClampPercent(int percent)
        {
            var step = PercentStep;
            var limited = Math.Min(PercentMax, Math.Max(PercentMin, percent));
            var rounded = (limited + step / 2) / step * step;
            return Math.Min(PercentMax, Math.Max(PercentMin, rounded));
        }

        public void ResetPercents()
        {
            for (var i = 0; i < _percents.Length; i++)
            {
                _percents[i] = ClampPercent(PercentDefault);
            }
        }

        /// <summary>The period percentages keyed "low", "standard", "peak" (for saving).</summary>
        public Dictionary<string, int> PercentsToDictionary()
        {
            var all = new Dictionary<string, int>(3);
            foreach (var period in PricePeriods.PanelOrder)
            {
                all[KeyOf(period)] = GetPercent(period);
            }

            return all;
        }

        /// <summary>Restores saved percentages; a missing one (a save from before price periods) gets the default 100 %.</summary>
        public void RestorePercents(IReadOnlyDictionary<string, int> percents)
        {
            ResetPercents();
            if (percents == null)
            {
                return;
            }

            foreach (var period in PricePeriods.PanelOrder)
            {
                if (percents.TryGetValue(KeyOf(period), out var p))
                {
                    _percents[(int)period] = ClampPercent(p);
                }
            }
        }

        /// <summary>
        /// The effective price of pass <paramref name="id"/> on <paramref name="date"/>: the base price × the date's period
        /// percentage / 100, rounded half up and limited to 0–999; the season pass ignores periods.
        /// </summary>
        public int EffectivePrice(string id, DateTime date) => EffectivePrice(id, PricePeriods.Of(date));

        /// <summary>The effective price of pass <paramref name="id"/> in <paramref name="period"/>.</summary>
        public int EffectivePrice(string id, PricePeriod period)
        {
            var type = TypeOf(id);
            var price = Get(id);
            return type.Kind == PassKind.Season ? price : Apply(price, GetPercent(period));
        }

        /// <summary>base × percent / 100, rounded half up and limited to 0–999 (Tl 45 at 120 % is Tl 54).</summary>
        public static int Apply(int baseTaler, int percent) => Clamp((int)(((long)baseTaler * percent + 50) / 100));

        /// <summary>The effective day-pass prices on <paramref name="date"/>, in 1/3/5/7-day order (what visitors pay that day).</summary>
        public int[] DayPassPricesOn(DateTime date)
        {
            var period = PricePeriods.Of(date);
            var days = DayPassTypes;
            var prices = new int[days.Count];
            for (var i = 0; i < days.Count; i++)
            {
                prices[i] = EffectivePrice(days[i].Id, period);
            }

            return prices;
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
