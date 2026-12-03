using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// A simple stand-in for the missing line solver (design §8), as the fixed-grip ChairLineDesigner: towers spread
    /// evenly between the terminals, raised a metre at a time (up to 25 m) until every chair seat outside the
    /// terminals clears the ground by <see cref="SeatClearance"/>, more towers when 25 m is not enough, and each head
    /// chosen to suit the bend of the cable over it. Used to lay out the sandbox lines.
    /// </summary>
    public static class DetachableLineDesigner
    {
        /// <summary>
        /// Seats are checked beyond this distance (horizontally) from either bullwheel: the 16 m terminal plus the
        /// graded approach in front of it, where the seat is still at loading height above the terminal platform.
        /// </summary>
        public const float TerminalZone = 30f;

        /// <summary>A chair seat stays at least this high above the ground outside the terminals.</summary>
        public const float SeatClearance = 1f;

        /// <summary>Distance from each wheel to its nearest tower (clear of the 16 m terminal).</summary>
        public const float EndTowerDistance = 32f;

        public const int StartHeight = 8;

        /// <summary>Terminal sites: the ground under a terminal (wheel to attach point) stays within this of the wheel's ground (m).</summary>
        public const float TerminalFlatness = 2.5f;

        /// <summary>Lowest seat clearance along both sides of a path outside the terminal zones (m), with where it is.</summary>
        public static (float Clearance, float Along) LowestSeat(DetachableCablePath path, HeightField terrain)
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
                if (along < TerminalZone || along > length - TerminalZone)
                {
                    continue;
                }

                var clearance = p.y - DetachableLiftCatalogue.GripToSeat - terrain.AltitudeAt(p.x, p.z);
                if (clearance < lowest.Item1)
                {
                    lowest = (clearance, along);
                }
            }

            return lowest;
        }

        /// <summary>Whether the ground under both terminals (wheel to attach point, ±gauge) stays close to the wheel's ground.</summary>
        public static bool TerminalsFlat(DetachableLiftLine line, HeightField terrain)
        {
            var frame = line.Frame;
            var length = line.HorizontalLength;
            var half = line.Type.Gauge * 0.5f + 1f;
            foreach (var (wheel, direction) in new[] { (0f, 1f), (length, -1f) })
            {
                var centre = frame.ToMap(new float2(0f, wheel));
                var ground = terrain.AltitudeAt(centre.x, centre.y);
                for (var d = -4f; d <= DetachableTrack.TerminalLength; d += 2f)
                {
                    foreach (var x in new[] { -half, 0f, half })
                    {
                        var p = frame.ToMap(new float2(x, wheel + direction * d));
                        if (math.abs(terrain.AltitudeAt(p.x, p.y) - ground) > TerminalFlatness)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Designs a line from <paramref name="baseGround"/> to <paramref name="topGround"/>, or returns null when no
        /// tower layout up to <paramref name="maxTowers"/> clears the ground or a span is steeper or longer than allowed.
        /// </summary>
        public static DetachableLiftLine Design(string typeId, float2 baseGround, float2 topGround, HeightField terrain, float targetSpan = 220f, int maxTowers = 40)
        {
            var length = math.distance(baseGround, topGround);
            if (length < 2f * EndTowerDistance + 10f)
            {
                return null;
            }

            var inner = math.max(0, (int)math.ceil((length - 2f * EndTowerDistance) / math.min(targetSpan, DetachableLiftCatalogue.MaxSpan)));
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
                if (line == null || !SpansAllowed(path))
                {
                    continue;
                }

                var towers = new ChairTower[count];
                for (var i = 0; i < count; i++)
                {
                    var bend = CableLiftLine.Bend(path.Supports, i + DetachableCablePath.FirstTower, DetachableCablePath.SagFraction);
                    towers[i] = new ChairTower(positions[i], heights[i], bend > 0f ? ChairTowerHead.Compression : ChairTowerHead.Support);
                }

                return new DetachableLiftLine(typeId, baseGround, topGround, towers);
            }

            return null;
        }

        private static DetachableLiftLine Raise(string typeId, float2 baseGround, float2 topGround, float[] positions, int[] heights, HeightField terrain, out DetachableCablePath path)
        {
            while (true)
            {
                var towers = new ChairTower[positions.Length];
                for (var i = 0; i < towers.Length; i++)
                {
                    towers[i] = new ChairTower(positions[i], heights[i]);
                }

                var line = new DetachableLiftLine(typeId, baseGround, topGround, towers);
                path = DetachableCablePath.Build(line, terrain);
                var (clearance, along) = LowestSeat(path, terrain);
                if (clearance >= SeatClearance + 0.05f)
                {
                    return line;
                }

                var raised = false;
                var after = 0;
                while (after < positions.Length && positions[after] < along)
                {
                    after++;
                }

                foreach (var k in new[] { after - 1, after })
                {
                    if (k >= 0 && k < positions.Length && heights[k] < DetachableLiftCatalogue.MaxTowerHeight)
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

        private static bool SpansAllowed(DetachableCablePath path)
        {
            var supports = path.Supports;
            var max = math.tan(math.radians(DetachableLiftCatalogue.MaxGradientDeg));
            for (var i = 1; i < supports.Count; i++)
            {
                var span = supports[i].Along - supports[i - 1].Along;
                if (span > DetachableLiftCatalogue.MaxSpan || math.abs(supports[i].Altitude - supports[i - 1].Altitude) > max * span)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The towers of a line whose head is a compression head.</summary>
        public static int CompressionTowers(DetachableLiftLine line)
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
    }
}
