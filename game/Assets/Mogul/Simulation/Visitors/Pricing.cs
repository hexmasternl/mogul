using System;
using System.Collections.Generic;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The nightly price per guest of every apartment and hotel (accommodation-pricing spec, design §5): whole Taler
    /// from 0 to 9,999, set by the player; an accommodation the player never priced costs its nightly value rounded.
    /// </summary>
    public sealed class PriceBook
    {
        public static int MinPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.NightlyMin;
        public static int MaxPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.NightlyMax;

        private readonly SortedDictionary<StructureRef, int> _prices = new SortedDictionary<StructureRef, int>();

        public event Action<StructureRef> Changed;

        /// <summary>The prices the player set, by accommodation (for saving).</summary>
        public IReadOnlyDictionary<StructureRef, int> Set => _prices;

        public static int Clamp(int price) => Math.Min(MaxPrice, Math.Max(MinPrice, price));

        /// <summary>The default price: the nightly value rounded to whole Taler.</summary>
        public static int DefaultFor(double nightlyValue) => Clamp((int)Math.Round(nightlyValue, MidpointRounding.AwayFromZero));

        /// <summary>The nightly price of <paramref name="structure"/> whose nightly value is <paramref name="nightlyValue"/>.</summary>
        public int PriceOf(StructureRef structure, double nightlyValue) =>
            _prices.TryGetValue(structure, out var price) ? price : DefaultFor(nightlyValue);

        public bool IsSet(StructureRef structure) => _prices.ContainsKey(structure);

        /// <summary>Sets the price (clamped); returns what was stored.</summary>
        public int SetPrice(StructureRef structure, int price)
        {
            var clamped = Clamp(price);
            if (!_prices.TryGetValue(structure, out var old) || old != clamped)
            {
                _prices[structure] = clamped;
                Changed?.Invoke(structure);
            }

            return clamped;
        }

        internal void Clear() => _prices.Clear();
    }

    /// <summary>The accept rule (design §5; game-economy-accommodation-income design D2).</summary>
    public static class PriceRules
    {
        /// <summary>The reputation every price is compared at: an average resort.</summary>
        public const float AverageReputation = 50f;

        /// <summary>
        /// The price reputation multiplier: 1 + <paramref name="weight"/> × (reputation factor ÷ average factor − 1). At
        /// weight 1 this is the full factor ratio (the old rule); at 0 reputation does not move what a guest will pay.
        /// Reputation keeps its full effect on how many candidates come; this only softens the price check.
        /// </summary>
        public static double ReputationMultiplier(float reputationFactor, float averageFactor, float weight)
        {
            var ratio = averageFactor > 0f ? reputationFactor / (double)averageFactor : reputationFactor;
            return 1.0 + weight * (ratio - 1.0);
        }

        /// <summary>
        /// What a group will pay per guest per night: the nightly value × the price reputation multiplier × its
        /// tolerance. The factor is taken relative to an average resort (reputation 50), so that at average reputation
        /// most groups accept a price equal to the nightly value; a famous resort can ask a little more, an unknown one
        /// a little less.
        /// </summary>
        public static double WillingToPay(double nightlyValue, float reputationFactor, float averageFactor, float tolerance, float weight) =>
            nightlyValue * ReputationMultiplier(reputationFactor, averageFactor, weight) * tolerance;

        /// <summary><see cref="WillingToPay(double,float,float,float,float)"/> with the shipped price reputation weight.</summary>
        public static double WillingToPay(double nightlyValue, float reputationFactor, float averageFactor, float tolerance) =>
            WillingToPay(nightlyValue, reputationFactor, averageFactor, tolerance, ShippedWeight);

        public static bool Accepts(int price, double nightlyValue, float reputationFactor, float averageFactor, float tolerance, float weight) =>
            price <= WillingToPay(nightlyValue, reputationFactor, averageFactor, tolerance, weight) + 1e-9;

        /// <summary><see cref="Accepts(int,double,float,float,float,float)"/> with the shipped price reputation weight.</summary>
        public static bool Accepts(int price, double nightlyValue, float reputationFactor, float averageFactor, float tolerance) =>
            Accepts(price, nightlyValue, reputationFactor, averageFactor, tolerance, ShippedWeight);

        private static float ShippedWeight => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.PriceReputationWeight;
    }

    /// <summary>
    /// Counts refusals per accommodation (design §5) and raises one Warning with Show me at 3 refusals within 7 days.
    /// It warns again only after the price changed or 7 more days passed.
    /// </summary>
    public sealed class RefusalMonitor
    {
        private readonly SortedDictionary<StructureRef, Ring> _rings = new SortedDictionary<StructureRef, Ring>();

        public sealed class Ring
        {
            public List<long> Days = new List<long>();
            public long WarnedDay = long.MinValue;
            public int WarnedPrice = -1;
        }

        public IReadOnlyDictionary<StructureRef, Ring> Rings => _rings;

        public static string Title(string name) => "Guests find the " + name + " too expensive";

        public static string Message(string name) =>
            $"Arriving guests turned down the {name}'s nightly price. Lower the price in its details panel to fill its beds.";

        /// <summary>Refusals counted at <paramref name="structure"/> within the window ending on <paramref name="day"/>.</summary>
        public int CountOn(StructureRef structure, long day, int windowDays) =>
            _rings.TryGetValue(structure, out var ring) ? ring.Days.FindAll(d => d > day - windowDays).Count : 0;

        /// <summary>
        /// Records a refusal on <paramref name="day"/> at <paramref name="price"/>; returns the Warning to raise, or null.
        /// </summary>
        public Notification Refused(StructureRef structure, long day, int price, string name, float2 location, double gameTime, long notificationId,
            VisitorTuning tuning)
        {
            if (!_rings.TryGetValue(structure, out var ring))
            {
                _rings[structure] = ring = new Ring();
            }

            ring.Days.Add(day);
            ring.Days.RemoveAll(d => d <= day - tuning.RefusalWindowDays);
            if (ring.Days.Count < tuning.RefusalsToWarn)
            {
                return null;
            }

            var rearmed = ring.WarnedDay == long.MinValue || ring.WarnedPrice != price || day >= ring.WarnedDay + tuning.RefusalWindowDays;
            if (!rearmed)
            {
                return null;
            }

            ring.WarnedDay = day;
            ring.WarnedPrice = price;
            return new Notification(notificationId, NotificationSeverity.Warning, Title(name), Message(name), gameTime, location);
        }

        internal void Restore(StructureRef structure, Ring ring) => _rings[structure] = ring;

        internal void Clear() => _rings.Clear();
    }

    /// <summary>
    /// Picks lift passes (design §6): the cheapest set of 1-, 3-, 5- and 7-day passes whose days add up to exactly the
    /// stay; ties go to the fewest passes, then to the longest passes first.
    /// </summary>
    public static class PassPlanner
    {
        public static readonly int[] PassDays = { 1, 3, 5, 7 };

        /// <summary>The passes (days of each, longest first) and their total price for a stay of <paramref name="days"/>.</summary>
        public static (int[] Passes, long Total) Cheapest(int days, IReadOnlyList<int> prices)
        {
            if (days <= 0)
            {
                return (Array.Empty<int>(), 0);
            }

            var cost = new long[days + 1];
            var count = new int[days + 1];
            var pick = new int[days + 1];
            for (var n = 1; n <= days; n++)
            {
                cost[n] = long.MaxValue;
                // Longest passes are tried first so they win exact ties.
                for (var k = PassDays.Length - 1; k >= 0; k--)
                {
                    var d = PassDays[k];
                    if (d > n || cost[n - d] == long.MaxValue)
                    {
                        continue;
                    }

                    var c = cost[n - d] + prices[k];
                    var m = count[n - d] + 1;
                    if (c < cost[n] || (c == cost[n] && m < count[n]))
                    {
                        cost[n] = c;
                        count[n] = m;
                        pick[n] = d;
                    }
                }
            }

            var passes = new List<int>();
            for (var n = days; n > 0; n -= pick[n])
            {
                passes.Add(pick[n]);
            }

            passes.Sort((a, b) => b.CompareTo(a));
            return (passes.ToArray(), cost[days]);
        }

        /// <summary>The current base prices of the day passes in pass order (1, 3, 5, 7 days); never the season pass.</summary>
        public static int[] PricesOf(Economy.PassPrices prices) => prices.DayPassPrices();
    }

    /// <summary>What visitors paid (design §6): accommodation and lift-pass income, today, this season and per accommodation.</summary>
    public sealed class VisitorIncome
    {
        private readonly SortedDictionary<StructureRef, long> _byAccommodationToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _byAccommodationSeason = new SortedDictionary<StructureRef, long>();

        private readonly SortedDictionary<StructureRef, long> _byRetailToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _byRetailSeason = new SortedDictionary<StructureRef, long>();

        /// <summary>Rental fees (game-play-ski-rental-and-shop design §5).</summary>
        public long RentalToday;
        public long RentalSeason;

        /// <summary>The margin booked on shop sales (game-play-ski-rental-and-shop design §5).</summary>
        public long ShopToday;
        public long ShopSeason;

        /// <summary>Rental and shop income per retail building today.</summary>
        public IReadOnlyDictionary<StructureRef, long> ByRetailToday => _byRetailToday;

        /// <summary>Rental and shop income per retail building this season.</summary>
        public IReadOnlyDictionary<StructureRef, long> ByRetailSeason => _byRetailSeason;

        /// <summary>Books a rental fee for <paramref name="rental"/>.</summary>
        public void Rental(StructureRef rental, long taler)
        {
            RentalToday += taler;
            RentalSeason += taler;
            AddRetail(rental, taler);
        }

        /// <summary>Books a shop sale's margin for <paramref name="shop"/>.</summary>
        public void Shop(StructureRef shop, long taler)
        {
            ShopToday += taler;
            ShopSeason += taler;
            AddRetail(shop, taler);
        }

        private void AddRetail(StructureRef structure, long taler)
        {
            _byRetailToday.TryGetValue(structure, out var t);
            _byRetailToday[structure] = t + taler;
            _byRetailSeason.TryGetValue(structure, out var s);
            _byRetailSeason[structure] = s + taler;
        }

        // --- ski school (game-play-ski-school-lessons design §7) --------------------------------------------------

        private readonly SortedDictionary<StructureRef, long> _bySchoolToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _bySchoolSeason = new SortedDictionary<StructureRef, long>();

        /// <summary>Lesson payments today and this season.</summary>
        public long SkiSchoolToday;
        public long SkiSchoolSeason;

        /// <summary>Lesson income per ski school today and this season.</summary>
        public IReadOnlyDictionary<StructureRef, long> BySchoolToday => _bySchoolToday;

        public IReadOnlyDictionary<StructureRef, long> BySchoolSeason => _bySchoolSeason;

        /// <summary>Books a lesson payment for <paramref name="school"/>.</summary>
        public void SkiSchool(StructureRef school, long taler)
        {
            SkiSchoolToday += taler;
            SkiSchoolSeason += taler;
            _bySchoolToday.TryGetValue(school, out var t);
            _bySchoolToday[school] = t + taler;
            _bySchoolSeason.TryGetValue(school, out var s);
            _bySchoolSeason[school] = s + taler;
        }

        internal void RestoreSchool(StructureRef school, long today, long season)
        {
            if (today != 0)
            {
                _bySchoolToday[school] = today;
            }

            if (season != 0)
            {
                _bySchoolSeason[school] = season;
            }
        }

        internal void RestoreRetail(StructureRef structure, long today, long season)
        {
            if (today != 0)
            {
                _byRetailToday[structure] = today;
            }

            if (season != 0)
            {
                _byRetailSeason[structure] = season;
            }
        }

        // --- food and drink (game-play-food-drink-catalogue-expansion design §4) ---------------------------------------

        private readonly SortedDictionary<StructureRef, long> _byVenueToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _byVenueSeason = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, int> _guestsByVenueToday = new SortedDictionary<StructureRef, int>();

        /// <summary>Paid visits per venue today (the details panel's "Guests today").</summary>
        public IReadOnlyDictionary<StructureRef, int> GuestsByVenueToday => _guestsByVenueToday;

        /// <summary>Venue spend today and this season.</summary>
        public long FoodAndDrinkToday;
        public long FoodAndDrinkSeason;

        /// <summary>Venue income per venue today and this season.</summary>
        public IReadOnlyDictionary<StructureRef, long> ByVenueToday => _byVenueToday;

        public IReadOnlyDictionary<StructureRef, long> ByVenueSeason => _byVenueSeason;

        /// <summary>Books a paid visit at <paramref name="venue"/>.</summary>
        public void Venue(StructureRef venue, long taler)
        {
            FoodAndDrinkToday += taler;
            FoodAndDrinkSeason += taler;
            _byVenueToday.TryGetValue(venue, out var t);
            _byVenueToday[venue] = t + taler;
            _byVenueSeason.TryGetValue(venue, out var s);
            _byVenueSeason[venue] = s + taler;
            _guestsByVenueToday.TryGetValue(venue, out var g);
            _guestsByVenueToday[venue] = g + 1;
        }

        internal void RestoreVenue(StructureRef venue, long today, long season, int guestsToday = 0)
        {
            if (guestsToday != 0)
            {
                _guestsByVenueToday[venue] = guestsToday;
            }

            if (today != 0)
            {
                _byVenueToday[venue] = today;
            }

            if (season != 0)
            {
                _byVenueSeason[venue] = season;
            }
        }

        public long AccommodationToday;
        public long AccommodationSeason;
        public long LiftPassToday;
        public long LiftPassSeason;

        /// <summary>The day index the "today" figures belong to.</summary>
        public long Day = -1;

        public IReadOnlyDictionary<StructureRef, long> ByAccommodationToday => _byAccommodationToday;

        public IReadOnlyDictionary<StructureRef, long> ByAccommodationSeason => _byAccommodationSeason;

        public void StartDay(long day)
        {
            if (day == Day)
            {
                return;
            }

            Day = day;
            AccommodationToday = 0;
            LiftPassToday = 0;
            RentalToday = 0;
            ShopToday = 0;
            SkiSchoolToday = 0;
            LockersToday = 0;
            FoodAndDrinkToday = 0;
            _byVenueToday.Clear();
            _guestsByVenueToday.Clear();
            _bySalesPointToday.Clear();
            _byLockerRoomToday.Clear();
            _bySchoolToday.Clear();
            _byRetailToday.Clear();
            _byAccommodationToday.Clear();
        }

        public void Accommodation(StructureRef structure, long taler)
        {
            AccommodationToday += taler;
            AccommodationSeason += taler;
            _byAccommodationToday.TryGetValue(structure, out var t);
            _byAccommodationToday[structure] = t + taler;
            _byAccommodationSeason.TryGetValue(structure, out var s);
            _byAccommodationSeason[structure] = s + taler;
        }

        public void LiftPass(long taler)
        {
            LiftPassToday += taler;
            LiftPassSeason += taler;
        }

        private readonly SortedDictionary<StructureRef, long> _bySalesPointToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _bySalesPointSeason = new SortedDictionary<StructureRef, long>();

        /// <summary>Lift-pass income per sales point (a pass office or a lift's window) today and this season.</summary>
        public IReadOnlyDictionary<StructureRef, long> BySalesPointToday => _bySalesPointToday;

        public IReadOnlyDictionary<StructureRef, long> BySalesPointSeason => _bySalesPointSeason;

        /// <summary>Books passes sold at <paramref name="salesPoint"/> (game-play-guest-amenities design §3).</summary>
        public void LiftPass(StructureRef salesPoint, long taler)
        {
            LiftPass(taler);
            _bySalesPointToday.TryGetValue(salesPoint, out var t);
            _bySalesPointToday[salesPoint] = t + taler;
            _bySalesPointSeason.TryGetValue(salesPoint, out var s);
            _bySalesPointSeason[salesPoint] = s + taler;
        }

        internal void RestoreSalesPoint(StructureRef salesPoint, long today, long season)
        {
            if (today != 0)
            {
                _bySalesPointToday[salesPoint] = today;
            }

            if (season != 0)
            {
                _bySalesPointSeason[salesPoint] = season;
            }
        }

        /// <summary>Locker rentals (game-play-guest-amenities design §6) today and this season, in total and per locker room.</summary>
        public long LockersToday;
        public long LockersSeason;

        private readonly SortedDictionary<StructureRef, long> _byLockerRoomToday = new SortedDictionary<StructureRef, long>();
        private readonly SortedDictionary<StructureRef, long> _byLockerRoomSeason = new SortedDictionary<StructureRef, long>();

        public IReadOnlyDictionary<StructureRef, long> ByLockerRoomToday => _byLockerRoomToday;

        public IReadOnlyDictionary<StructureRef, long> ByLockerRoomSeason => _byLockerRoomSeason;

        /// <summary>Books a locker rental in <paramref name="room"/>.</summary>
        public void Lockers(StructureRef room, long taler)
        {
            LockersToday += taler;
            LockersSeason += taler;
            _byLockerRoomToday.TryGetValue(room, out var t);
            _byLockerRoomToday[room] = t + taler;
            _byLockerRoomSeason.TryGetValue(room, out var s);
            _byLockerRoomSeason[room] = s + taler;
        }

        internal void RestoreLockerRoom(StructureRef room, long today, long season)
        {
            if (today != 0)
            {
                _byLockerRoomToday[room] = today;
            }

            if (season != 0)
            {
                _byLockerRoomSeason[room] = season;
            }
        }

        internal void RestoreSeason(StructureRef structure, long taler) => _byAccommodationSeason[structure] = taler;

        internal void RestoreToday(StructureRef structure, long taler) => _byAccommodationToday[structure] = taler;

        internal void Clear()
        {
            AccommodationToday = AccommodationSeason = LiftPassToday = LiftPassSeason = 0;
            RentalToday = RentalSeason = ShopToday = ShopSeason = 0;
            SkiSchoolToday = SkiSchoolSeason = 0;
            LockersToday = LockersSeason = 0;
            FoodAndDrinkToday = FoodAndDrinkSeason = 0;
            _byVenueToday.Clear();
            _byVenueSeason.Clear();
            _guestsByVenueToday.Clear();
            _bySalesPointToday.Clear();
            _bySalesPointSeason.Clear();
            _byLockerRoomToday.Clear();
            _byLockerRoomSeason.Clear();
            _bySchoolToday.Clear();
            _bySchoolSeason.Clear();
            _byRetailToday.Clear();
            _byRetailSeason.Clear();
            Day = -1;
            _byAccommodationToday.Clear();
            _byAccommodationSeason.Clear();
        }
    }
}
