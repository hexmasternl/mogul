using System;
using System.Collections.Generic;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>A built retail building as the visitors see it: id, kind, entrance, rental rate and shop capacity.</summary>
    public readonly struct VisitorRetail
    {
        public VisitorRetail(int id, RetailKind kind, float2 entrance, float2 front, int servicePerHour, int capacity, string name)
        {
            Id = id;
            Kind = kind;
            Entrance = entrance;
            Front = front;
            ServicePerHour = servicePerHour;
            Capacity = capacity;
            Name = name;
        }

        public int Id { get; }

        public RetailKind Kind { get; }

        /// <summary>The entrance on the map (the middle of the front edge).</summary>
        public float2 Entrance { get; }

        /// <summary>Unit direction out of the front, along which the rental line stands.</summary>
        public float2 Front { get; }

        public int ServicePerHour { get; }

        public int Capacity { get; }

        public string Name { get; }

        public StructureRef Structure => new StructureRef(StructureKind.Retail, Id);

        public static VisitorRetail Of(BuiltRetail r)
        {
            var d = r.Design;
            var front = Services.ServiceBuildingPlacement.ToWorld(float2.zero, r.YawDegrees, new float2(0f, 1f));
            return new VisitorRetail(r.Id, d.Kind, r.EntrancePosition, math.normalizesafe(front, new float2(0f, 1f)), d.ServicePerHour, d.Capacity, d.Name);
        }
    }

    /// <summary>The one rental price for every rental (game-play-ski-rental-and-shop design §3, §7).</summary>
    public sealed class RentalPricing
    {
        /// <summary>The default rental price per ski day (balance file).</summary>
        public static int DefaultPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.Rental.DefaultTaler;

        public static int MinPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.Rental.MinTaler;
        public static int MaxPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.Rental.MaxTaler;

        /// <summary>What a visitor expects to pay per ski day before tolerance.</summary>
        public static int ExpectedPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.RentalExpectedTaler;

        private int _price = DefaultPrice;

        /// <summary>Tl per ski day, 0–999.</summary>
        public int Price
        {
            get => _price;
            set
            {
                var clamped = Math.Max(MinPrice, Math.Min(MaxPrice, value));
                if (clamped != _price)
                {
                    _price = clamped;
                    PriceChanged?.Invoke(clamped);
                }
            }
        }

        public event Action<int> PriceChanged;

        /// <summary>Whether a group with <paramref name="tolerance"/> accepts the price (price ≤ 30 × tolerance).</summary>
        public bool Accepts(float tolerance) => _price <= ExpectedPrice * tolerance + 1e-4f;
    }

    /// <summary>One rental's line: visitor ids in arrival order and the serving credit (design §3).</summary>
    public sealed class RentalLine
    {
        public readonly List<int> Visitors = new List<int>();
        public double Credit;
    }

    /// <summary>Why a visitor left a rental without gear.</summary>
    public enum RentalRefusal
    {
        Price,
        Full,
    }

    /// <summary>Rental visits before the first lift (game-play-ski-rental-and-shop design §3).</summary>
    public sealed partial class VisitorSystem
    {
        private const byte ToRetail = 3;

        /// <summary>How long a visitor waits in a rental line before going without gear today (game seconds).</summary>
        public const double RentalWaitLimitSeconds = 30 * 60;

        /// <summary>How long the gear fitting takes inside (game seconds).</summary>
        public const double RentalFittingSeconds = 3 * 60;

        /// <summary>Metres between places in a rental line.</summary>
        public const float RentalLineSpacing = 1f;

        private readonly SortedDictionary<int, RentalLine> _rentalLines = new SortedDictionary<int, RentalLine>();

        /// <summary>The rental price.</summary>
        public RentalPricing RentalPricing { get; } = new RentalPricing();

        /// <summary>The rental lines by rental id.</summary>
        public IReadOnlyDictionary<int, RentalLine> RentalLines => _rentalLines;

        /// <summary>Served visitors today per rental, and visits today per shop.</summary>
        public IReadOnlyDictionary<int, int> RentalServedToday => _servedToday;

        private readonly SortedDictionary<int, int> _servedToday = new SortedDictionary<int, int>();
        private long _servedDay = -1;

        /// <summary>Sales today per shop: visits that ended in a sale, counted when the shopper leaves.</summary>
        public IReadOnlyDictionary<int, int> ShopSalesToday => _salesToday;

        private readonly SortedDictionary<int, int> _salesToday = new SortedDictionary<int, int>();

        /// <summary>Raised when a visitor leaves a rental without gear (rental id, visitor id, reason).</summary>
        public event Action<int, int, RentalRefusal> RentalRefused;

        /// <summary>Raised when a visitor is served at a rental (rental id, visitor id, accepted the price).</summary>
        public event Action<int, int, bool> RentalServed;

        /// <summary>Whether <paramref name="v"/> still needs gear today.</summary>
        private static bool NeedsRental(Visitor v, long day) => v.Rental && v.RentedUntilDay < day && v.WentWithoutDay != day;

        /// <summary>From home in the morning: walks to the nearest rental instead of a lift when gear is needed.</summary>
        private bool TryWalkToRental(IVisitorWorld world, Visitor v, long t)
        {
            var day = DayOf(t);
            if (!NeedsRental(v, day) || HourOf(t) >= Tuning.LiftHours.CloseHour)
            {
                return false;
            }

            var best = -1;
            var bestD = float.MaxValue;
            var retail = world.Retail;
            for (var i = 0; i < retail.Count; i++)
            {
                if (retail[i].Kind != RetailKind.Rental)
                {
                    continue;
                }

                var d = math.distance(v.Position, retail[i].Entrance);
                if (d < bestD - 1e-3f)
                {
                    bestD = d;
                    best = i;
                }
            }

            if (best < 0)
            {
                return false;
            }

            v.RetailId = retail[best].Id;
            v.RetailPhase = 0;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToRetail;
            v.WalkTarget = retail[best].Entrance;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            return true;
        }

        /// <summary>At the entrance: joins the line.</summary>
        private void ArriveAtRetail(Visitor v, double t)
        {
            if (!_rentalLines.TryGetValue(v.RetailId, out var line))
            {
                _rentalLines[v.RetailId] = line = new RentalLine();
            }

            line.Visitors.Add(v.Id);
            v.State = VisitorState.InVenue;
            v.RetailPhase = 1;
            v.RetailSince = t;
        }

        /// <summary>
        /// Serves the rental lines over <paramref name="before"/> … <paramref name="now"/> (game seconds) between lift
        /// opening and 16:00, lets fitted visitors go on to a lift and sends those who waited too long on without gear.
        /// </summary>
        private void StepRentals(IVisitorWorld world, long before, long now)
        {
            var day = DayOf(now);
            if (_servedDay != day)
            {
                _servedDay = day;
                _servedToday.Clear();
                _salesToday.Clear();
            }

            var hour = HourOf(now);
            var open = hour >= Tuning.LiftHours.EarlyQueueHour && hour < Tuning.LiftHours.CloseHour; // from early queueing to closing (game-play-lift-opening-hours)
            var retail = world.Retail;
            foreach (var pair in _rentalLines)
            {
                var line = pair.Value;
                line.Visitors.RemoveAll(id => Registry.Find(id) is not { } x || x.RetailId != pair.Key || x.RetailPhase != 1);
                var rate = 0;
                for (var i = 0; i < retail.Count; i++)
                {
                    if (retail[i].Id == pair.Key)
                    {
                        rate = retail[i].ServicePerHour;
                        PlaceLine(line, retail[i]);
                    }
                }

                if (line.Visitors.Count == 0 || !open || rate <= 0)
                {
                    line.Credit = 0;
                    continue;
                }

                line.Credit += rate / 3600.0 * (now - before);
                while (line.Credit >= 1.0 && line.Visitors.Count > 0)
                {
                    line.Credit -= 1.0;
                    var v = Registry.Find(line.Visitors[0]);
                    line.Visitors.RemoveAt(0);
                    Serve(world, v, pair.Key, now);
                }

                if (line.Visitors.Count == 0)
                {
                    line.Credit = 0;
                }
            }

            foreach (var v in Registry.All)
            {
                if (v.RetailId < 0 || v.State != VisitorState.InVenue)
                {
                    continue;
                }

                if (v.RetailPhase == 2 && now >= v.WaitUntil)
                {
                    LeaveRetail(world, v, now);
                }
                else if (v.RetailPhase == 1 && (now - v.RetailSince >= RentalWaitLimitSeconds || !open && hour >= Tuning.LiftHours.CloseHour))
                {
                    v.WentWithoutDay = day;
                    RentalRefused?.Invoke(v.RetailId, v.Id, RentalRefusal.Full);
                    LeaveRetail(world, v, now);
                }
            }
        }

        private void PlaceLine(RentalLine line, in VisitorRetail rental)
        {
            for (var i = 0; i < line.Visitors.Count; i++)
            {
                var v = Registry.Find(line.Visitors[i]);
                if (v != null)
                {
                    v.Position = rental.Entrance + rental.Front * (RentalLineSpacing * (i + 1));
                }
            }
        }

        /// <summary>Serves one visitor: the accept rule, payment for the remaining ski days, then 3 minutes inside (design §3).</summary>
        private void Serve(IVisitorWorld world, Visitor v, int rentalId, long now)
        {
            var day = DayOf(now);
            var group = Registry.FindGroup(v.GroupId);
            var tolerance = group?.Tolerance ?? 1f;
            var daysLeft = v.Kind == VisitorKind.StayGuest ? Math.Max(1L, v.StayStartDay + v.StayDays - day) : 1L;
            v.RentedUntilDay = day + daysLeft - 1;
            _servedToday.TryGetValue(rentalId, out var served);
            _servedToday[rentalId] = served + 1;
            var accepts = RentalPricing.Accepts(tolerance);
            if (accepts)
            {
                var taler = RentalPricing.Price * daysLeft;
                if (taler > 0)
                {
                    world.Receive(taler, Economy.Finance.FinanceCategory.Rentals, new StructureRef(StructureKind.Retail, rentalId));
                    Spend(v, taler);
                }

                Income.StartDay(day);
                Income.Rental(new StructureRef(StructureKind.Retail, rentalId), taler);
                v.RetailPhase = 2;
                v.WaitUntil = now + RentalFittingSeconds;
            }
            else
            {
                RentalRefused?.Invoke(rentalId, v.Id, RentalRefusal.Price);
                LeaveRetail(world, v, now);
            }

            RentalWarning.Record(day, rentalId, !accepts);
            if (!accepts)
            {
                Raise(RentalWarning.Check(world, day, RentalPricing.Price, now, NextNotificationIdIf));
            }

            RentalServed?.Invoke(rentalId, v.Id, accepts);
        }

        /// <summary>The rental price warning's counts (design §7).</summary>
        public RentalPriceWarning RentalWarning { get; } = new RentalPriceWarning();

        private long NextNotificationIdIf() => NextNotificationId();
    }

    /// <summary>
    /// The rental price warning (game-play-ski-rental-and-shop design §7): one Warning when at least 25 served
    /// visitors refused the price in the last 5 days and they are at least 35 % of those served; Show me goes to the
    /// rental with the most refusals. Raised again only after a price change or 5 days.
    /// </summary>
    public sealed class RentalPriceWarning
    {
        public const int Days = 5;
        public const int MinRefusals = 25;
        public const float MinShare = 0.35f;

        /// <summary>One served visitor: day, rental and whether they refused the price.</summary>
        public readonly List<(long Day, int RentalId, bool Refused)> Records = new List<(long, int, bool)>();

        /// <summary>The day and price of the last warning; −1: none.</summary>
        public long WarnedDay = -1;

        public int WarnedPrice = -1;

        public void Record(long day, int rentalId, bool refused)
        {
            Records.RemoveAll(r => r.Day <= day - Days);
            Records.Add((day, rentalId, refused));
        }

        /// <summary>The warning to raise now, or null.</summary>
        public Views.Notification Check(IVisitorWorld world, long day, int price, long now, Func<long> nextId)
        {
            if (WarnedDay >= 0 && WarnedPrice == price && day - WarnedDay < Days)
            {
                return null;
            }

            var served = 0;
            var refused = 0;
            var byRental = new SortedDictionary<int, int>();
            foreach (var r in Records)
            {
                if (r.Day <= day - Days)
                {
                    continue;
                }

                served++;
                if (r.Refused)
                {
                    refused++;
                    byRental.TryGetValue(r.RentalId, out var n);
                    byRental[r.RentalId] = n + 1;
                }
            }

            if (refused < MinRefusals || refused < MinShare * served)
            {
                return null;
            }

            var worst = -1;
            var most = 0;
            foreach (var pair in byRental)
            {
                if (pair.Value > most)
                {
                    most = pair.Value;
                    worst = pair.Key;
                }
            }

            var at = float2.zero;
            var name = "the rental";
            foreach (var r in world.Retail)
            {
                if (r.Id == worst)
                {
                    at = r.Entrance;
                    name = r.Name;
                }
            }

            WarnedDay = day;
            WarnedPrice = price;
            return new Views.Notification(nextId(), Views.NotificationSeverity.Warning, "Rental price too high",
                $"{refused} of {served} visitors refused the rental price of Tl {price} in the last {Days} days and skied without rented gear. " +
                $"Lower the price in the {name} panel.", now, at);
        }
    }

    public sealed partial class VisitorSystem
    {

        /// <summary>Out of the rental (with or without gear): on to the nearest lift, or home after 16:00.</summary>
        private void LeaveRetail(IVisitorWorld world, Visitor v, long now)
        {
            v.RetailId = -1;
            v.RetailPhase = 0;
            v.WalkPurpose = 0;
            v.State = VisitorState.Walking;
            v.Edge = -1;
            v.Route.Clear();
            v.Node = NearestNode(v.Position);
            if (TryWalkToPassOrAfter(world, v, now)) // a pass, a locker and a lesson after the rental (guest amenities, ski school)
            {
                return;
            }

            Decide(world, v, now);
        }
    }
}

