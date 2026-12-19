using System.Collections.Generic;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// The detailed roads (game-art-detail-infrastructure tasks 4.2-4.4, design D1-D4): the surface carries the
    /// asphalt kind, the banks are rounded lofts of 7 (far: 3) points with a dirty edge and ± 15 % deterministic
    /// heights, none near junctions, and the edge posts stand every 25 m on both sides on shared materials.
    /// </summary>
    public sealed class RoadDetailTests
    {
        private static (InfrastructurePresenter Presenter, GameObject Go) Presenter(Mogul.Simulation.Session.GameSession session)
        {
            var go = new GameObject("infrastructure");
            var presenter = go.AddComponent<InfrastructurePresenter>();
            presenter.Bind(session);
            presenter.Refresh();
            return (presenter, go);
        }

        [Test]
        public void TheSurface_IsAsphalt_WithDetailUvs_AndDarkerWheelTracksAndBankEdges()
        {
            var (presenter, go) = Presenter(RoadTests.Session());
            try
            {
                var mesh = presenter.RoadMesh;
                var colours = new List<Color32>();
                var uv1 = new List<Vector2>();
                mesh.GetColors(colours);
                mesh.GetUVs(1, uv1);
                Assert.AreEqual(mesh.vertexCount, colours.Count, "the finish colour on every vertex");
                Assert.AreEqual(mesh.vertexCount, uv1.Count, "UV1 in metres");
                var surface = mesh.GetIndices(0);
                var aos = new HashSet<byte>();
                foreach (var i in surface)
                {
                    Assert.AreEqual(RoadGeometry.KindAsphalt, colours[i].g, "kind asphalt");
                    aos.Add(colours[i].r);
                }

                CollectionAssert.Contains(aos, (byte)math.round(0.7f * 255f), "AO 0.7 at the bank edge");
                CollectionAssert.Contains(aos, (byte)math.round(0.85f * 255f), "AO 0.85 in the wheel tracks");
                Assert.Greater(mesh.GetIndexCount(1), 0, "a dashed centre line");
                Assert.Greater(uv1.Count, 0);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Banks_AreRoundedLofts_WithADirtyEdge_AndDeterministicHeights()
        {
            Assert.AreEqual(7, RoadGeometry.ProfilePoints(0), "7 profile points near");
            Assert.AreEqual(3, RoadGeometry.ProfilePoints(1), "3 far");
            for (var s = 0; s < 200; s++)
            {
                var f = RoadGeometry.HeightFactor(4, 1, s);
                Assert.That(f, Is.InRange(0.85f, 1.15f), "± 15 %");
                Assert.AreEqual(f, RoadGeometry.HeightFactor(4, 1, s), "the same every rebuild");
            }

            Assert.AreNotEqual(RoadGeometry.HeightFactor(4, 1, 3), RoadGeometry.HeightFactor(4, 1, 4), "uneven along the road");

            var (presenter, go) = Presenter(RoadTests.Session());
            try
            {
                var bank = presenter.BankMesh(0);
                var uv0 = new List<Vector2>();
                bank.GetUVs(0, uv0);
                var stone = RoadGeometry.SwatchUv(RoadGeometry.SwatchStone);
                Assert.IsTrue(uv0.Exists(u => (u - stone).sqrMagnitude < 1e-6f), "the dirty road-side edge on the stone swatch");
                Assert.Greater(presenter.BankSegments, 0);
                Assert.Less(presenter.BankMesh(1).vertexCount, bank.vertexCount, "the far banks are lighter");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ThreeRoadsMeeting_LeaveTheJunctionOpen_AndPostsComeInPairs()
        {
            var session = RoadTests.Session();
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 150f), new float2(200f, 150f) }).Execute(session).Built);
            var (presenter, go) = Presenter(session);
            try
            {
                var junction = new Vector3(300f, 0f, 150f);
                var verts = presenter.BankMesh(0).vertices;
                foreach (var v in verts)
                {
                    Assert.Greater(new Vector2(v.x - junction.x, v.z - junction.z).magnitude, RoadNetwork.Width - 0.5f,
                        "no bank across the junction");
                }

                Assert.Greater(presenter.PostsDrawn, 0);
                Assert.That(presenter.PostsDrawn % 2, Is.Zero, "one post each side");
                foreach (var m in presenter.RoadMaterials)
                {
                    Assert.IsNotNull(m);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TwoPresenters_ShareTheirRoadMaterials()
        {
            var (a, goA) = Presenter(RoadTests.Session());
            var (b, goB) = Presenter(RoadTests.Session());
            try
            {
                CollectionAssert.AreEqual(new List<Material>(a.RoadMaterials), new List<Material>(b.RoadMaterials), "no material per presenter");
            }
            finally
            {
                Object.DestroyImmediate(goA);
                Object.DestroyImmediate(goB);
            }
        }
    }
}
