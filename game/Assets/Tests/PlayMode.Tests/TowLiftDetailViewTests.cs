using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The detailed tow lift view (game-art-detail-tow-lifts 5.2): ladder rungs keep their spacing on poles of every
    /// height, the pole plates count from the base station and the lift sign shows the lift's number.
    /// </summary>
    public sealed class TowLiftDetailViewTests
    {
        private const int LadderKind = 12; // DetailKinds "ladder" (G byte of the AO colour)
        private readonly List<Object> _created = new List<Object>();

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

        private TowLiftView Build(TowLiftType type, int id, float bump = 0f, float length = 300f)
        {
            var plan = TowLiftViewTests.Plan(type, new SlopeTowTerrain(bump: bump, bumpAt: 450f), length);
            var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, TowLiftViewTests.LoadSet(), plan, new TowLift(id, plan));
            _created.Add(view.gameObject);
            return view;
        }

        [UnityTest]
        public IEnumerator LadderRungs_KeepTheirSpacing_OnPolesOfEveryHeight()
        {
            var view = Build(TowLiftCatalogue.TBar, 1, bump: 4f, length: 500f);
            yield return null;

            var mesh = view.PoleMeshes[0];
            var vertices = mesh.vertices;
            var colours = mesh.colors32;
            var detail = new List<Vector2>();
            mesh.GetUVs(1, detail);
            var heights = new List<float>();
            foreach (var pole in view.Plan.Poles)
            {
                var ladder = Enumerable.Range(0, vertices.Length)
                    .Where(i => colours[i].g == LadderKind && math.distance(new float2(vertices[i].x, vertices[i].z), pole.Position) < 0.3f)
                    .ToArray();
                Assert.IsNotEmpty(ladder, $"ladder on the pole at {pole.DistanceAlong:0} m");
                foreach (var i in ladder)
                {
                    // Detail v is the height above the foundation in metres, so the 30 cm rungs never stretch.
                    Assert.AreEqual(vertices[i].y - pole.GroundAltitude, detail[i].y, 0.01f, $"pole at {pole.DistanceAlong:0} m");
                }

                heights.Add(ladder.Max(i => vertices[i].y) - pole.GroundAltitude);
            }

            Assert.GreaterOrEqual(heights.Max() - heights.Min(), 0.5f, "poles of different heights");
        }

        [UnityTest]
        public IEnumerator PolePlates_CountFromTheBaseStation()
        {
            var view = Build(TowLiftCatalogue.Button, 3);
            yield return null;

            var mesh = view.PoleMeshes[0];
            var vertices = mesh.vertices.ToList();
            var uv = mesh.uv.ToList();
            var poles = view.Plan.Poles;
            Assert.GreaterOrEqual(poles.Length, 5);
            for (var p = 0; p < poles.Length; p++)
            {
                var near = Enumerable.Range(0, vertices.Count)
                    .Where(i => math.distance(new float2(vertices[i].x, vertices[i].z), poles[p].Position) < 0.6f && LiftSignGlyphs.GlyphAt(uv[i]) >= 0)
                    .ToArray();
                var digits = LiftSignGlyphs.Read(near.Select(i => uv[i]).ToList(), near.Select(i => vertices[i]).ToList(), 0, near.Length);
                Assert.AreEqual(LiftSignGlyphs.Digits(p + 1), digits, $"pole {p + 1}");
            }
        }

        [UnityTest]
        public IEnumerator LiftSign_ShowsTheLiftsNumber()
        {
            var view = Build(TowLiftCatalogue.TBar, 2);
            yield return null;

            var sign = view.BaseStation.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name.Contains("_Sign_"));
            var mesh = sign.sharedMesh;
            Assert.AreEqual(2, view.SignNumber);
            Assert.AreEqual((0, 2), LiftSignGlyphs.Read(mesh.uv, mesh.vertices, 0, mesh.vertexCount), "the second lift's sign reads 2");
            Assert.IsTrue(mesh.uv.Any(u => LiftSignGlyphs.GlyphAt(u) == LiftSignGlyphs.Blank), "no leading zero");

            var shared = TowLiftViewTests.LoadSet().Get(TowLiftCatalogue.TBarId).BaseStation
                .GetComponentsInChildren<MeshFilter>(true).Single(f => f.name.Contains("_Sign_")).sharedMesh;
            Assert.AreNotSame(shared, mesh, "the prefab's sign mesh is copied, not changed");
            Assert.AreEqual((0, 1), LiftSignGlyphs.Read(shared.uv, shared.vertices, 0, shared.vertexCount), "the prefab keeps 1");
        }
    }
}
