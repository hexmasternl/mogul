using System;
using System.Collections.Generic;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Where lift passes are sold (lift-pass-offices spec, design §3): a built pass office (120 per game hour) or the
    /// ticket window of a built lift's base station (30 per game hour). The id is the office's or the lift's structure.
    /// </summary>
    public readonly struct SalesPoint
    {
        public SalesPoint(StructureRef id, float2 entrance, float2 front, int ratePerHour, string name)
        {
            Id = id;
            Entrance = entrance;
            Front = front;
            RatePerHour = ratePerHour;
            Name = name;
        }

        public StructureRef Id { get; }

        public float2 Entrance { get; }

        /// <summary>Unit direction the line stands along.</summary>
        public float2 Front { get; }

        public int RatePerHour { get; }

        /// <summary>The office's or the lift's name.</summary>
        public string Name { get; }

        /// <summary>True for a lift's base-station window, false for a pass office.</summary>
        public bool IsWindow => Id.Kind == StructureKind.Lift;
    }

    /// <summary>One sales point's line: visitor ids in arrival order and the serving credit.</summary>
    public sealed class PassLine
    {
        public readonly List<int> Visitors = new List<int>();
        public double Credit;
    }

    /// <summary>One sales point's figures: served and gave up today, the summed wait of today's served, and the season.</summary>
    public sealed class PassSalesFigures
    {
        public int ServedToday;
        public int GaveUpToday;
        public double WaitSecondsToday;
        public int ServedSeason;
        public long TalerSeason;

        /// <summary>The average wait of today's served visitors in game minutes; 0 when none.</summary>
        public double AverageWaitMinutes => ServedToday > 0 ? WaitSecondsToday / ServedToday / 60.0 : 0.0;
    }

    /// <summary>Buying lift passes at sales points before the first lift (game-play-guest-amenities design §3–4).</summary>
    public sealed partial class VisitorSystem
    {
        private const byte ToSales = 8;

        private readonly SortedDictionary<StructureRef, PassLine> _passLines = new SortedDictionary<StructureRef, PassLine>();
        private readonly SortedDictionary<StructureRef, PassSalesFigures> _passFigures = new SortedDictionary<StructureRef, PassSalesFigures>();
        private readonly SortedDictionary<StructureRef, long> _passWarnedDay = new SortedDictionary<StructureRef, long>();
        private long _passDay = -1;

        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the network and the amenities when either changes.")]
        private readonly List<SalesPoint> _salesPoints = new List<SalesPoint>();

        [Mogul.Simulation.Saving.NotSaved("Cache key of the sales points: the network they were built from.")]
        private ResortNetwork _salesNetwork;

        [Mogul.Simulation.Saving.NotSaved("Cache key of the sales points: the amenity list they were built from.")]
        private int _salesAmenitySignature = -1;

        /// <summary>The pass lines by sales point.</summary>
        public IReadOnlyDictionary<StructureRef, PassLine> PassLines => _passLines;

        /// <summary>Today's and this season's figures per sales point.</summary>
        public IReadOnlyDictionary<StructureRef, PassSalesFigures> PassFigures => _passFigures;

        /// <summary>Passes sold per pass type, today and this season (game-play-lift-pass-types-periods design §5).</summary>
        public PassSalesCounts PassCounts { get; } = new PassSalesCounts();

        /// <summary>Raised when a visitor buys passes (sales point, visitor id, taler).</summary>
        public event Action<StructureRef, int, long> PassSold;

        /// <summary>Raised when a visitor gives up on a pass line (sales point, visitor id).</summary>
        public event Action<StructureRef, int> PassGivenUp;

        /// <summary>The sales points of <paramref name="world"/>: pass offices in id order, then lift windows in lift id order.</summary>
        public IReadOnlyList<SalesPoint> SalesPoints(IVisitorWorld world)
        {
            var amenities = (world as IAmenityWorld)?.Amenities;
            var signature = Signature(amenities);
            var network = world?.Network ?? ResortNetwork.Empty;
            if (ReferenceEquals(network, _salesNetwork) && signature == _salesAmenitySignature)
            {
                return _salesPoints;
            }

            _salesNetwork = network;
            _salesAmenitySignature = signature;
            _salesPoints.Clear();
            if (amenities != null)
            {
                foreach (var a in amenities)
                {
                    if (a.Kind == AmenityKind.PassOffice)
                    {
                        _salesPoints.Add(new SalesPoint(a.Structure, a.Entrance, a.Front, a.Capacity, a.Name));
                    }
                }
            }

            var windows = new SortedDictionary<int, SalesPoint>();
            foreach (var lift in network.Lifts.Values)
            {
                if (lift.Down || lift.FromStation != 0)
                {
                    continue;
                }

                var id = lift.GroupId >= 0 ? lift.GroupId : lift.Id;
                var along = math.normalizesafe(lift.Exit - lift.Entrance, new float2(0f, 1f));
                windows[id] = new SalesPoint(new StructureRef(StructureKind.Lift, id), lift.Entrance + new float2(along.y, -along.x) * 4f,
                    new float2(along.y, -along.x), AmenityTuning.WindowSalesPerHour, lift.Name);
            }

            _salesPoints.AddRange(windows.Values);
            return _salesPoints;
        }

        private static int Signature(IReadOnlyList<VisitorAmenity> amenities)
        {
            if (amenities == null)
            {
                return 0;
            }

            var h = amenities.Count;
            foreach (var a in amenities)
            {
                h = h * 31 + a.Id * 7 + (int)a.Kind;
            }

            return h;
        }

        /// <summary>Whether <paramref name="v"/> has no pass for <paramref name="day"/> and has not given up on one today.</summary>
        internal static bool NeedsPass(Visitor v, long day) => v.PassUntilDay < day && v.WentWithoutPassDay != day;

        /// <summary>Whether <paramref name="v"/> gave up queueing for a pass today (no skiing today).</summary>
        internal static bool WithoutPassToday(Visitor v, long day) => v.PassUntilDay < day && v.WentWithoutPassDay == day;

        /// <summary>The visitor's expected cost of a sales point in game seconds: walk there plus the line's wait.</summary>
        private double SalesScore(Visitor v, in SalesPoint point)
        {
            var walk = math.distance(v.Position, point.Entrance) / math.max(0.1f, Tuning.WalkSpeed) * Time.GameClockSettings.DayRate;
            var waiting = _passLines.TryGetValue(point.Id, out var line) ? line.Visitors.Count : 0;
            foreach (var other in Registry.All)
            {
                if (other.SalesPhase == 1 && other.SalesPoint.Equals(point.Id))
                {
                    waiting++;
                }
            }

            return walk + waiting * 3600.0 / math.max(1, point.RatePerHour);
        }

        /// <summary>Going out without a pass for today: walks to the sales point with the lowest walk plus wait.</summary>
        private bool TryWalkToSalesPoint(IVisitorWorld world, Visitor v, long t)
        {
            var day = DayOf(t);
            if (!NeedsPass(v, day) || HourOf(t) >= Tuning.LiftHours.CloseHour)
            {
                return false;
            }

            var points = SalesPoints(world);
            var best = -1;
            var bestScore = double.MaxValue;
            for (var i = 0; i < points.Count; i++)
            {
                var score = SalesScore(v, points[i]);
                if (score < bestScore - 1e-6 || Math.Abs(score - bestScore) <= 1e-6 && best >= 0 && points[i].Id.CompareTo(points[best].Id) < 0)
                {
                    bestScore = score;
                    best = i;
                }
            }

            if (best < 0)
            {
                return false;
            }

            v.SalesPoint = points[best].Id;
            v.SalesPhase = 1;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToSales;
            v.WalkTarget = points[best].Entrance;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            return true;
        }

        /// <summary>At the sales point: joins its line.</summary>
        private void ArriveAtSalesPoint(Visitor v, double t)
        {
            if (!_passLines.TryGetValue(v.SalesPoint, out var line))
            {
                _passLines[v.SalesPoint] = line = new PassLine();
            }

            line.Visitors.Add(v.Id);
            v.State = VisitorState.InVenue;
            v.SalesPhase = 2;
            v.SalesSince = t;
        }

        private PassSalesFigures FiguresOf(StructureRef point)
        {
            if (!_passFigures.TryGetValue(point, out var f))
            {
                _passFigures[point] = f = new PassSalesFigures();
            }

            return f;
        }

        /// <summary>
        /// Serves the pass lines over <paramref name="before"/> … <paramref name="now"/> between lift opening and 16:00 at
        /// each sales point's rate, sends visitors who waited 45 minutes (or at 16:00) home without a pass and raises the
        /// long-queue warning.
        /// </summary>
        private void StepPasses(IVisitorWorld world, long before, long now)
        {
            var day = DayOf(now);
            PassCounts.StartDay(day, SeasonDemand.SeasonYearOf(Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(now).Date));
            if (_passDay != day)
            {
                _passDay = day;
                foreach (var f in _passFigures.Values)
                {
                    f.ServedToday = f.GaveUpToday = 0;
                    f.WaitSecondsToday = 0;
                }
            }

            if (_passLines.Count == 0)
            {
                return;
            }

            var hour = HourOf(now);
            var open = hour >= Tuning.LiftHours.EarlyQueueHour && hour < Tuning.LiftHours.CloseHour; // from early queueing to closing (game-play-lift-opening-hours)
            var points = SalesPoints(world);
            List<StructureRef> gone = null;
            foreach (var pair in _passLines)
            {
                var line = pair.Value;
                line.Visitors.RemoveAll(id => Registry.Find(id) is not { } x || x.SalesPhase != 2 || !x.SalesPoint.Equals(pair.Key));
                var index = -1;
                for (var i = 0; i < points.Count; i++)
                {
                    if (points[i].Id.Equals(pair.Key))
                    {
                        index = i;
                        break;
                    }
                }

                if (index < 0)
                {
                    // The sales point is gone (its lift was removed): its line looks again.
                    (gone ??= new List<StructureRef>()).Add(pair.Key);
                    continue;
                }

                var point = points[index];
                PlaceLine(line.Visitors, point.Entrance, point.Front);
                if (open && line.Visitors.Count > 0)
                {
                    line.Credit += point.RatePerHour / 3600.0 * (now - before);
                    while (line.Credit >= 1.0 && line.Visitors.Count > 0)
                    {
                        line.Credit -= 1.0;
                        var v = Registry.Find(line.Visitors[0]);
                        line.Visitors.RemoveAt(0);
                        SellPasses(world, v, point, now);
                    }
                }

                if (line.Visitors.Count == 0)
                {
                    line.Credit = 0;
                }

                CheckPassQueue(point, line, day, now);
            }

            if (gone != null)
            {
                foreach (var key in gone)
                {
                    foreach (var id in _passLines[key].Visitors)
                    {
                        if (Registry.Find(id) is { } v)
                        {
                            LeaveSalesPoint(world, v, now);
                        }
                    }

                    _passLines.Remove(key);
                }
            }

            foreach (var v in Registry.All)
            {
                if (v.SalesPhase == 2 && v.State == VisitorState.InVenue
                                      && (now - v.SalesSince >= AmenityTuning.PassWaitLimitSeconds || hour >= Tuning.LiftHours.CloseHour))
                {
                    GiveUpPass(world, v, now);
                }
            }
        }

        private void PlaceLine(List<int> visitors, float2 entrance, float2 front)
        {
            for (var i = 0; i < visitors.Count; i++)
            {
                var v = Registry.Find(visitors[i]);
                if (v != null)
                {
                    v.Position = entrance + front * (AmenityTuning.LineSpacing * (i + 1));
                }
            }
        }

        /// <summary>
        /// Sells the visitor their passes at today's prices: a 1-day pass for a day visitor, the cheapest combination for the
        /// ski days left (today included) for a stay guest.
        /// </summary>
        private void SellPasses(IVisitorWorld world, Visitor v, in SalesPoint point, long now)
        {
            if (v == null)
            {
                return;
            }

            var day = DayOf(now);
            var prices = world.PassPricesOn(Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(now).Date) ?? new[] { 45, 120, 190, 250 };
            var daysLeft = v.Kind == VisitorKind.StayGuest ? Math.Max(1, (int)(v.StayStartDay + v.StayDays - day)) : 1;
            var (passes, total) = v.Kind == VisitorKind.StayGuest ? PassPlanner.Cheapest(daysLeft, prices) : (new[] { 1 }, (long)prices[0]);
            v.Passes = passes;
            v.PassesPaidTaler += total;
            v.PassUntilDay = day + daysLeft - 1;
            Spend(v, total);
            Income.StartDay(day);
            if (total > 0)
            {
                world.Receive(total, Economy.Finance.FinanceCategory.LiftPasses, point.Id);
            }

            Income.LiftPass(point.Id, total);
            CountPasses(passes, now);
            var f = FiguresOf(point.Id);
            f.ServedToday++;
            f.ServedSeason++;
            f.TalerSeason += total;
            f.WaitSecondsToday += Math.Max(0.0, now - v.SalesSince);
            PassSold?.Invoke(point.Id, v.Id, total);
            LeaveSalesPoint(world, v, now);
        }

        /// <summary>Gave up waiting: no payment; the visitor walks home and skis no more today (a day visitor goes home).</summary>
        private void GiveUpPass(IVisitorWorld world, Visitor v, long now)
        {
            var point = v.SalesPoint;
            v.WentWithoutPassDay = DayOf(now);
            v.SalesPhase = 0;
            FiguresOf(point).GaveUpToday++;
            OnGaveUpPass(v, now);
            PassGivenUp?.Invoke(point, v.Id);
            WalkHome(world, v);
        }

        /// <summary>After buying: on to a lesson or the lifts, as after a rental.</summary>
        private void LeaveSalesPoint(IVisitorWorld world, Visitor v, long now)
        {
            v.SalesPhase = 0;
            v.WalkPurpose = 0;
            v.State = VisitorState.Walking;
            v.Edge = -1;
            v.Route.Clear();
            v.Node = NearestNode(v.Position);
            if (TryAfterPass(world, v, now))
            {
                return;
            }

            Decide(world, v, now);
        }

        /// <summary>The steps between buying a pass and the first lift: a locker, then a lesson.</summary>
        private bool TryAfterPass(IVisitorWorld world, Visitor v, long now) =>
            TryRentLocker(world, v, now) || TryWalkToSchool(world, v, now);

        /// <summary>Raises the "Long queue for lift passes" Warning once per sales point per day when the wait passes 20 minutes.</summary>
        private void CheckPassQueue(in SalesPoint point, PassLine line, long day, long now)
        {
            var waitMinutes = line.Visitors.Count * 60.0 / Math.Max(1, point.RatePerHour);
            if (waitMinutes <= AmenityTuning.PassQueueWarningMinutes
                || _passWarnedDay.TryGetValue(point.Id, out var warned) && warned == day)
            {
                return;
            }

            _passWarnedDay[point.Id] = day;
            Raise(PassQueueWarning(point, line.Visitors.Count, waitMinutes, now));
        }

        /// <summary>The warning's title.</summary>
        public const string PassQueueTitle = "Long queue for lift passes";

        private Views.Notification PassQueueWarning(in SalesPoint point, int waiting, double waitMinutes, long now)
        {
            var where = point.IsWindow ? "the ticket window of " + point.Name : point.Name;
            var text = $"{waiting} visitors wait about {Math.Round(waitMinutes)} minutes to buy a lift pass at {where}.";
            if (point.IsWindow)
            {
                text += " Build a lift pass office nearby.";
            }

            return new Views.Notification(NextNotificationId(), Views.NotificationSeverity.Warning, PassQueueTitle, text, now, point.Entrance);
        }

        /// <summary>Counts a bought combination under its pass types, today and this season (design §5).</summary>
        private void CountPasses(int[] passes, long now)
        {
            PassCounts.StartDay(DayOf(now), SeasonDemand.SeasonYearOf(Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(now).Date));
            PassCounts.AddCombination(passes);
        }

        private void ResetPasses()
        {
            PassCounts.Clear();
            ResetSeasonPasses();
            _passLines.Clear();
            _passFigures.Clear();
            _passWarnedDay.Clear();
            _passDay = -1;
            _salesNetwork = null;
            _salesAmenitySignature = -1;
            _salesPoints.Clear();
        }
    }
}

namespace Mogul.Simulation.Visitors
{
    public sealed partial class VisitorSystem
    {
        /// <summary>After the rental: a pass if needed (sales points only), otherwise a locker, then a lesson.</summary>
        private bool TryWalkToPassOrAfter(IVisitorWorld world, Visitor v, long now) =>
            SellsAtSalesPoints(world) && TryWalkToSalesPoint(world, v, now) || TryAfterPass(world, v, now);
    }
}