namespace Mogul.Simulation.Visitors
{
    /// <summary>Saving the retail state (game-play-ski-rental-and-shop task 4.4).</summary>
    public sealed partial class VisitorSystem
    {
        private void ResetRetail()
        {
            _rentalLines.Clear();
            _servedToday.Clear();
            _salesToday.Clear();
            _servedDay = -1;
            RentalPricing.Price = RentalPricing.DefaultPrice;
            RentalWarning.Records.Clear();
            RentalWarning.WarnedDay = -1;
            RentalWarning.WarnedPrice = -1;
        }

        private Saving.RetailVisitsSnapshot CaptureRetail()
        {
            var s = new Saving.RetailVisitsSnapshot
            {
                RentalPrice = RentalPricing.Price, ServedDay = _servedDay, WarnedDay = RentalWarning.WarnedDay, WarnedPrice = RentalWarning.WarnedPrice,
            };
            foreach (var pair in _rentalLines)
            {
                s.Lines.Add(new Saving.RentalLineSnapshot { RentalId = pair.Key, Credit = pair.Value.Credit, Visitors = pair.Value.Visitors.ToArray() });
            }

            foreach (var pair in _servedToday)
            {
                _salesToday.TryGetValue(pair.Key, out var sales);
                s.ServedToday.Add(new Saving.RetailCountSnapshot { Id = pair.Key, Count = pair.Value, Sales = sales });
            }

            foreach (var pair in _salesToday)
            {
                if (!_servedToday.ContainsKey(pair.Key))
                {
                    s.ServedToday.Add(new Saving.RetailCountSnapshot { Id = pair.Key, Count = 0, Sales = pair.Value });
                }
            }

            foreach (var r in RentalWarning.Records)
            {
                s.WarningRecords.Add(new Saving.RentalRecordSnapshot { Day = r.Day, RentalId = r.RentalId, Refused = r.Refused });
            }

            return s;
        }

