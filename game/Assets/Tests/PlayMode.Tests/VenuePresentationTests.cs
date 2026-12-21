using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests
{
    /// <summary>
    /// Food and drink buildings in the world (assets-restaurants-and-bars tasks 4.1–4.3): the snow levels through
    /// shared materials, the plinth of a valley venue, the instanced poles and braces of a mountain venue, and the
    /// impostor cell per level.
    /// </summary>
    public sealed class VenuePresentationTests
    {
        public const string PrefabSetPath = "Assets/Mogul/Content/Prefabs/Buildings/FoodAndDrink/VenuePrefabSet.asset";
        private const int Size = 201;

        private readonly List<GameObject> _made = new List<GameObject>();

        private static VenuePrefabSet Prefabs => AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(PrefabSetPath);

        private static IEnumerable<string> Ids => VenueCatalogue.All.Select(d => d.Id);

        private static IEnumerable<string> MountainIds =>
            VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain).Select(d => d.Id);

        private sealed class AllValley : IMapRegions
        {
            public MapRegion Classify(float x, float z) => MapRegion.Valley;
        }

        /// <summary>A plane rising <paramref name="degrees"/> to +Z and <paramref name="crossDegrees"/> to +X.</summary>
        private static HeightField Plane(float degrees, float crossDegrees = 0f)
        {
            var f = new HeightField(Size, Size, 1f);
            var g = math.tan(math.radians(degrees));
            var c = math.tan(math.radians(crossDegrees));
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    f[x, z] = 1300f + z * g + x * c;
                }
            }

            return f;
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (var go in _made)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _made.Clear();
        }

        private VenueView Make(string id)
        {
            var prefab = Prefabs.Get(id);
            Assert.IsNotNull(prefab, id);
            var view = Object.Instantiate(prefab);
            _made.Add(view.gameObject);
            return view;
        }

        private static float GroundY(HeightField field, Vector3 world) => Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(world.x, world.z));

        // --- 4.1 snow ----------------------------------------------------------------------------------------------

        [TestCaseSource(nameof(Ids))]
        public void EachLevel_SetsTheSharedRoofMaterial_AndTheCap_WithoutInstances(string id)
        {
            var view = Make(id);
            Assert.IsNotEmpty(view.RoofRenderers);
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                view.SetSnowLevelOverride(level);
                var roof = view.RoofMaterial(level);
                Assert.IsTrue(AssetDatabase.Contains(roof), $"{level}: the roof material is the shared asset");
                for (var i = 0; i < view.RoofRenderers.Count; i++)
                {
                    var materials = view.RoofRenderers[i].sharedMaterials;
                    foreach (var slot in view.RoofSlotsOf(i))
                    {
                        Assert.AreSame(roof, materials[slot], $"{level}: {view.RoofRenderers[i].name} slot {slot}");
                    }

                    Assert.IsTrue(materials.All(m => AssetDatabase.Contains(m)), $"{level}: no material instances");
                }

                Assert.AreEqual(level == BuildingSnowLevel.Heavy, view.HeavyCap.activeSelf, $"{level}: cap");
            }
        }

        [Test]
        public void NewGame_ShowsModerate()
        {
            Assert.IsNull(BuildingSnowPresenter.Current, "no presenter in the test scene");
            var view = Make("venue.restaurant.mountain-lodge");
            Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel);
            Assert.AreEqual(BuildingSnowLevel.Moderate, BuildingSnow.Classify(BuildingSnow.DepthCm(0f)), "a new game's depth level");
            Assert.AreSame(view.RoofMaterial(BuildingSnowLevel.Moderate), view.RoofRenderers[0].sharedMaterials[view.RoofSlotsOf(0).First()]);
            Assert.IsFalse(view.HeavyCap.activeSelf);
            Assert.Contains(view, BuildingSnowViews.All.ToList(), "registered with the building snow views");
        }

        [Test]
        public void OverrideNone_HoldsRegardlessOfDepth()
        {
            var view = Make("venue.dancing.apres-ski");
            view.SetSnowLevelOverride(BuildingSnowLevel.None);
            foreach (BuildingSnowLevel depth in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                view.SetSnowLevel(depth);
                Assert.AreEqual(BuildingSnowLevel.None, view.SnowLevel);
                Assert.AreSame(view.RoofMaterial(BuildingSnowLevel.None), view.RoofRenderers[0].sharedMaterials[view.RoofSlotsOf(0).First()]);
                Assert.IsFalse(view.HeavyCap.activeSelf);
            }

            view.SetSnowLevelOverride(null);
            Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel, "back to the depth level");
        }

        [TestCaseSource(nameof(MountainIds))]
        public void Terrace_NeverUsesARoofMaterial_AndStaysClearAtHeavy(string id)
        {
            var design = VenueCatalogue.Get(id);
            var view = Make(id);
            view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
            // The terrace starts at the building's front wall; roof eaves (and the Après-ski dancing's bar canopy) may
            // reach over its back edge, but never over most of the deck, and roof material stays above the deck, benches and tables.
            var frontWall = design.BuildingCentre.y + design.BuildingSize.y * 0.5f;
            var eaves = math.min(3f, design.TerraceDepth * 0.25f);
            const float minRoofHeight = 0.9f; // railing tops (about 1 m) may carry snow; deck (0 m), benches and tables (0.75 m) never
            for (var i = 0; i < view.RoofRenderers.Count; i++)
            {
                var mesh = view.RoofRenderers[i].GetComponent<MeshFilter>().sharedMesh;
                foreach (var slot in view.RoofSlotsOf(i))
                {
                    var bounds = mesh.GetSubMesh(slot).bounds;
                    Assert.LessOrEqual(bounds.max.z, frontWall + eaves + 1e-3f, $"{view.RoofRenderers[i].name}: roof material over the terrace");
                    Assert.GreaterOrEqual(bounds.min.y, minRoofHeight, $"{view.RoofRenderers[i].name}: roof material down at deck level");
                }
            }

            foreach (var cap in view.HeavyCap.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.LessOrEqual(cap.sharedMesh.bounds.max.z, frontWall + eaves + 1e-3f, $"{cap.name}: snow cap over the terrace");
            }

            var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/MogulPalette.mat");
            var detail = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/MogulPaletteDetail.mat"); // converted bodies (game-art-detail-food-and-drink)
            foreach (var r in view.transform.Find("Body").GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsTrue(r.sharedMaterials.All(m => m == palette || m == detail || view.IsRoofMaterial(m)), r.name);
            }
        }

        // --- 4.2 plinth and poles ----------------------------------------------------------------------------------

        [TestCase("venue.dancing.nightclub", 0f)]
        [TestCase("venue.dancing.nightclub", 90f)]
        [TestCase("venue.restaurant.schnitzel-paradise", 180f)]
        public void ValleyVenue_OnUnevenGround_PlinthReachesTheGroundOnEverySide(string id, float yaw)
        {
            // About 1.2 m of relief: 2° along X and 1.5° along Z under a 24 × 18 m nightclub.
            var field = Plane(1.5f, 2f);
            var view = Make(id);
            var result = view.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, new AllValley(), new float2(100f, 100f), yaw);
            Assert.IsTrue(result.IsValid, result.Issue.ToString());
            Assert.Greater(result.FloorAltitude - result.MinGroundAltitude, 0.9f, "the ground drops about 1.2 m under it");
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude), view.transform.position.y, 1e-3f);
            Assert.AreEqual(result.FloorAltitude - result.PlinthBottomAltitude, view.PlinthDepth, 1e-4f);
            var mesh = view.Plinth.sharedMesh;
            Assert.IsNotNull(mesh);
            Assert.AreEqual(8, mesh.triangles.Length / 3, "four sides");
            var vertices = mesh.vertices;
            foreach (var v in vertices)
            {
                var world = view.Plinth.transform.TransformPoint(v);
                if (v.y < -0.01f)
                {
                    Assert.LessOrEqual(world.y, GroundY(field, world) + 1e-3f, "the plinth's bottom is in the ground");
                }
                else
                {
                    Assert.GreaterOrEqual(world.y, GroundY(field, world) - 1e-3f, "the plinth's top is at the floor, above the ground");
                }
            }

            Assert.IsEmpty(view.PoleMatrices, "no poles in the valley");
        }

        [TestCase("venue.restaurant.alpine-hut")]
        [TestCase("venue.restaurant.panorama")]
        [TestCase("venue.dancing.apres-ski")]
        public void MountainVenue_On30Degrees_PolesAndBracesRenderInstanced_FeetInTheGround(string id)
        {
            var field = Plane(30f);
            var design = VenueCatalogue.Get(id);
            var yaw = design.FullFootprint.y * math.tan(math.radians(30f)) > VenuePlacement.MountainMaxDropM ? 90f : 180f;
            var view = Make(id);
            var result = view.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, new AllValley(), new float2(100f, 100f), yaw);
            Assert.IsTrue(result.IsValid, result.Issue.ToString());
            Assert.AreEqual(result.Poles.Count(p => !p.Hidden), view.PoleMatrices.Count);
            Assert.IsNotEmpty(view.PoleMatrices);
            Assert.IsNotEmpty(view.BraceMatrices, "poles over 4 m are braced");
            Assert.IsNull(view.Plinth);

            var floorY = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude);
            foreach (var m in view.PoleMatrices)
            {
                var top = m.MultiplyPoint3x4(Vector3.zero);
                var foot = m.MultiplyPoint3x4(Vector3.down);
                Assert.AreEqual(floorY, top.y, 1e-3f, "pole top at the floor and deck");
                Assert.LessOrEqual(foot.y, GroundY(field, foot) + 1e-3f, "foot at or below the terrain");
                Assert.Greater(foot.y, GroundY(field, foot) - 1f, "embedded, not sunk");
            }

            foreach (var m in view.BraceMatrices)
            {
                var a = m.MultiplyPoint3x4(Vector3.zero);
                var b = m.MultiplyPoint3x4(Vector3.forward);
                Assert.Greater(math.abs(a.y - b.y), 0.5f, "a diagonal");
                Assert.GreaterOrEqual(math.min(a.y, b.y), math.min(GroundY(field, a), GroundY(field, b)), "above the ground");
                Assert.LessOrEqual(math.max(a.y, b.y), floorY, "below the deck");
            }

            Assert.Contains(view, VenuePoles.Registered.ToList());
            VenuePoles.Draw(null, null);
            Assert.GreaterOrEqual(VenuePoles.LastPoleInstances, view.PoleMatrices.Count);
            Assert.GreaterOrEqual(VenuePoles.LastBraceInstances, view.BraceMatrices.Count);
            Assert.AreEqual(2, VenuePoles.LastDrawCalls, "one instanced call for every pole, one for every brace");
            Assert.IsTrue(view.PoleMaterial.enableInstancing);
        }

        // --- 4.3 impostor ------------------------------------------------------------------------------------------

        [TestCaseSource(nameof(Ids))]
        public void ImpostorRect_ChangesFromModerateToHeavy(string id)
        {
            var view = Make(id);
            view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
            var moderate = view.Impostor.sharedMesh;
            var moderateUv = moderate.uv;
            view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
            var heavy = view.Impostor.sharedMesh;
            Assert.AreNotSame(moderate, heavy);
            Assert.AreEqual(moderateUv.Length, heavy.uv.Length);
            Assert.IsTrue(moderateUv.Zip(heavy.uv, (a, b) => a != b).Any(x => x), "the UV rect moves to the Heavy cell");
            Assert.LessOrEqual(heavy.triangles.Length / 3, 12);
        }
    }
}
