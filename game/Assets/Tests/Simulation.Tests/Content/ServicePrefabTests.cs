using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The service building and vehicle prefabs, prefab sets and impostor atlas (game-play-build-service-buildings
    /// task 4.1; service-building-models and service-vehicle-models specs).
    /// </summary>
    public sealed class ServicePrefabTests
    {
        private static IEnumerable<string> BuildingIds => ServiceBuildingCatalogue.All.Select(d => d.Id);

        private static IEnumerable<ServiceVehicleKind> VehicleKinds => ServiceVehicles.All;

        private static ServiceBuildingPrefabSet BuildingSet => AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(ServicePrefabBuilder.BuildingSetPath);

        private static ServiceVehiclePrefabSet VehicleSet => AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>(ServicePrefabBuilder.VehicleSetPath);

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static ServiceBuildingView Building(string id)
        {
            Assert.IsNotNull(BuildingSet, "building prefab set");
            var view = BuildingSet.Get(id);
            Assert.IsNotNull(view, $"{id} has a prefab");
            return view;
        }

        private static ServiceVehicleView Vehicle(ServiceVehicleKind kind)
        {
            Assert.IsNotNull(VehicleSet, "vehicle prefab set");
            var view = VehicleSet.Get(kind);
            Assert.IsNotNull(view, $"{kind} has a prefab");
            return view;
        }

        private static Mesh Lod0(Component view, string child) => view.transform.Find(child).GetComponentsInChildren<MeshFilter>()
            .First(f => f.name.EndsWith("_LOD0")).sharedMesh;

        private static Bounds VehicleBounds(ServiceVehicleKind kind) => Lod0(Vehicle(kind), "Body").bounds;

        // --- prefab sets ---------------------------------------------------------------------------------------

        [Test]
        public void BuildingSet_MapsEveryCatalogueId_AndKnowsTheVehicles()
        {
            Assert.IsNotNull(BuildingSet);
            CollectionAssert.AreEqual(BuildingIds.ToArray(), BuildingSet.Entries.Select(e => e.DesignId).ToArray());
            foreach (var e in BuildingSet.Entries)
            {
                Assert.IsNotNull(e.Prefab, e.DesignId);
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId);
            }

            Assert.AreSame(VehicleSet, BuildingSet.Vehicles);
        }

        [Test]
        public void VehicleSet_MapsEveryKind()
        {
            Assert.IsNotNull(VehicleSet);
            CollectionAssert.AreEqual(VehicleKinds.Select(ServiceVehicles.IdOf).ToArray(), VehicleSet.Entries.Select(e => e.KindId).ToArray());
            foreach (var kind in VehicleKinds)
            {
                Assert.AreEqual(kind, Vehicle(kind).Kind);
            }
        }

        // --- buildings -----------------------------------------------------------------------------------------

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_HasTheChildren_AndLodsAt25And4Percent(string id)
        {
            var view = Building(id);
            foreach (var child in new[] { "Body", "SnowCap_Heavy", "Plinth", "Vehicles", "Impostor" })
            {
                Assert.IsNotNull(view.transform.Find(child), child);
            }

            Assert.AreSame(view.transform.Find("SnowCap_Heavy").gameObject, view.HeavyCap);
            Assert.IsFalse(view.HeavyCap.activeSelf, "Moderate at the start: no Heavy cap");
            Assert.AreSame(view.transform.Find("Plinth").GetComponent<MeshFilter>(), view.Plinth);
            Assert.AreSame(view.transform.Find("Vehicles"), view.VehicleRoot);
            Assert.AreEqual(0, view.VehicleRoot.childCount, "vehicles are spawned per building, not baked into the prefab");
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            Assert.AreEqual(0.25f, lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.04f, lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreSame(view.Impostor.GetComponent<Renderer>(), lods[2].renderers.Single());
        }

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_RoofSlot_IsTheSharedRoofMaterial_OnEveryLod(string id)
        {
            var view = Building(id);
            Assert.AreEqual(2, view.RoofRenderers.Count, "LOD0 and LOD1");
            Assert.GreaterOrEqual(view.RoofSlot, 0);
            foreach (var r in view.RoofRenderers)
            {
                Assert.AreEqual("BuildingRoofDetail_Moderate", r.sharedMaterials[view.RoofSlot].name, r.name);
            }

            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                Assert.AreEqual($"BuildingRoofDetail_{level}", view.RoofMaterial(level).name);
            }
        }

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_KeepsTheTriangleBudgets(string id)
        {
            var design = ServiceBuildingCatalogue.Get(id);
            var budget = ServiceBuildingModels.TriangleBudget(design.Kind);
            var view = Building(id);
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), budget, "LOD0 with the Heavy cap");
            Assert.LessOrEqual(Triangles(lods[1].renderers), budget * 0.3f, "LOD1 with the Heavy cap");
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                var mesh = view.ImpostorMesh(level);
                Assert.IsNotNull(mesh, $"impostor at {level}");
                Assert.LessOrEqual(mesh.triangles.Length / 3, 12, "impostor");
            }
        }

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_UsesOnlySharedDetailPaletteAndRoofMaterials(string id)
        {
            // game-art-detail-amenities-services 6.1: body and cap on the shared detail materials, the detail roof
            // variants in the roof slot; the plinth keeps the palette, the impostor its own material.
            var allowed = new HashSet<string>(new[] { "MogulPalette", "ServiceImpostor" }
                .Concat(System.Enum.GetNames(typeof(BuildingSnowLevel)).Select(l => "BuildingRoofDetail_" + l)));
            foreach (var r in Building(id).GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    var detail = m.shader != null && m.shader.name == Mogul.Editor.Import.ModelImport.DetailShaderName;
                    Assert.IsTrue(detail || allowed.Contains(m.name), $"{r.name} uses {m.name}");
                    Assert.IsTrue(AssetDatabase.Contains(m), $"{r.name}: {m.name} is a shared asset, not an instance");
                }
            }
        }

        // --- the detailed models (game-art-detail-amenities-services 6.1) ---------------------------------------------

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_KeepsBothUvSetsAndTheAoColour(string id) =>
            DetailModelChecks.AssertUvSetsAndAo(ServicePrefabBuilder.ModelPath(ServiceBuildingCatalogue.Get(id).Kind));

        /// <summary>Service buildings never light (building-night-lights): no window seed or light-part tag; the
        /// floodlights and the canopy lamp are unlit glass.</summary>
        [TestCaseSource(nameof(BuildingIds))]
        public void Building_HasNoWindowSeed_AndNoLightPartTag(string id) =>
            DetailModelChecks.AssertNoNightTag(ServicePrefabBuilder.ModelPath(ServiceBuildingCatalogue.Get(id).Kind),
                Building(id).transform);

        /// <summary>Props on LOD0 only: the rubbish bins (motor green) that LOD1 never shows.</summary>
        [TestCaseSource(nameof(BuildingIds))]
        public void Building_PropsOnlyOnLod0(string id) =>
            DetailModelChecks.AssertSwatchOnLod0Only(Building(id).transform, DetailModelChecks.MotorGreen);

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_IciclesAndBanksOnlyAtHeavy(string id) =>
            DetailModelChecks.AssertIciclesAndBanksOnlyAtHeavy(Building(id).transform);

        [TestCaseSource(nameof(BuildingIds))]
        public void Building_FitsItsFootprint_WithAtMost1Point2mRoofOverhang(string id)
        {
            var design = ServiceBuildingCatalogue.Get(id);
            var view = Building(id);
            var half = new Vector2(design.FootprintM.x, design.FootprintM.y) / 2f + Vector2.one * 0.01f;
            var body = Lod0(view, "Body");
            foreach (var v in body.vertices)
            {
                Assert.LessOrEqual(Mathf.Abs(v.x), half.x, $"{body.name}: vertex {v} outside the footprint (x)");
                Assert.LessOrEqual(Mathf.Abs(v.z), half.y, $"{body.name}: vertex {v} outside the footprint (z)");
            }

            // The Heavy cap lies on the roofs (and the medical centre's entrance canopy) and may stand up to 0.2 m
            // proud of a roof edge at the footprint line (the rescue station's back eave cap reaches z −8.15 m).
            var capHalf = half + Vector2.one * 0.2f;
            foreach (var v in Lod0(view, "SnowCap_Heavy").vertices)
            {
                Assert.IsTrue(Mathf.Abs(v.x) <= capHalf.x && Mathf.Abs(v.z) <= capHalf.y, $"snow cap vertex {v} reaches past the footprint");
            }

            var walls = ServiceBuildingModels.Walls(design.Kind);

            // The pitched roof slabs (roof submesh, sloped, larger than 2 m²) reach at most 1.2 m past the walls.
            var vertices = body.vertices;
            var roof = body.GetTriangles(view.RoofSlot);
            var slabs = 0;
            for (var i = 0; i < roof.Length; i += 3)
            {
                var a = vertices[roof[i]];
                var b = vertices[roof[i + 1]];
                var c = vertices[roof[i + 2]];
                var cross = Vector3.Cross(b - a, c - a);
                var n = cross.normalized;
                if (cross.magnitude / 2f < 2f || Mathf.Abs(n.y) < 0.3f || Mathf.Abs(n.y) > 0.98f)
                {
                    continue;
                }

                slabs++;
                foreach (var p in new[] { a, b, c })
                {
                    Assert.GreaterOrEqual(p.x, walls.xMin - ServiceBuildingModels.MaxOverhangM - 1e-3f, $"roof at {p}");
                    Assert.LessOrEqual(p.x, walls.xMax + ServiceBuildingModels.MaxOverhangM + 1e-3f, $"roof at {p}");
                    Assert.GreaterOrEqual(p.z, walls.yMin - ServiceBuildingModels.MaxOverhangM - 1e-3f, $"roof at {p}");
                    Assert.LessOrEqual(p.z, walls.yMax + ServiceBuildingModels.MaxOverhangM + 1e-3f, $"roof at {p}");
                }
            }

            Assert.Greater(slabs, 0, "found the pitched roof");
        }

        /// <summary>The front-facing door panel inside each opening: its extent along X and Y (from the floor).</summary>
        private static Vector2 DoorPanel(Mesh body, ServiceDoor door)
        {
            var vertices = body.vertices;
            var t = body.triangles;
            var byPlane = new Dictionary<int, (float MinX, float MaxX, float MinY, float MaxY)>();
            for (var i = 0; i < t.Length; i += 3)
            {
                var a = vertices[t[i]];
                var b = vertices[t[i + 1]];
                var c = vertices[t[i + 2]];
                var n = Vector3.Cross(b - a, c - a).normalized;
                if (n.z < 0.99f)
                {
                    continue;
                }

                var inside = new[] { a, b, c }.All(p => Mathf.Abs(p.x - door.CentreX) <= door.Width / 2f + 0.01f
                                                        && p.y >= -0.01f && p.y <= door.Height + 0.01f
                                                        && Mathf.Abs(p.z - door.WallZ) < 0.5f);
                if (!inside)
                {
                    continue;
                }

                var key = Mathf.RoundToInt(a.z * 100f);
                var e = byPlane.TryGetValue(key, out var found) ? found : (float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
                foreach (var p in new[] { a, b, c })
                {
                    e = (Mathf.Min(e.Item1, p.x), Mathf.Max(e.Item2, p.x), Mathf.Min(e.Item3, p.y), Mathf.Max(e.Item4, p.y));
                }

                byPlane[key] = e;
            }

            return byPlane.Values.Select(e => new Vector2(e.MaxX - e.MinX, e.MaxY - e.MinY))
                .OrderByDescending(s => s.x * s.y).FirstOrDefault();
        }

        [Test]
        public void MaintenanceGarage_HasTwoDoors_ThatAGroomerFitsThrough()
        {
            var view = Building(ServiceBuildingCatalogue.MaintenanceGarageId);
            var doors = ServiceBuildingModels.Doors(ServiceBuildingKind.MaintenanceGarage);
            var min = ServiceBuildingModels.MinDoor(ServiceBuildingKind.MaintenanceGarage);
            var groomer = VehicleBounds(ServiceVehicleKind.PisteGroomer);
            Assert.AreEqual(2, doors.Length, "two doors side by side");
            Assert.GreaterOrEqual(doors[1].CentreX - doors[0].CentreX, doors[0].Width, "the doors don't overlap");
            foreach (var door in doors)
            {
                var panel = DoorPanel(Lod0(view, "Body"), door);
                Assert.GreaterOrEqual(panel.x, min.x - 1e-3f, $"door at x {door.CentreX}: width");
                Assert.GreaterOrEqual(panel.y, min.y - 1e-3f, $"door at x {door.CentreX}: height");
                Assert.Less(groomer.size.x, panel.x, "the groomer with its blade is narrower than the door");
                Assert.Less(groomer.size.y, panel.y, "the groomer is lower than the door");
            }
        }

        [Test]
        public void RescueStation_HasAnOpenBay_ThatTheSledCombinationFitsThrough()
        {
            // game-art-detail-amenities-services 3.4: the bay stands open, its door leaf raised under the lintel, with
            // the static snowmobile and sled about 1 m inside.
            var view = Building(ServiceBuildingCatalogue.RescueStationId);
            var door = ServiceBuildingModels.Doors(ServiceBuildingKind.RescueStation).Single();
            var min = ServiceBuildingModels.MinDoor(ServiceBuildingKind.RescueStation);
            var sled = VehicleBounds(ServiceVehicleKind.SnowmobileWithRescueSled);
            Assert.GreaterOrEqual(door.Width, min.x);
            Assert.GreaterOrEqual(door.Height, min.y);
            Assert.Less(sled.size.x, door.Width);
            Assert.Less(sled.size.y, door.Height);
            var v = Lod0(view, "Body").vertices;
            bool InBay(Vector3 p, float depth) => Mathf.Abs(p.x - door.CentreX) < door.Width / 2f - 0.1f && p.z < door.WallZ - 0.2f
                                                  && p.z > door.WallZ - depth;
            Assert.IsFalse(v.Any(p => InBay(p, 3.5f) && p.y > 1.5f && p.y < min.y - 1e-3f),
                "nothing hangs below the clearance height in the first 3.5 m (the raised leaf is above it)");
            Assert.IsFalse(v.Any(p => Mathf.Abs(p.x - door.CentreX) < door.Width / 2f - 0.1f && p.y > 0.05f && p.y < min.y
                                      && p.z <= door.WallZ - 0.02f && p.z > door.WallZ - 0.2f), "no leaf closes the opening");
            Assert.Greater(v.Count(p => InBay(p, 6.5f) && p.y < 1.3f && p.y > 0.05f), 200, "the snowmobile and sled stand in the bay");
        }

        [TestCase(ServiceBuildingKind.MaintenanceGarage)]
        [TestCase(ServiceBuildingKind.RescueStation)]
        public void GarageDoors_CollectNoSnow(ServiceBuildingKind kind)
        {
            var view = Building(ServiceBuildingCatalogue.Get(kind).Id);
            var body = Lod0(view, "Body");
            var vertices = body.vertices;
            var roof = body.GetTriangles(view.RoofSlot);
            var cap = Lod0(view, "SnowCap_Heavy");
            foreach (var door in ServiceBuildingModels.Doors(kind))
            {
                bool InOpening(Vector3 p) => Mathf.Abs(p.x - door.CentreX) < door.Width / 2f && p.y > 0.01f && p.y < door.Height
                                             && Mathf.Abs(p.z - door.WallZ) < 1f;
                for (var i = 0; i < roof.Length; i += 3)
                {
                    var centre = (vertices[roof[i]] + vertices[roof[i + 1]] + vertices[roof[i + 2]]) / 3f;
                    Assert.IsFalse(InOpening(centre), $"a snow-collecting face at {centre} in the door at x {door.CentreX}");
                }

                Assert.IsFalse(cap.vertices.Any(InOpening), $"Heavy snow cap in the door at x {door.CentreX}");
                // The banks leave a gap across the full door width (game-art-detail-amenities-services 3.6).
                Assert.IsFalse(cap.vertices.Any(p => Mathf.Abs(p.x - door.CentreX) < door.Width / 2f && p.y < door.Height
                                                     && p.z > door.WallZ && p.z < door.WallZ + 3f),
                    $"a Heavy bank in front of the door at x {door.CentreX}");
            }
        }

        [Test]
        public void MedicalCentre_HasNoGarageDoor()
        {
            Assert.IsEmpty(ServiceBuildingModels.Doors(ServiceBuildingKind.MedicalCentre));
            Assert.AreEqual(Vector2.zero, ServiceBuildingModels.MinDoor(ServiceBuildingKind.MedicalCentre));
            Assert.IsEmpty(ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MedicalCentreId).Vehicles);
        }

        [Test]
        public void Atlas_HasOneCellForEveryBuildingAndLevel()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(ServicePrefabBuilder.AtlasPath);
            Assert.IsNotNull(atlas);
            Assert.AreEqual(ServicePrefabBuilder.Columns * ServicePrefabBuilder.CellSize, atlas.width);
            Assert.AreEqual(ServicePrefabBuilder.Rows * ServicePrefabBuilder.CellSize, atlas.height);
            Assert.AreEqual(ServiceBuildingCatalogue.All.Count, ServicePrefabBuilder.Columns);

            var meshes = new HashSet<Mesh>();
            for (var i = 0; i < ServiceBuildingCatalogue.All.Count; i++)
            {
                var view = Building(ServiceBuildingCatalogue.All[i].Id);
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    var mesh = view.ImpostorMesh(level);
                    meshes.Add(mesh);
                    var cell = ServicePrefabBuilder.Cell(i, level);
                    foreach (var uv in mesh.uv)
                    {
                        var px = new Vector2(uv.x * atlas.width, uv.y * atlas.height);
                        Assert.IsTrue(px.x >= cell.xMin && px.x <= cell.xMax && px.y >= cell.yMin && px.y <= cell.yMax,
                            $"{view.DesignId} {level}: uv {uv} outside its cell");
                    }
                }
            }

            Assert.AreEqual(ServicePrefabBuilder.Columns * ServicePrefabBuilder.Rows, meshes.Count, "one impostor card per cell");
        }

        // --- vehicles ------------------------------------------------------------------------------------------

        [TestCaseSource(nameof(VehicleKinds))]
        public void Vehicle_HasLod0AndLod1_ThenIsCulled(ServiceVehicleKind kind)
        {
            var view = Vehicle(kind);
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, lods.Length, "LOD0, LOD1, then culled: no impostor");
            Assert.AreEqual(ServicePrefabBuilder.VehicleLodHeights[0], lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(ServicePrefabBuilder.VehicleLodHeights[1], lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.Greater(lods[1].screenRelativeTransitionHeight, 0f, "culled below a few pixels");
            // The body and its lamp object per level (game-art-detail-service-vehicles 3.1).
            var name = ServicePrefabBuilder.ModelName(kind);
            CollectionAssert.AreEqual(new[] { name + "_LOD0", name + "_Lamps_LOD0" }, lods[0].renderers.Select(r => r.name).ToArray());
            CollectionAssert.AreEqual(new[] { name + "_LOD1", name + "_Lamps_LOD1" }, lods[1].renderers.Select(r => r.name).ToArray());
        }

        [TestCaseSource(nameof(VehicleKinds))]
        public void Vehicle_KeepsTheTriangleBudgets(ServiceVehicleKind kind)
        {
            var budget = ServiceBuildingModels.TriangleBudget(kind);
            var lods = Vehicle(kind).GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), budget, "LOD0");
            Assert.LessOrEqual(Triangles(lods[1].renderers), budget * 0.3f, "LOD1");
        }

        [TestCaseSource(nameof(VehicleKinds))]
        public void Vehicle_UsesOnlyTheSharedDetailMaterial(ServiceVehicleKind kind)
        {
            // game-art-detail-service-vehicles: the shared detail material on every body and (unlit) lamp object.
            foreach (var r in Vehicle(kind).GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.AreEqual(Mogul.Editor.Import.ModelImport.DetailMaterialName, m.name, r.name);
                }
            }
        }

        [Test]
        public void PisteGroomer_Is8To9Point5Long_AtMost5Point5Wide_2Point6To3Point2Tall()
        {
            var b = VehicleBounds(ServiceVehicleKind.PisteGroomer);
            Assert.That(b.size.z, Is.InRange(8f, 9.5f), "length");
            Assert.LessOrEqual(b.size.x, 5.5f, "width at the blade");
            Assert.That(b.size.y, Is.InRange(2.6f, 3.2f), "height");
            Assert.AreEqual(0f, b.min.y, 0.05f, "pivot at ground contact");
            Assert.AreEqual(0f, b.center.z, 0.1f, "pivot under the centre");
        }

        [Test]
        public void Snowmobile_Is2Point8To3Point4Long_1Point1To1Point3Wide()
        {
            var b = VehicleBounds(ServiceVehicleKind.Snowmobile);
            Assert.That(b.size.z, Is.InRange(2.8f, 3.4f), "length");
            Assert.That(b.size.x, Is.InRange(1.1f, 1.3f), "width");
            Assert.AreEqual(0f, b.min.y, 0.05f, "pivot at ground contact");
        }

        [Test]
        public void SledCombination_IsTheSnowmobile_TowingA2Point2To2Point8mSled()
        {
            var snowmobile = VehicleBounds(ServiceVehicleKind.Snowmobile);
            var combination = VehicleBounds(ServiceVehicleKind.SnowmobileWithRescueSled);
            Assert.AreEqual(snowmobile.size.x, combination.size.x, 0.02f, "the same snowmobile in front");
            Assert.AreEqual(snowmobile.size.y, combination.size.y, 0.02f, "the sled is lower than the snowmobile");
            // Snowmobile + bar + sled: longer by at least the shortest sled, and within the parking size.
            Assert.GreaterOrEqual(combination.size.z, snowmobile.size.z + 2.2f);
            Assert.LessOrEqual(combination.size.z, ServiceVehicles.SizeOf(ServiceVehicleKind.SnowmobileWithRescueSled).y);
        }
    }
}
