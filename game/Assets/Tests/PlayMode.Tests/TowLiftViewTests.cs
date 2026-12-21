using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>A plain slope (with an optional bump) for lift views; no obstacles, no road.</summary>
    public sealed class SlopeTowTerrain : ITowTerrain
    {
        private readonly Func<float, float, float> _altitude;

        public SlopeTowTerrain(float slopeDeg = 15f, float bump = 0f, float bumpAt = 450f)
        {
            var t = math.tan(math.radians(slopeDeg));
            _altitude = (x, z) => 1800f + z * t + bump * math.exp(-math.square((z - bumpAt) / 25f));
        }

        public List<TowObstacle> Obstacles { get; } = new List<TowObstacle>();

        public float2 Size => new float2(4096f, 4096f);

        public float Spacing => 2f;

        public float AltitudeAt(float x, float z) => _altitude(x, z);

        public float SteepnessAt(float x, float z, float baseline)
        {
            var h = baseline * 0.5f;
            var dx = (_altitude(x + h, z) - _altitude(x - h, z)) / baseline;
            var dz = (_altitude(x, z + h) - _altitude(x, z - h)) / baseline;
            return math.degrees(math.atan(math.sqrt(dx * dx + dz * dz)));
        }

        public void QueryObstacles(float2 min, float2 max, List<TowObstacle> into) =>
            into.AddRange(Obstacles.Where(o => o.Position.x >= min.x && o.Position.x <= max.x && o.Position.y >= min.y && o.Position.y <= max.y));

        public bool RoadWithin(float2 p, float radius) => false;
    }

    /// <summary>TowLiftView (tow lifts task 5.1): stations, merged poles and the turning bullwheels.</summary>
    public sealed class TowLiftViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        public static TowLiftPrefabSet LoadSet()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>("Assets/Mogul/Content/Prefabs/Lifts/Tow/TowLiftPrefabSet.asset");
#else
            return null;
#endif
        }

        public static TowLinePlan Plan(in TowLiftType type, ITowTerrain terrain, float length = 300f, float x = 500f, float z0 = 300f)
        {
            var slope = math.radians(15f);
            var plan = TowLineSolver.Solve(new TowLineRequest(type, new float2(x, z0), new float2(x, z0 + length * math.cos(slope))), terrain);
            Assert.IsNotEmpty(plan.Poles, plan.Issues.Count > 0 ? plan.Issues[0].ToString() : "no poles");
            return plan;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                if (o != null)
                {
                    Object.Destroy(o);
                }
            }

            _created.Clear();
        }

        [UnityTest]
        public IEnumerator BuiltLift_HasTwoStations_AndOnePoleMesh_AtThePlanPositionsAndHeights()
        {
            var plan = Plan(TowLiftCatalogue.Button, new SlopeTowTerrain(bump: 3f));
            var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, LoadSet(), plan, new TowLift(1, plan));
            _created.Add(view.gameObject);
            yield return null;

            Assert.AreEqual(2, view.GetComponentsInChildren<Transform>().Count(t => t.name.EndsWith("station")), "two stations");
            AssertAt(view.BaseStation.transform.position, plan.Request.Base, plan.BaseAltitude, "base");
            AssertAt(view.TopStation.transform.position, plan.Request.Top, plan.TopAltitude, "top");
            Assert.AreEqual(plan.YawDegrees, view.BaseStation.transform.eulerAngles.y, 0.01f);

            Assert.AreEqual(TowLiftPrefabSet.LodCount, view.PoleMeshes.Length);
            Assert.AreEqual(1, view.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled && r.name.StartsWith("Poles_")), "one pole mesh drawn");
            var vertices = view.PoleMeshes[0].vertices;
            foreach (var pole in plan.Poles)
            {
                var near = vertices.Where(v => math.distance(new float2(v.x, v.z), pole.Position) < 2.5f).ToArray();
                Assert.IsNotEmpty(near, $"pole at {pole.DistanceAlong:0} m");
                Assert.AreEqual(pole.CableAltitude, near.Max(v => v.y), 0.01f, $"sheave tops at the cable point, pole at {pole.DistanceAlong:0} m");
                Assert.LessOrEqual(near.Min(v => v.y), pole.GroundAltitude + 0.01f, "stands on the ground");
            }

            Assert.Greater(plan.Poles.Max(p => p.Height) - plan.Poles.Min(p => p.Height), 0.2f, "the bump gives poles of different heights");
        }

        [UnityTest]
        public IEnumerator Wheels_FollowTheCableOffset()
        {
            var plan = Plan(TowLiftCatalogue.TBar, new SlopeTowTerrain(), 400f);
            var lift = new TowLift(1, plan);
            var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, LoadSet(), plan, lift);
            _created.Add(view.gameObject);
            lift.Start();
            lift.SetTargetSpeed(3f);
            for (var i = 0; i < 37; i++)
            {
                TowLiftSystem.Step(lift, 0.1f);
            }

            view.UpdateWheels(0f);
            yield return null;

            // Drawn between steps: at alpha 0 the wheels show the previous step's offset.
            var expected = -(float)lift.InterpolatedOffset(0f) / (plan.Type.Gauge * 0.5f) * Mathf.Rad2Deg;
            foreach (var station in new[] { view.BaseStation, view.TopStation })
            {
                var wheel = station.transform.Find("Bullwheel");
                Assert.AreEqual(0f, Mathf.DeltaAngle(expected, wheel.localEulerAngles.y), 0.05f, station.name);
                Assert.AreEqual(Vector3.zero, wheel.localPosition);
            }

            Assert.Greater(lift.State.CableOffset, 1.0, "the cable moved");
        }

        private static void AssertAt(Vector3 world, float2 at, float altitude, string what)
        {
            Assert.AreEqual(at.x, world.x, 0.01f, what);
            Assert.AreEqual(at.y, world.z, 0.01f, what);
            Assert.AreEqual(altitude - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, world.y, 0.01f, what);
        }
    }
}
