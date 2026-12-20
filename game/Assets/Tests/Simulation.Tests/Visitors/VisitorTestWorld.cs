using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>A fake slope source for the network and agent tests (design §2: tests use a fake source).</summary>
    public sealed class FakeSlopes : ISlopeSource
    {
        private readonly List<SourceZone> _zones = new List<SourceZone>();
        private readonly List<SourceSlope> _slopes = new List<SourceSlope>();

        public IReadOnlyList<SourceZone> Zones => _zones;

        public IReadOnlyList<SourceSlope> Slopes => _slopes;

        /// <summary>The slope's own colour: a fake slope is one colour along its whole run.</summary>
        public PisteColour RunColourBelow(int slopeId, float runDistance)
        {
            var slope = _slopes.Find(s => s.Id == slopeId);
            return slope != null ? slope.Colour : PisteColour.Green;
        }

        public FakeSlopes Zone(int id, float x, float z, float diameter = 60f)
        {
            _zones.Add(new SourceZone(id, new float2(x, z), diameter * 0.5f));
            return this;
        }

        public FakeSlopes Slope(int id, PisteColour colour, int from, int to)
        {
            var a = _zones.Find(z => z.Id == from).Centre;
            var b = _zones.Find(z => z.Id == to).Centre;
            var line = new List<float2>();
            for (var i = 0; i <= 10; i++)
            {
                line.Add(math.lerp(a, b, i / 10f));
            }

            _slopes.Add(new SourceSlope(id, colour, from, to, line, 15f));
            return this;
        }

        /// <summary>A slope from zone <paramref name="from"/> through <paramref name="bend"/> to zone <paramref name="to"/>.</summary>
        public FakeSlopes SlopeVia(int id, PisteColour colour, int from, int to, float2 bend)
        {
            var a = _zones.Find(z => z.Id == from).Centre;
            var b = _zones.Find(z => z.Id == to).Centre;
            var line = new List<float2>();
            for (var i = 0; i <= 10; i++)
            {
                line.Add(math.lerp(a, bend, i / 10f));
            }

            for (var i = 1; i <= 10; i++)
            {
                line.Add(math.lerp(bend, b, i / 10f));
            }

            _slopes.Add(new SourceSlope(id, colour, from, to, line, 15f));
            return this;
        }

        /// <summary>A junction zone on slope <paramref name="hostSlopeId"/>, <paramref name="hostDistance"/> m along its run (game-play-slope-merging).</summary>
        public FakeSlopes Junction(int id, float x, float z, int hostSlopeId, float hostDistance, PisteColour wayOn, float diameter = 40f)
        {
            _zones.Add(new SourceZone(id, new float2(x, z), diameter * 0.5f, hostSlopeId, hostDistance, wayOn));
            return this;
        }
    }

    /// <summary>Small worlds: the valley is z &lt; 500; lifts climb north.</summary>
    public static class VisitorTestWorld
    {
        public static bool InValley(float2 p) => p.y < 500f;

        /// <summary>A lift from (x, z0) to (x, z1): entrance 10 m behind the base, exit 8 m past the top.</summary>
        public static NetworkLift Lift(int id, float x, float z0, float z1, float capacity = 900f) =>
            new NetworkLift(id, "Lift " + id, new float2(x, z0 - 10f), new float2(x, z1 + 8f), capacity, 3f);

        /// <summary>One lift (id 1) from z 300 to 900 at x 1000, a top zone over its exit and a bottom zone over its entrance.</summary>
        public static FakeSlopes LoopZones(float x = 1000f) => new FakeSlopes().Zone(1, x, 908f).Zone(2, x, 290f);

        public static ResortNetwork Loop(PisteColour colour = PisteColour.Blue, params NetworkPlace[] places) =>
            ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) }, LoopZones().Slope(1, colour, 1, 2), places, InValley);

        public static NetworkPlace Hotel(int id, float x, float z) => new NetworkPlace(NetworkPlaceKind.Hotel, id, new float2(x, z), "Hotel " + id);

        public static NetworkPlace Lot(int id, float x, float z) => new NetworkPlace(NetworkPlaceKind.ParkingLot, id, new float2(x, z), "Lot " + id);
    }
}