        private void RestoreRetail(Saving.RetailVisitsSnapshot s)
        {
            if (s == null)
            {
                return;
            }

            RentalPricing.Price = s.RentalPrice;
            _servedDay = s.ServedDay;
            RentalWarning.WarnedDay = s.WarnedDay;
            RentalWarning.WarnedPrice = s.WarnedPrice;
            foreach (var l in s.Lines ?? new List<Saving.RentalLineSnapshot>())
            {
                var line = new RentalLine { Credit = l.Credit };
                line.Visitors.AddRange(l.Visitors ?? Array.Empty<int>());
                _rentalLines[l.RentalId] = line;
            }

            foreach (var c in s.ServedToday ?? new List<Saving.RetailCountSnapshot>())
            {
                if (c.Count > 0)
                {
                    _servedToday[c.Id] = c.Count;
                }

                if (c.Sales > 0)
                {
                    _salesToday[c.Id] = c.Sales;
                }
            }

            foreach (var r in s.WarningRecords ?? new List<Saving.RentalRecordSnapshot>())
            {
                RentalWarning.Records.Add((r.Day, r.RentalId, r.Refused));
            }
        }
    }
}

namespace Mogul.Simulation.Visitors
{
    /// <summary>Shop visits after skiing (game-play-ski-rental-and-shop design §4).</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>Walking to a shop (before arriving).</summary>
        private const byte ToShopPhase = 5;

