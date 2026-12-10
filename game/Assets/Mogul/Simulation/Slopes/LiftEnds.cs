using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// Where riders leave a lift at the top and join it at the bottom (design §4), for connecting slope zones:
    /// the exit lies just past the top station, the entrance (the queue) just behind the base station.
    /// </summary>
    public readonly struct LiftEnds
    {
        /// <summary>Distance from the top station's line end to the exit point (m).</summary>
        public const float ExitBeyondTop = 8f;

        /// <summary>Distance from the base station's line end back to the queue entrance (m).</summary>
        public const float EntranceBehindBase = 10f;

        public LiftEnds(int liftId, string name, float2 exit, float2 entrance)
        {
            LiftId = liftId;
            Name = name;
            Exit = exit;
            Entrance = entrance;
        }

        public int LiftId { get; }

        /// <summary>The lift's player-facing name, e.g. "T-bar 1".</summary>
        public string Name { get; }

        /// <summary>Map point of the top-station exit.</summary>
        public float2 Exit { get; }

        /// <summary>Map point of the base-station entrance (queue).</summary>
        public float2 Entrance { get; }

        /// <summary>The ends of a line from its base to its top point.</summary>
        public static LiftEnds FromLine(int liftId, string name, float2 baseGround, float2 topGround)
        {
            var frame = new LineFrame(baseGround, topGround);
            return new LiftEnds(liftId, name, topGround + frame.Forward * ExitBeyondTop, baseGround - frame.Forward * EntranceBehindBase);
        }

        /// <summary>The ends of every built lift, in build order per type, named by type and number ("T-bar 2").</summary>
        public static List<LiftEnds> Of(LiftRegistry lifts)
        {
            var result = new List<LiftEnds>();
            var counts = new Dictionary<string, int>();
            foreach (var tow in lifts.TowLifts)
            {
                var name = lifts.NameOf(tow.Id) ?? NextName(counts, tow.Type.DisplayName);
                result.Add(FromLine(tow.Id, name, tow.Plan.Request.Base, tow.Plan.Request.Top));
            }

            foreach (var chair in lifts.ChairLifts)
            {
                result.Add(FromLine(chair.Id, lifts.NameOf(chair.Id) ?? NextName(counts, chair.Type.DisplayName), chair.Line.BaseGround, chair.Line.TopGround));
            }

            foreach (var lift in lifts.DetachableLifts)
            {
                result.Add(FromLine(lift.Id, lifts.NameOf(lift.Id) ?? NextName(counts, lift.Type.DisplayName), lift.Line.BaseGround, lift.Line.TopGround));
            }

            // A gondola is joined and left at every station, both ways (gondola design §6): the line's ends, the ends
            // the other way round (in at the top, out at the base) and the mid-station.
            foreach (var gondola in lifts.GondolaLifts)
            {
                var name = lifts.NameOf(gondola.Id) ?? NextName(counts, gondola.Type.DisplayName);
                var line = gondola.Line;
                var top = Mogul.Simulation.Lifts.Gondola.GondolaLegs.StationPoint(line, line.StationCount - 1);
                var bottom = Mogul.Simulation.Lifts.Gondola.GondolaLegs.StationPoint(line, 0);
                result.Add(new LiftEnds(gondola.Id, name, top, bottom));
                result.Add(new LiftEnds(gondola.Id, name, bottom, top));
                if (line.HasMidStation)
                {
                    var mid = Mogul.Simulation.Lifts.Gondola.GondolaLegs.StationPoint(line, 1);
                    result.Add(new LiftEnds(gondola.Id, name, mid, mid));
                }
            }

            // A cable car is joined behind its base station and left beyond its top station (up only).
            foreach (var car in lifts.CableCars)
            {
                result.Add(new LiftEnds(car.Id, lifts.NameOf(car.Id) ?? NextName(counts, car.Type.DisplayName), car.Line.Exit, car.Line.Entrance));
            }

            return result;
        }

        private static string NextName(Dictionary<string, int> counts, string typeName)
        {
            counts.TryGetValue(typeName, out var n);
            counts[typeName] = ++n;
            return typeName + " " + n;
        }
    }
}
