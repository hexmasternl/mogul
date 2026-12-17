using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// A groomer as the planner sees it (design §4): who it is, what it can groom, where it starts and from when, and
    /// by when it must be back home. A later change (game-play-mechanic-pool) only lets groomers with a driver take
    /// part and may delay <see cref="ReadyAtSeconds"/> or bring <see cref="HomeBySeconds"/> forward for a driver's ride.
    /// </summary>
    public readonly struct GroomerSlot
    {
        public GroomerSlot(int garageId, int index, GroomerKind kind, float2 home, double readyAtSeconds, double homeBySeconds)
        {
            GarageId = garageId;
            Index = index;
            Kind = kind;
            Home = home;
            ReadyAtSeconds = readyAtSeconds;
            HomeBySeconds = homeBySeconds;
        }

        /// <summary>A groomer that is ready at its garage at the run's start and must be back by its end.</summary>
        public static GroomerSlot From(Groomer groomer, double startSeconds, double endSeconds) =>
            new GroomerSlot(groomer.GarageId, groomer.Index, groomer.Kind, groomer.Home, startSeconds, endSeconds);

        public int GarageId { get; }

        public int Index { get; }

        public GroomerKind Kind { get; }

        public float2 Home { get; }

        /// <summary>Game seconds from which it can leave its garage.</summary>
        public double ReadyAtSeconds { get; }

        /// <summary>Game seconds by which it must be back at its garage.</summary>
        public double HomeBySeconds { get; }
    }

    /// <summary>One slope in a groomer's route: the drive to its start zone and the grooming from start to end zone.</summary>
    public readonly struct GroomingLeg
    {
        /// <param name="lane">Its lane, 0 to <paramref name="laneCount"/> - 1, when the slope is shared (game-play-grooming-order design D2).</param>
        /// <param name="laneCount">How many groomers share the slope; 1 when it grooms the slope alone.</param>
        public GroomingLeg(int slopeId, double departSeconds, float2 from, double arriveSeconds, double groomEndSeconds, float2 start, float2 end,
            int lane = 0, int laneCount = 1)
        {
            Lane = laneCount > 1 ? lane : 0;
            LaneCount = laneCount > 1 ? laneCount : 1;
            SlopeId = slopeId;
            DepartSeconds = departSeconds;
            From = from;
            ArriveSeconds = arriveSeconds;
            GroomEndSeconds = groomEndSeconds;
            Start = start;
            End = end;
        }

        public int SlopeId { get; }

        /// <summary>When it leaves <see cref="From"/> for the slope's start zone.</summary>
        public double DepartSeconds { get; }

        public float2 From { get; }

        /// <summary>When it reaches the start zone and starts grooming.</summary>
        public double ArriveSeconds { get; }

        /// <summary>When it finishes at the end zone: the slope counts as groomed from then (from its last lane's end when shared).</summary>
        public double GroomEndSeconds { get; }

        public float2 Start { get; }

        public float2 End { get; }

        /// <summary>Its lane across the slope's width (0 when alone).</summary>
        public int Lane { get; }

        /// <summary>How many groomers share the slope, each in its own lane (1 when alone).</summary>
        public int LaneCount { get; }

        /// <summary>Whether it shares the slope with other groomers.</summary>
        public bool Shared => LaneCount > 1;
    }

    /// <summary>The planned night of one groomer: its slopes in order and the drive back home.</summary>
    public sealed class GroomerRoute
    {
        public GroomerRoute(GroomerSlot groomer)
        {
            Groomer = groomer;
            ReturnStartSeconds = groomer.ReadyAtSeconds;
            HomeAtSeconds = groomer.ReadyAtSeconds;
        }

        public GroomerSlot Groomer { get; }

        public int GarageId => Groomer.GarageId;

        public int Index => Groomer.Index;

        public List<GroomingLeg> Legs { get; } = new List<GroomingLeg>();

        /// <summary>When it leaves its last slope's end zone for home (its ready time when it grooms nothing).</summary>
        public double ReturnStartSeconds { get; internal set; }

        /// <summary>When it is back at its garage.</summary>
        public double HomeAtSeconds { get; internal set; }

        /// <summary>Where it is when it is free for the next slope.</summary>
        internal float2 Position { get; set; }

        /// <summary>From when it is free for the next slope.</summary>
        internal double FreeAtSeconds { get; set; }

        /// <summary>What the groomer does at <paramref name="seconds"/> and on which slope (0 when none).</summary>
        public GroomerActivity ActivityAt(double seconds, out int slopeId)
        {
            slopeId = 0;
            foreach (var leg in Legs)
            {
                if (seconds < leg.DepartSeconds)
                {
                    break;
                }

                if (seconds < leg.ArriveSeconds)
                {
                    slopeId = leg.SlopeId;
                    return GroomerActivity.Driving;
                }

                if (seconds < leg.GroomEndSeconds)
                {
                    slopeId = leg.SlopeId;
                    return GroomerActivity.Grooming;
                }
            }

            return Legs.Count > 0 && seconds >= ReturnStartSeconds && seconds < HomeAtSeconds ? GroomerActivity.Returning : GroomerActivity.AtGarage;
        }
    }

    /// <summary>The grooming run of one night (design §4): every groomer's route and the slopes that did not fit.</summary>
    public sealed class NightGroomingRun
    {
        public NightGroomingRun(long nightDay, long startSeconds, long endSeconds)
        {
            NightDay = nightDay;
            StartSeconds = startSeconds;
            EndSeconds = endSeconds;
        }

        /// <summary>The night's date (the day at 19:00): what a slope's last groomed date becomes.</summary>
        public long NightDay { get; }

        /// <summary>19:00 and the next 08:00, in game seconds.</summary>
        public long StartSeconds { get; }

        public long EndSeconds { get; }

        /// <summary>One route per groomer that took part, in garage id then index order.</summary>
        public List<GroomerRoute> Routes { get; } = new List<GroomerRoute>();

        /// <summary>Candidates no groomer could fit in, in candidate order.</summary>
        public List<int> SkippedSlopeIds { get; } = new List<int>();

        /// <summary>The route of groomer <paramref name="index"/> of garage <paramref name="garageId"/>; null when it did not take part.</summary>
        public GroomerRoute RouteOf(int garageId, int index) => Routes.Find(r => r.GarageId == garageId && r.Index == index);

        /// <summary>
        /// When slope <paramref name="slopeId"/>'s grooming ends in this run: the end of its last lane when shared
        /// (game-play-grooming-order design D2); negative infinity when it is not in the run.
        /// </summary>
        public double GroomEndOf(int slopeId)
        {
            var end = double.NegativeInfinity;
            foreach (var r in Routes)
            {
                foreach (var leg in r.Legs)
                {
                    if (leg.SlopeId == slopeId && leg.GroomEndSeconds > end)
                    {
                        end = leg.GroomEndSeconds;
                    }
                }
            }

            return end;
        }

        /// <summary>Whether slope <paramref name="slopeId"/> is groomed in this run.</summary>
        public bool Grooms(int slopeId)
        {
            foreach (var r in Routes)
            {
                foreach (var leg in r.Legs)
                {
                    if (leg.SlopeId == slopeId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Plans the night grooming run at 19:00 (game-play-piste-grooming design §4): candidates in order (oldest last
    /// groomed moment, lower id), each to the able groomer that finishes it earliest and still gets home
    /// in time, else to the smallest team of able groomers sharing it in lanes (game-play-grooming-order design D2);
    /// straight-line drives at 15 km/h; slopes that fit nobody are skipped and the next ones still tried.
    /// Pure: the same inputs give the same run.
    /// </summary>
    public static class NightGroomingPlanner
    {
        /// <summary>Travel speed in metres per game second.</summary>
        public const double TravelMetresPerSecond = GroomingRules.TravelKmPerHour * 1000.0 / 3600.0;

        /// <param name="candidates">The slopes with grooming on, in any order (sorted here).</param>
        /// <param name="groomers">The groomers taking part (sorted here by garage id, then index).</param>
        /// <param name="speedMultiplier">The groomer speed effect (1.25 with grooming basics).</param>
        public static NightGroomingRun Plan(long nightDay, long startSeconds, long endSeconds, IEnumerable<GroomingCandidate> candidates,
            IEnumerable<GroomerSlot> groomers, double speedMultiplier = 1.0)
        {
            var run = new NightGroomingRun(nightDay, startSeconds, endSeconds);
            var slots = new List<GroomerSlot>(groomers ?? Array.Empty<GroomerSlot>());
            slots.Sort((a, b) => a.GarageId != b.GarageId ? a.GarageId.CompareTo(b.GarageId) : a.Index.CompareTo(b.Index));
            foreach (var slot in slots)
            {
                run.Routes.Add(new GroomerRoute(slot) { Position = slot.Home, FreeAtSeconds = slot.ReadyAtSeconds });
            }

            var ordered = new List<GroomingCandidate>(candidates ?? Array.Empty<GroomingCandidate>());
            ordered.Sort(GroomingCandidate.Compare);
            foreach (var c in ordered)
            {
                GroomerRoute best = null;
                double bestArrive = 0, bestFinish = double.MaxValue;
                foreach (var route in run.Routes)
                {
                    var g = route.Groomer;
                    if (!GroomerKinds.CanGroom(g.Kind, c.Colour))
                    {
                        continue;
                    }

                    var arrive = route.FreeAtSeconds + Drive(route.Position, c.Start);
                    var finish = arrive + GroomingSeconds(c.AreaHectares, g.Kind, speedMultiplier);
                    var home = finish + Drive(c.End, g.Home);
                    if (home <= g.HomeBySeconds && finish < bestFinish)
                    {
                        best = route;
                        bestArrive = arrive;
                        bestFinish = finish;
                    }
                }

                if (best != null)
                {
                    best.Legs.Add(new GroomingLeg(c.SlopeId, best.FreeAtSeconds, best.Position, bestArrive, bestFinish, c.Start, c.End));
                    best.Position = c.End;
                    best.FreeAtSeconds = bestFinish;
                }
                else if (!PlanTeam(run, c, speedMultiplier))
                {
                    run.SkippedSlopeIds.Add(c.SlopeId);
                }
            }

            foreach (var route in run.Routes)
            {
                route.ReturnStartSeconds = route.FreeAtSeconds;
                route.HomeAtSeconds = route.FreeAtSeconds + Drive(route.Position, route.Groomer.Home);
            }

            return run;
        }

        /// <summary>
        /// A slope no single groomer fits (game-play-grooming-order design D2): the able groomers in order of earliest
        /// arrival at its start (then garage id, index); the smallest team of the first k (k ≥ 2) in which each grooms
        /// an equal share of the area in its own lane and still gets home in time grooms it. False when no team fits.
        /// </summary>
        private static bool PlanTeam(NightGroomingRun run, GroomingCandidate c, double speedMultiplier)
        {
            var able = new List<(GroomerRoute Route, double Arrive)>();
            foreach (var route in run.Routes)
            {
                if (GroomerKinds.CanGroom(route.Groomer.Kind, c.Colour))
                {
                    able.Add((route, route.FreeAtSeconds + Drive(route.Position, c.Start)));
                }
            }

            able.Sort((a, b) =>
            {
                var o = a.Arrive.CompareTo(b.Arrive);
                if (o == 0)
                {
                    o = a.Route.GarageId.CompareTo(b.Route.GarageId);
                }

                return o != 0 ? o : a.Route.Index.CompareTo(b.Route.Index);
            });

            for (var k = 2; k <= able.Count; k++)
            {
                var share = c.AreaHectares / k;
                var fits = true;
                for (var i = 0; i < k && fits; i++)
                {
                    var g = able[i].Route.Groomer;
                    var finish = able[i].Arrive + GroomingSeconds(share, g.Kind, speedMultiplier);
                    fits = finish + Drive(c.End, g.Home) <= g.HomeBySeconds;
                }

                if (!fits)
                {
                    continue;
                }

                for (var i = 0; i < k; i++)
                {
                    var (route, arrive) = able[i];
                    var finish = arrive + GroomingSeconds(share, route.Groomer.Kind, speedMultiplier);
                    route.Legs.Add(new GroomingLeg(c.SlopeId, route.FreeAtSeconds, route.Position, arrive, finish, c.Start, c.End, i, k));
                    route.Position = c.End;
                    route.FreeAtSeconds = finish;
                }

                return true;
            }

            return false;
        }

        /// <summary>Game seconds to drive straight from <paramref name="a"/> to <paramref name="b"/> at 15 km/h.</summary>
        public static double Drive(float2 a, float2 b) => math.distance(a, b) / TravelMetresPerSecond;

        /// <summary>Game seconds a groomer of <paramref name="kind"/> needs for <paramref name="hectares"/>.</summary>
        public static double GroomingSeconds(double hectares, GroomerKind kind, double speedMultiplier) =>
            hectares / (GroomerKinds.HectaresPerHour(kind) * speedMultiplier) * 3600.0;
    }
}
