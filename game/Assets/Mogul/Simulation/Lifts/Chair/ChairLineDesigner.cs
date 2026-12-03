using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>
    /// A simple stand-in for the missing chairlift line solver (chair design §8): towers spread evenly between the
    /// stations, raised a metre at a time until every chair seat outside the stations clears the ground by
    /// <see cref="SeatClearance"/>, more towers when 20 m is not enough, and each head chosen to suit the bend of
    /// the cable over it. Used to lay out the sandbox lines; the player's build tool comes in a later change.
    /// </summary>
    public static class ChairLineDesigner
    {
        /// <summary>Seats are checked this far (horizontally) from either bullwheel and beyond; closer is the station.</summary>
        public const float StationZone = 20f;

        /// <summary>A chair seat (its sitting points) stays at least this high above the ground outside the stations.</summary>
        public const float SeatClearance = 1f;

        /// <summary>Distance from each station to its nearest tower.</summary>
        public const float EndTowerDistance = 40f;

        public const int StartHeight = 8;

        /// <summary>Lowest seat clearance along both sides of a path outside the station zones (m), with where it is.</summary>
        public static (float Clearance, float Along) LowestSeat(ChairCablePath path, HeightField terrain)
        {
            var loop = path.Loop;
            var frame = path.Line.Frame;
            var length = path.Line.HorizontalLength;
            var lowest = (float.MaxValue, 0f);
            for (var i = 0; i < loop.SampleCount; i++)
            {
                var side = loop.SideAt(loop.ArcLengthAt(i));
                if (side != CableSide.Up && side != CableSide.Down)
                {
                    continue;
                }

                var p = loop.SampleAt(i);
                var along = frame.ToLocal(p.xz).y;
                if (along < StationZone || along > length - StationZone)
                {
                    continue;
                }

                var clearance = p.y - ChairLiftCatalogue.GripToSeat - terrain.AltitudeAt(p.x, p.z);
                if (clearance < lowest.Item1)
                {
                    lowest = (clearance, along);
                }
            }

            return lowest;
        }

        /// <summary>
        /// Designs a line from <paramref name="baseGround"/> to <paramref name="topGround"/>, or returns null when no
        /// tower layout up to <paramref name="maxTowers"/> clears the ground or a span is steeper than the type allows.
        /// </summary>
        public static ChairLiftLine Design(string typeId, float2 baseGround, float2 topGround, HeightField terrain, float targetSpan = 150f, int maxTowers = 40)
        {
            var type = ChairLiftCatalogue.Get(typeId);
            var length = math.distance(baseGround, topGround);
            if (length < 2f * EndTowerDistance + 10f)
            {
                return null;
            }

            var inner = math.max(0, (int)math.ceil((length - 2f * EndTowerDistance) / math.min(targetSpan, type.MaxSpan)));
            for (var count = inner + 1; count <= maxTowers; count++)
            {
                var positions = new float[count];
                for (var i = 0; i < count; i++)
                {
                    positions[i] = count == 1 ? length * 0.5f : EndTowerDistance + (length - 2f * EndTowerDistance) * i / (count - 1);
                }

                var heights = new int[count];
                for (var i = 0; i < count; i++)
                {
                    heights[i] = StartHeight;
                }

                var line = Raise(typeId, baseGround, topGround, positions, heights, terrain, out var path);
                if (line == null || !SpansAllowed(path, type))
                {
                    continue;
                }

                // Heads to suit the bend: compression where the cable bends upward over the tower.
                var towers = new ChairTower[count];
                for (var i = 0; i < count; i++)
                {
                    var bend = ChairCablePath.Bend(path.Supports, i + 1);
                    towers[i] = new ChairTower(positions[i], heights[i], bend > 0f ? ChairTowerHead.Compression : ChairTowerHead.Support);
                }

                return new ChairLiftLine(typeId, baseGround, topGround, towers);
            }

            return null;
        }

        /// <summary>Raises the towers either side of the lowest seat until all seats clear; null when a tower would pass 20 m.</summary>
        private static ChairLiftLine Raise(string typeId, float2 baseGround, float2 topGround, float[] positions, int[] heights, HeightField terrain, out ChairCablePath path)
        {
            while (true)
            {
                var towers = new ChairTower[positions.Length];
                for (var i = 0; i < towers.Length; i++)
                {
                    towers[i] = new ChairTower(positions[i], heights[i]);
                }

                var line = new ChairLiftLine(typeId, baseGround, topGround, towers);
                path = ChairCablePath.Build(line, terrain);
                var (clearance, along) = LowestSeat(path, terrain);
                if (clearance >= SeatClearance + 0.05f)
                {
                    return line;
                }

                // The supports either side of the low seat; stations cannot be raised.
                var raised = false;
                var after = 0;
                while (after < positions.Length && positions[after] < along)
                {
                    after++;
                }

                foreach (var k in new[] { after - 1, after })
                {
                    if (k >= 0 && k < positions.Length && heights[k] < ChairTower.MaxHeight)
                    {
                        heights[k]++;
                        raised = true;
                    }
                }

                if (!raised)
                {
                    return null;
                }
            }
        }

        private static bool SpansAllowed(ChairCablePath path, ChairLiftType type)
        {
            var supports = path.Supports;
            var max = math.tan(math.radians(type.MaxGradientDeg));
            for (var i = 1; i < supports.Count; i++)
            {
                var span = supports[i].Along - supports[i - 1].Along;
                if (span > type.MaxSpan || math.abs(supports[i].Altitude - supports[i - 1].Altitude) > max * span)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The towers of a designed line whose head is a compression head.</summary>
        public static int CompressionTowers(ChairLiftLine line)
        {
            var n = 0;
            foreach (var tower in line.Towers)
            {
                if (tower.Head == ChairTowerHead.Compression)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Total tower height of a line (a rough cost to compare candidate lines).</summary>
        public static int TotalHeight(IReadOnlyList<ChairTower> towers)
        {
            var sum = 0;
            foreach (var tower in towers)
            {
                sum += tower.Height;
            }

            return sum;
        }
    }
}
