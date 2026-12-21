using System.Collections.Generic;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests
{
    /// <summary>A cable car line the session accepts, found on the base map for the play-mode tests.</summary>
    public readonly struct CableCarTestLine
    {
        public CableCarTestLine(float2 basePlatform, float2 topPlatform, CableCarLinePlan plan, float extraAt = float.NaN)
        {
            ExtraAt = extraAt;
            Base = basePlatform;
            Top = topPlatform;
            Plan = plan;
        }

        public float2 Base { get; }

        public float2 Top { get; }

        /// <summary>The line with the game's suggested towers.</summary>
        public CableCarLinePlan Plan { get; }

        /// <summary>Where an added tower may stand in the longest span with the line still valid (NaN when not asked for).</summary>
        public float ExtraAt { get; }

        public float2 Direction => math.normalize(Top - Base);

        public float HorizontalLength => math.distance(Base, Top);

        public float2 At(float along) => Base + Direction * along;
    }

    /// <summary>
    /// Searches the base map for a cable car line (cable car tasks 7.3 and 8.1): top candidates first (low ground,
    /// optionally high enough for the summit band), then a flat base 1,200–3,000 m downhill in 16 directions; the line
    /// must pass with the suggested towers and, when asked, with one tower added in the middle of the longest span.
    /// </summary>
    public static class CableCarSites
    {
        public static CableCarTestLine Find(GameSession session, CableCarType type, float minTopGround = 0f, bool roomForAnExtraTower = false,
            bool summit = false, int maxPlans = 800)
        {
            var terrain = session.TowTerrain;
            var size = terrain.Size;
            var plans = 0;
            var why = new Dictionary<string, int>();
            var tops = new List<(float2 At, float Ground)>();
            for (var z = 200f; z < size.y - 200f; z += 50f)
            {
                for (var x = 200f; x < size.x - 200f; x += 50f)
                {
                    var g = terrain.AltitudeAt(x, z);
                    if (g >= minTopGround && terrain.SteepnessAt(x, z, 16f) < 30f)
                    {
                        tops.Add((new float2(x, z), g));
                    }
                }
            }

            // Highest tops first: a steep average line clears the ground with few towers (a shallow one sags into it).
            tops.Sort((a, b) => b.Ground.CompareTo(a.Ground));
            foreach (var (top, topGround) in tops)
            {
                foreach (var length in new[] { 1800f, 2400f, 1500f, 2100f, 2700f, 1200f, 3000f })
                {
                    for (var k = 0; k < 24; k++)
                    {
                        math.sincos(math.radians(k * 15f), out var s, out var c);
                        var b = top + new float2(s, c) * length;
                        if (math.any(b < 150f) || math.any(b > size - 150f) || terrain.SteepnessAt(b.x, b.y, 16f) > 8f)
                        {
                            continue;
                        }

                        var rise = topGround - terrain.AltitudeAt(b.x, b.y);
                        var average = math.degrees(math.atan2(rise, length));
                        if (average < 18f || average > 40f || session.CheckCableCarBase(b).Count > 0)
                        {
                            continue;
                        }

                        if (++plans > maxPlans)
                        {
                            Assert.Inconclusive($"no cable car site found on the base map after {maxPlans} lines: " + Why(why));
                        }

                        var plan = session.PlanCableCarLine(type, b, top, null);
                        var key = plan.IsValid ? "extra tower" : plan.Issues[0].Kind + "@" + (int)(plan.Issues[0].Along / plan.HorizontalLength * 10f) + "/" + (int)average + "deg/" + plan.Towers.Count + "t";
                        why[key] = why.TryGetValue(key, out var n) ? n + 1 : 1;
                        var extraAt = float.NaN;
                        if (!plan.IsValid || (summit && !plan.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base)) || (roomForAnExtraTower && !TakesAnExtraTower(session, type, plan, out extraAt)))
                        {
                            continue;
                        }

                        return new CableCarTestLine(b, top, plan, extraAt);
                    }
                }
            }

            Assert.Inconclusive($"no cable car site found on the base map ({tops.Count} tops, {plans} lines): " + Why(why));
            return default;
        }

        /// <summary>The middle of the longest span of a line with these towers (where Add tower puts the next one).</summary>
        public static float MidLongestSpan(IReadOnlyList<float> towers, float horizontalLength)
        {
            var supports = new List<float> { 0f };
            supports.AddRange(towers);
            supports.Add(horizontalLength);
            supports.Sort();
            var best = 0;
            for (var i = 1; i < supports.Count - 1; i++)
            {
                if (supports[i + 1] - supports[i] > supports[best + 1] - supports[best])
                {
                    best = i;
                }
            }

            return (supports[best] + supports[best + 1]) * 0.5f;
        }

        private static string Why(Dictionary<string, int> why)
        {
            var parts = new List<string>();
            foreach (var kv in why)
            {
                parts.Add(kv.Key + " " + kv.Value);
            }

            return string.Join(", ", parts);
        }

        private static bool TakesAnExtraTower(GameSession session, CableCarType type, CableCarLinePlan plan, out float extraAt)
        {
            extraAt = float.NaN;
            if (plan.Towers.Count >= CableCarCatalogue.MaxTowers)
            {
                return false;
            }

            var along = new List<float>();
            foreach (var t in plan.Towers)
            {
                along.Add(t.Along);
            }

            // Add tower puts it mid-span; the test then drags it to a place in that span where the line passes.
            var mid = MidLongestSpan(along, plan.HorizontalLength);
            var supports = new List<float>(along) { 0f, plan.HorizontalLength };
            supports.Sort();
            var lo = 0f;
            var hi = plan.HorizontalLength;
            foreach (var s in supports)
            {
                if (s < mid)
                {
                    lo = s;
                }
                else
                {
                    hi = s;
                    break;
                }
            }

            for (var d = 40f; d <= (hi - lo) * 0.5f - 110f; d += 40f)
            {
                foreach (var at in new[] { mid + d, mid - d })
                {
                    var list = new List<float>(along) { at };
                    if (session.PlanCableCarLine(type, plan.Base, plan.Top, list).IsValid)
                    {
                        extraAt = at;
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
