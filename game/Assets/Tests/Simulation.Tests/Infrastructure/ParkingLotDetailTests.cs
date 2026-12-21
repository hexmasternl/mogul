using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// The detailed parking lot (game-art-detail-infrastructure tasks 5.1, 5.2, design D5): packed snow on the
    /// surface with asphalt lanes, a concrete kerb darker at the ground, bay lines over the snow, and the lamp posts,
    /// pay machine and entrance sign on the edge, never in a bay or on the entry road, dark until a built lot lights
    /// them.
    /// </summary>
    public sealed class ParkingLotDetailTests
    {
        private static ParkingLotView Lot(float2 size)
        {
            var view = ParkingLotView.Create(null, "lot");
            view.Build(null, Mogul.Simulation.Terrain.MapProfile.Base, new float2(200f, 200f), 0f, size);
            return view;
        }

        private static bool InABay(float2 local, float2 size, float clearance)
        {
            var layout = ParkingLotDesign.LayoutOf(size);
            for (var b = 0; b < layout.Spaces; b++)
            {
                var c = layout.BayCentre(b);
                if (math.abs(local.x - c.x) < layout.CellX * 0.5f + clearance && math.abs(local.y - c.y) < layout.BayDepth * 0.5f + clearance)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void ALarge100By60Lot_HasTenLampsAndItsFurniture_NoneInABayOrOnTheEntryRoad()
        {
            var size = new float2(100f, 60f);
            var view = Lot(size);
            try
            {
                Assert.GreaterOrEqual(view.LampCount, 10, "about one lamp per 30 m of edge");
                Assert.AreEqual(ParkingLotView.LampCountOf(size), view.LampCount);
                var furniture = new List<float2>(view.LampLocals) { view.PayMachineLocal, view.SignLocal };
                foreach (var p in furniture)
                {
                    Assert.IsFalse(InABay(p, size, 0.15f), $"{p} stands in a bay");
                    Assert.That(math.abs(p.y), Is.LessThanOrEqualTo(size.y * 0.5f), "on the lot's edge, not beyond it");
                    if (p.y > 0f)
                    {
                        Assert.Greater(math.abs(p.x), 3.2f, $"{p} on the entry road");
                    }
                }

                Assert.AreEqual(0u, view.NightUserValue, "a view on its own (a preview) stays dark");
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void ASmallLot_HasAtLeastTwoLamps()
        {
            Assert.GreaterOrEqual(ParkingLotView.LampCountOf(new float2(20f, 20f)), 2);
        }

        [Test]
        public void TheSurface_IsPackedSnow_WithAsphaltLanes_AndAConcreteKerbDarkerAtTheGround()
        {
            var view = Lot(ParkingLotTypes.Large.DefaultSizeM);
            try
            {
                var colours = new List<Color32>();
                view.SurfaceMesh.GetColors(colours);
                Assert.IsTrue(colours.TrueForAll(c => c.g == RoadGeometry.KindSnow), "packed snow on the surface");
                Assert.IsTrue(colours.TrueForAll(c => c.r < 255), "held under full white");
                view.LanesMesh.GetColors(colours);
                Assert.Greater(colours.Count, 0, "lanes between the bay rows");
                Assert.IsTrue(colours.TrueForAll(c => c.g == RoadGeometry.KindAsphalt), "asphalt along the lanes");
                Assert.Greater(view.LinesMesh.vertexCount, 0, "bay lines over the snow");
                var kerb = view.Renderers[1].GetComponent<MeshFilter>().sharedMesh;
                kerb.GetColors(colours);
                Assert.IsTrue(colours.Exists(c => c.r < 128), "a darker contact strip at the ground");
                Assert.IsTrue(colours.TrueForAll(c => c.g == 11), "concrete kerb");
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }
    }
}
