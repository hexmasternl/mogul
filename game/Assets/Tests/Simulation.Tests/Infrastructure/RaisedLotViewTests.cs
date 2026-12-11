using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The raised lot surface, kerb and ramp (parking-lots "Looks like a parking lot"; game-play-parking-lot-upgrade 3.1).</summary>
    public sealed class RaisedLotViewTests
    {
        private const float Spacing = 2f;
        private const int Samples = 201;

        /// <summary>A 400 m square test terrain: a 2.5° tilt with 0.3 m bumps, never steeper than 5°.</summary>
        internal static HeightField BumpyField()
        {
            var heights = new float[Samples * Samples];
            for (var j = 0; j < Samples; j++)
            {
                for (var i = 0; i < Samples; i++)
                {
                    var x = i * Spacing;
                    var z = j * Spacing;
                    heights[j * Samples + i] = 1000f + math.tan(math.radians(2.5f)) * x + 0.3f * math.sin(x / 10f) * math.cos(z / 8f);
                }
            }

            return new HeightField(Samples, Samples, Spacing, heights);
        }

        [Test]
        public void TheTestTerrain_IsAtMost5Degrees()
        {
            var field = BumpyField();
            var max = 0f;
            for (var z = 2f; z < 398f; z += 1f)
            {
                for (var x = 2f; x < 398f; x += 1f)
                {
                    var dx = (field.AltitudeAt(x + 1f, z) - field.AltitudeAt(x - 1f, z)) / 2f;
                    var dz = (field.AltitudeAt(x, z + 1f) - field.AltitudeAt(x, z - 1f)) / 2f;
                    max = math.max(max, math.degrees(math.atan(math.sqrt(dx * dx + dz * dz))));
                }
            }

            Assert.LessOrEqual(max, 5f);
        }

        [Test]
        public void NoTerrainThroughTheSurface([Values(0f, 30f, 135f)] float yaw)
        {
            var field = BumpyField();
            var centre = new float2(200f, 200f);
            var size = new float2(100f, 60f);
            var view = ParkingLotView.Create(null, "lot");
            try
            {
                view.Build(field, centre, yaw, size);
                var surface = view.Surface;
                Assert.LessOrEqual(size.x / surface.CellsX, ParkingLotSurface.MaxCellM + 1e-3f, "cells of at most 5 m");
                Assert.LessOrEqual(size.y / surface.CellsZ, ParkingLotSurface.MaxCellM + 1e-3f);
                Assert.AreEqual((surface.CellsX + 1) * (surface.CellsZ + 1), view.SurfaceMesh.vertexCount, "the mesh is the surface grid");
                var lowest = float.MaxValue;
                for (var z = -size.y * 0.5f; z <= size.y * 0.5f + 1e-3f; z += 1f)
                {
                    for (var x = -size.x * 0.5f; x <= size.x * 0.5f + 1e-3f; x += 1f)
                    {
                        var local = new float2(x, z);
                        var world = surface.ToWorld(local);
                        var gap = surface.SurfaceAltitudeAtLocal(local) - field.AltitudeAt(world.x, world.y);
                        lowest = math.min(lowest, gap);
                    }
                }

                Assert.GreaterOrEqual(lowest, InfrastructureTuning.LotRaiseM - 1e-3f, "the surface is at least 0.5 m above the ground at every metre");
                Assert.Greater(view.Renderers.Length, 0);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void OverTheRamp_CarsClimbFromTheRoadToTheSurface()
        {
            var field = BumpyField();
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), 20f, new float2(60f, 40f));
            var surface = ParkingLotSurface.Of(field, lot);
            var roadEnd = lot.EntryRoadEnd;
            Assert.AreEqual(field.AltitudeAt(roadEnd.x, roadEnd.y), surface.DriveAltitudeAt(roadEnd), 1e-3f, "the entry road end is on the ground");
            Assert.AreEqual(field.AltitudeAt(lot.RampFoot.x, lot.RampFoot.y), surface.DriveAltitudeAt(lot.RampFoot), 1e-3f, "the ramp starts at the ground");
            Assert.AreEqual(surface.FrontAltitude, surface.DriveAltitudeAt(lot.Entrance), 1e-3f, "and ends at the surface");
            var bay = lot.BayPosition(5);
            Assert.AreEqual(surface.SurfaceAltitudeAt(bay), surface.DriveAltitudeAt(bay), 1e-3f, "a car stands in its bay at surface height");

            var route = new System.Collections.Generic.List<float2> { roadEnd, lot.Entrance, bay };
            var length = Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(route);
            var previous = surface.DriveAltitudeAt(roadEnd);
            for (var along = 0.25f; along <= length; along += 0.25f)
            {
                var p = Mogul.Simulation.Infrastructure.RoadNetwork.PointAlong(route, along);
                var h = surface.DriveAltitudeAt(p);
                Assert.GreaterOrEqual(h, field.AltitudeAt(p.x, p.y) - 1e-3f, $"never under the ground at {along:0.00} m");
                Assert.Less(math.abs(h - previous), 0.6f, $"no step at {along:0.00} m: the ramp joins road and surface");
                previous = h;
            }
        }
    }
}