        /// <summary>Inside a shop.</summary>
        private const byte ShoppingPhase = 3;

        /// <summary>Raised when a visitor enters a shop (shop id, visitor id).</summary>
        public event Action<int, int> ShopEntered;

        /// <summary>Raised when a visitor finds a shop full (shop id, visitor id).</summary>
        public event Action<int, int> ShopFull;

        /// <summary>Raised when a shopper leaves (shop id, visitor id, sale in Tl).</summary>
        public event Action<int, int, int> ShopLeft;

        /// <summary>Shoppers inside shop <paramref name="shopId"/> now.</summary>
        public int ShoppersIn(int shopId)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                n += v.RetailId == shopId && v.RetailPhase == ShoppingPhase ? 1 : 0;
            }

            return n;
        }

        /// <summary>On the way home after skiing: rolls once a day for a shop visit and walks to the nearest open shop.</summary>
        private bool TryWalkToShop(IVisitorWorld world, Visitor v, long t)
        {
            var day = DayOf(t);
            if (v.ShopDay == day || HourOf(t) >= Tuning.ShopCloseHour || !HasShop(world))
            {
                return false;
            }

            v.ShopDay = day;
            var chance = v.Kind == VisitorKind.StayGuest ? Tuning.ShopChanceStay : Tuning.ShopChanceDay;
            if (_agentRandom.NextFloat() >= chance)
            {
                return false;
            }

            var best = -1;
            var bestD = float.MaxValue;
            var retail = world.Retail;
            for (var i = 0; i < retail.Count; i++)
            {
                if (retail[i].Kind != RetailKind.Shop)
                {
                    continue;
                }

                var d = math.distance(v.Position, retail[i].Entrance);
                if (d < bestD - 1e-3f)
                {
                    bestD = d;
                    best = i;
                }
            }

            v.RetailId = retail[best].Id;
            v.RetailPhase = ToShopPhase;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToRetail;
            v.WalkTarget = retail[best].Entrance;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            return true;
        }

        private static bool HasShop(IVisitorWorld world)
        {
            foreach (var r in world.Retail)
            {
                if (r.Kind == RetailKind.Shop)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>At the shop door: in when there is room (sale rolled now), otherwise "full" and home.</summary>
        private void ArriveAtShop(IVisitorWorld world, Visitor v, long t)
        {
            var capacity = 0;
            foreach (var r in world.Retail)
            {
                if (r.Id == v.RetailId)
                {
                    capacity = r.Capacity;
                }
            }

            var shopId = v.RetailId;
            if (ShoppersIn(shopId) >= capacity || HourOf(t) >= Tuning.ShopCloseHour)
            {
                ShopFull?.Invoke(shopId, v.Id);
                v.RetailId = -1;
                v.RetailPhase = 0;
                WalkHome(world, v);
                return;
            }

            v.State = VisitorState.InVenue;
            v.RetailPhase = ShoppingPhase;
            v.WaitUntil = t + _agentRandom.NextFloat(Tuning.ShopMinMinutes, Tuning.ShopMaxMinutes) * 60f;
            v.ShopSale = _agentRandom.NextFloat() < Money.ShopSaleChance ? _agentRandom.NextInt(Money.ShopSaleMinTaler, Money.ShopSaleMaxTaler + 1) : 0;
            _servedToday.TryGetValue(shopId, out var visits);
            _servedToday[shopId] = visits + 1;
            ShopEntered?.Invoke(shopId, v.Id);
        }

        /// <summary>Out of the shop: books the margin on the sale and walks home.</summary>
        private void LeaveShop(IVisitorWorld world, Visitor v, long now)
        {
            var shopId = v.RetailId;
            var sale = v.ShopSale;
            Spend(v, sale);
            var margin = (long)Math.Round(sale * (double)Money.ShopMargin, MidpointRounding.AwayFromZero);
            if (margin > 0)
            {
                world.Receive(margin, Economy.Finance.FinanceCategory.OtherIncome, new StructureRef(StructureKind.Retail, shopId));
                Income.StartDay(DayOf(now));
                Income.Shop(new StructureRef(StructureKind.Retail, shopId), margin);
            }

            if (sale > 0)
            {
                _salesToday.TryGetValue(shopId, out var sales);
                _salesToday[shopId] = sales + 1;
            }

            v.ShopSale = 0;
            v.RetailId = -1;
            v.RetailPhase = 0;
            WalkHome(world, v);
            ShopLeft?.Invoke(shopId, v.Id, sale);
        }

        /// <summary>Lets shoppers out after their time or at closing.</summary>
        private void StepShops(IVisitorWorld world, long now)
        {
            var closed = HourOf(now) >= Tuning.ShopCloseHour;
            foreach (var v in Registry.All)
            {
                if (v.RetailPhase == ShoppingPhase && v.State == VisitorState.InVenue && (now >= v.WaitUntil || closed))
                {
                    LeaveShop(world, v, now);
                }
            }
        }
    }
}
