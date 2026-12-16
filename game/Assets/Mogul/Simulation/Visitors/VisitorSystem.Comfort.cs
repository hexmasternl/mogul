using System;
using System.Collections.Generic;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>A place a visitor can use as a toilet: a toilet block (6 places) or a food and drink venue (4 places).</summary>
    public readonly struct ToiletPlace
    {
        public ToiletPlace(StructureRef id, float2 position, int places)
        {
            Id = id;
            Position = position;
            Places = places;
        }

        public StructureRef Id { get; }

        public float2 Position { get; }

        public int Places { get; }
    }

    /// <summary>The comfort need and toilet visits (visitor-comfort spec, game-play-guest-amenities design §5).</summary>
    public sealed partial class VisitorSystem
    {
        private const byte ToToilet = 9;

        private readonly SortedDictionary<StructureRef, List<int>> _toiletLines = new SortedDictionary<StructureRef, List<int>>();
        private readonly SortedDictionary<int, int> _toiletVisitsToday = new SortedDictionary<int, int>();
        private long _toiletDay = -1;

        /// <summary>The toilet lines by toilet (block or venue), front first.</summary>
        public IReadOnlyDictionary<StructureRef, List<int>> ToiletLines => _toiletLines;

        /// <summary>Visits today per toilet block id (reset at day change).</summary>
        public IReadOnlyDictionary<int, int> ToiletVisitsToday => _toiletVisitsToday;

        /// <summary>Raised when a visitor ends their ski day at comfort 0 (visitor id).</summary>
        public event Action<int> ComfortRanOut;

        /// <summary>
        /// The visitor's comfort drop per game hour: 9–15, drawn once from the appearance seed (not from the agent stream,
        /// so worlds without toilets decide exactly as before).
        /// </summary>
        public static float ComfortRateOf(Visitor v)
        {
            if (v.ComfortDropPerHour <= 0f)
            {
                var h = math.hash(new uint2((uint)v.AppearanceSeed, (uint)(v.AppearanceSeed >> 32) ^ 0x9E3779B9u));
                v.ComfortDropPerHour = AmenityTuning.ComfortDropMin + (AmenityTuning.ComfortDropMax - AmenityTuning.ComfortDropMin) * (h / (float)uint.MaxValue);
            }

            return v.ComfortDropPerHour;
        }

        /// <summary>Whether <paramref name="v"/> is out (comfort falls): not at home, not in a venue, shop or toilet.</summary>
        private static bool OutForComfort(Visitor v) => v.State switch
        {
            VisitorState.Expected or VisitorState.InAccommodation or VisitorState.Leaving => false,
            VisitorState.InVenue => v.SalesPhase == 2 || v.ToiletPhase == 2,
            _ => v.ToiletPhase != 3,
        };

        /// <summary>Whether the visitor ended today's ski day early.</summary>
        private static bool DayEnded(Visitor v, long day) => v.DayEndedDay == day;

        /// <summary>Comfort falls while out during the ski day; at 0 the ski day ends unless a toilet is on the way.</summary>
        private void StepComfort(IVisitorWorld world, long before, long now)
        {
            var day = DayOf(now);
            if (_toiletDay != day)
            {
                _toiletDay = day;
                _toiletVisitsToday.Clear();
            }

            StepToilets(world, now);
            if (HourOf(before) >= Tuning.LiftHours.CloseHour || HourOf(now) < Tuning.LiftHours.OpenHour - 2)
            {
                return;
            }

            var hours = (now - before) / 3600.0;
            foreach (var v in Registry.All)
            {
                if (!OutForComfort(v))
                {
                    continue;
                }

                v.Comfort = (float)Math.Max(0.0, v.Comfort - ComfortRateOf(v) * hours);
                if (v.Comfort <= 0f && v.ToiletPhase == 0 && !DayEnded(v, day))
                {
                    v.DayEndedDay = day;
                    OnComfortRanOut(v, now);
                    EndDay(v, now); // leaving early: today's day rating is the mood now
                    ComfortRanOut?.Invoke(v.Id);
                }
            }
        }

        /// <summary>The toilets of <paramref name="world"/>: toilet blocks, then food and drink venues.</summary>
        private static List<ToiletPlace> Toilets(IVisitorWorld world)
        {
            var list = new List<ToiletPlace>();
            var amenities = (world as IAmenityWorld)?.Amenities;
            if (amenities != null)
            {
                foreach (var a in amenities)
                {
                    if (a.Kind == AmenityKind.Toilets)
                    {
                        list.Add(new ToiletPlace(a.Structure, a.Entrance, a.Capacity));
                    }
                }
            }

            foreach (var venue in world.Venues)
            {
                list.Add(new ToiletPlace(new StructureRef(StructureKind.Venue, venue.Id), venue.Position, AmenityTuning.VenueToiletPlaces));
            }

            return list;
        }

        /// <summary>At a lift top or slope end below 35: walks to the nearest toilet within 300 m, if any.</summary>
        private bool TryWalkToToilet(IVisitorWorld world, Visitor v, NetworkNode node)
        {
            if (v.Comfort >= AmenityTuning.ComfortToiletThreshold || v.ToiletPhase != 0 || world == null
                || node.Kind is not (NetworkNodeKind.LiftExit or NetworkNodeKind.Zone))
            {
                return false;
            }

            var best = -1;
            var bestD = AmenityTuning.CoverageRadiusM + 1e-3f;
            var toilets = Toilets(world);
            for (var i = 0; i < toilets.Count; i++)
            {
                var d = math.distance(node.Position, toilets[i].Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            if (best < 0)
            {
                return false;
            }

            v.ToiletAt = toilets[best].Id;
            v.ToiletPhase = 1;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToToilet;
            v.WalkTarget = toilets[best].Position;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            return true;
        }

        private void ArriveAtToilet(Visitor v, double t)
        {
            if (!_toiletLines.TryGetValue(v.ToiletAt, out var line))
            {
                _toiletLines[v.ToiletAt] = line = new List<int>();
            }

            line.Add(v.Id);
            v.State = VisitorState.InVenue;
            v.ToiletPhase = 2;
            v.ToiletSince = t;
        }

        /// <summary>How many visitors are inside <paramref name="toilet"/>.</summary>
        public int InToilet(StructureRef toilet)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                if (v.ToiletPhase == 3 && v.ToiletAt.Equals(toilet))
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Lets the front of each line in while places are free, lets visitors out and sends long waiters on.</summary>
        private void StepToilets(IVisitorWorld world, long now)
        {
            List<ToiletPlace> toilets = null;
            foreach (var v in Registry.All)
            {
                if (v.ToiletPhase == 3 && now >= v.WaitUntil)
                {
                    v.Comfort = 100f;
                    if (v.ToiletAt.Kind == StructureKind.Amenity)
                    {
                        _toiletVisitsToday.TryGetValue(v.ToiletAt.Id, out var n);
                        _toiletVisitsToday[v.ToiletAt.Id] = n + 1;
                    }

                    LeaveToilet(world, v, now);
                }
            }

            foreach (var pair in _toiletLines)
            {
                var line = pair.Value;
                line.RemoveAll(id => Registry.Find(id) is not { } x || x.ToiletPhase != 2 || !x.ToiletAt.Equals(pair.Key));
                if (line.Count == 0)
                {
                    continue;
                }

                toilets ??= Toilets(world);
                var place = toilets.Find(p => p.Id.Equals(pair.Key));
                if (place.Places <= 0)
                {
                    // The toilet is gone: its line moves on.
                    foreach (var id in line.ToArray())
                    {
                        LeaveToilet(world, Registry.Find(id), now);
                    }

                    line.Clear();
                    continue;
                }

                var inside = InToilet(pair.Key);
                while (line.Count > 0 && inside < place.Places)
                {
                    var v = Registry.Find(line[0]);
                    line.RemoveAt(0);
                    v.ToiletPhase = 3;
                    v.WaitUntil = now + ToiletMinutes(v, now) * 60.0;
                    v.Position = place.Position;
                    inside++;
                }

                for (var i = 0; i < line.Count; i++)
                {
                    Registry.Find(line[i]).Position = place.Position + new float2(0f, AmenityTuning.LineSpacing * (i + 1));
                }

                foreach (var id in line.ToArray())
                {
                    var v = Registry.Find(id);
                    if (now - v.ToiletSince >= AmenityTuning.ToiletWaitLimitSeconds)
                    {
                        line.Remove(id);
                        LeaveToilet(world, v, now);
                    }
                }
            }
        }

        /// <summary>3–5 minutes inside, seeded by visitor and time (not the agent stream).</summary>
        private static double ToiletMinutes(Visitor v, long now)
        {
            var h = math.hash(new uint2((uint)v.Id * 2654435761u, (uint)(now / 60)));
            return AmenityTuning.ToiletMinMinutes + (AmenityTuning.ToiletMaxMinutes - AmenityTuning.ToiletMinMinutes) * (h / (double)uint.MaxValue);
        }

        /// <summary>Back out: on from the nearest node (a lift base or slope start), or home when the day has ended.</summary>
        private void LeaveToilet(IVisitorWorld world, Visitor v, long now)
        {
            if (v == null)
            {
                return;
            }

            v.ToiletPhase = 0;
            v.WalkPurpose = 0;
            v.State = VisitorState.Walking;
            v.Edge = -1;
            v.Route.Clear();
            v.Node = NearestNode(v.Position);
            if (v.Comfort <= 0f && !DayEnded(v, DayOf(now)))
            {
                v.DayEndedDay = DayOf(now);
                OnComfortRanOut(v, now);
                EndDay(v, now); // leaving early: today's day rating is the mood now
                ComfortRanOut?.Invoke(v.Id);
            }

            Decide(world, v, now);
        }

        private void ResetComfort()
        {
            _toiletLines.Clear();
            _toiletVisitsToday.Clear();
            _toiletDay = -1;
        }
    }
}
