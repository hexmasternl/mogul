using System.Linq;
using Mogul.Editor.Maps;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// The main road's points against the committed base map (game-play-main-road-cars task 1.1, design D1): grade, turn
    /// radius, length inside the start area on the valley floor, clearance from the service road and the apron, and both
    /// ends on the map edge. A later map edit that breaks the road fails here.
    /// </summary>
    public sealed class MainRoadMapTests
    {
        private const float SampleM = 3f;

        private static BaseMapDefinition _definition;
        private static HeightField _field;

        private static BaseMapDefinition Definition =>
            _definition ??= AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.Folder + "BaseMap.asset");

        private static HeightField Field => _field ??= Definition.LoadHeightField();

        private static MapRegions Regions => new MapRegions(Definition.Settings.Settings);

        private static float2[] Road => InfrastructureTuning.MainRoad;

        [Test]
        public void BothEnds_LieOnTheMapEdge_WestThenSouth()
        {
            var size = Definition.Settings.Settings.MapSize;
            Assert.AreEqual(0f, Road[0].x, "the first point is on the west edge");
            Assert.That(Road[0].y, Is.InRange(0f, size));
            Assert.AreEqual(0f, Road[Road.Length - 1].y, "the last point is on the south edge");
            Assert.That(Road[Road.Length - 1].x, Is.InRange(0f, size));
        }

        [Test]
        public void EveryStretch_IsAtMostTheMainRoadGrade()
        {
            var field = Field;
            var limit = math.tan(math.radians(InfrastructureTuning.MainRoadMaxDegrees));
            var worst = 0f;
            var at = float2.zero;
            for (var i = 1; i < Road.Length; i++)
            {
                var a = Road[i - 1];
                var b = Road[i];
                var steps = math.max(1, (int)math.ceil(math.distance(a, b) / SampleM));
                var step = math.distance(a, b) / steps;
                var prev = field.AltitudeAt(a.x, a.y);
                for (var s = 1; s <= steps; s++)
                {
                    var p = math.lerp(a, b, s / (float)steps);
                    var h = field.AltitudeAt(p.x, p.y);
                    var grade = math.abs(h - prev) / step;
                    if (grade > worst)
                    {
                        worst = grade;
                        at = p;
                    }

                    prev = h;
                }
            }

            Assert.That(worst, Is.LessThanOrEqualTo(limit), $"steepest {math.degrees(math.atan(worst)):0.00}° at ({at.x:0}, {at.y:0})");
        }

        [Test]
        public void EveryTurn_HasARadiusOfAtLeast60Metres_AndBothBigTurnsGoRight()
        {
            // The radius is measured over at least 20 m of road (from the middle of one segment to the middle of a later
            // one), so the 0.1 m rounding of the points on 6 m chords does not count as a kink.
            var turnRight = 0f;
            for (var i = 0; i < Road.Length - 1; i++)
            {
                var arc = math.distance(Road[i], Road[i + 1]) * 0.5f;
                var j = i + 1;
                while (j < Road.Length - 1 && arc < 20f)
                {
                    arc += math.distance(Road[j - 1], Road[j]) * 0.5f + math.distance(Road[j], Road[j + 1]) * 0.5f;
                    j++;
                }

                if (j >= Road.Length - 1 && arc < 20f)
                {
                    break;
                }

                var turn = math.abs(Turn(Road[i + 1] - Road[i], Road[j] - Road[j - 1]));
                if (turn > 1e-3f)
                {
                    Assert.That(arc / turn, Is.GreaterThanOrEqualTo(60f), $"turn from ({Road[i].x:0}, {Road[i].y:0})");
                }
            }

            for (var i = 1; i < Road.Length - 1; i++)
            {
                turnRight -= math.min(0f, Turn(Road[i] - Road[i - 1], Road[i + 1] - Road[i]));
            }

            // East then south at the end: the road's net heading change is a right quarter turn, and its right turns
            // (towards the mountain → along its foot → south) add up to more than half a turn.
            var first = math.normalize(Road[1] - Road[0]);
            var last = math.normalize(Road[Road.Length - 1] - Road[Road.Length - 2]);
            Assert.That(math.distance(first, new float2(1f, 0f)), Is.LessThan(0.01f), "enters heading east");
            Assert.That(math.distance(last, new float2(0f, -1f)), Is.LessThan(0.01f), "leaves heading south");
            Assert.That(math.degrees(turnRight), Is.GreaterThan(150f));
        }

        /// <summary>The signed heading change from <paramref name="d1"/> to <paramref name="d2"/> (+ left, - right).</summary>
        private static float Turn(float2 d1, float2 d2) => math.atan2(d1.x * d2.y - d1.y * d2.x, math.dot(d1, d2));

        [Test]
        public void AtLeastOneKilometre_LiesInTheStartArea_OnTheValleyFloor()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayAreaSettingsAsset>(PlayAreaSettingsAsset.AssetPath);
            var start = settings.Areas.First(a => a.Id == settings.StartAreaId).Outline;
            float minX = start.Min(v => v.x), maxX = start.Max(v => v.x), minZ = start.Min(v => v.y), maxZ = start.Max(v => v.y);
            var regions = Regions;
            var inside = 0f;
            for (var i = 1; i < Road.Length; i++)
            {
                var a = Road[i - 1];
                var b = Road[i];
                var steps = math.max(1, (int)math.ceil(math.distance(a, b)));
                var step = math.distance(a, b) / steps;
                for (var s = 0; s < steps; s++)
                {
                    var p = math.lerp(a, b, (s + 0.5f) / steps);
                    if (p.x >= minX && p.x <= maxX && p.y >= minZ && p.y <= maxZ && regions.Classify(p.x, p.y) == MapRegion.Valley)
                    {
                        inside += step;
                    }
                }
            }

            Assert.That(inside, Is.GreaterThanOrEqualTo(1000f));
        }

        [Test]
        public void TheRoad_StaysOffTheApron_AndClearOfTheServiceRoad()
        {
            var regions = Regions;
            for (var i = 1; i < Road.Length; i++)
            {
                var a = Road[i - 1];
                var b = Road[i];
                var steps = math.max(1, (int)math.ceil(math.distance(a, b) / SampleM));
                for (var s = 0; s <= steps; s++)
                {
                    var p = math.lerp(a, b, s / (float)steps);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var dir = math.normalize(b - a);
                        var edge = p + new float2(-dir.y, dir.x) * side * (RoadNetwork.Width * 0.5f);
                        Assert.AreNotEqual(MapRegion.Apron, regions.Classify(edge.x, edge.y), $"apron at ({edge.x:0}, {edge.y:0})");
                    }
                }
            }

            var service = Definition.Tracks.First(t => t.Kind == TrackKind.Road);
            var nearest = float.MaxValue;
            foreach (var q in service.Points)
            {
                for (var i = 1; i < Road.Length; i++)
                {
                    nearest = math.min(nearest, math.distance(q, RoadNetwork.ClosestOnSegment(Road[i - 1], Road[i], q)));
                }
            }

            Assert.That(nearest, Is.GreaterThanOrEqualTo(30f), "clear of the service road");
        }
    }
}
