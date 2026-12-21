using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// The food and drink review scene (assets-restaurants-and-bars task 5.1): the 7 valley designs on a flat synthetic
    /// valley, the 4 mountain designs on a 20° slope and again on a 30° slope (terraces facing downhill, towards the
    /// camera in the south), every venue placed by <see cref="VenuePlacement"/>, plus one invalid placement per reason:
    /// an Alpine hut over the west map edge (OutsideMap), a Disco over the valley's edge (OutsideValley), a Village pub on
    /// the 20° slope (TooSteep) and the Mountain lodge on the 30° slope (TooUneven: 28 m deep drops 16 m). A
    /// <see cref="BuildingSnowCycle"/> steps the snow levels in play mode.
    /// Mogul ▸ Food and drink ▸ Build gallery; -executeMethod …FoodAndDrinkGallery.BuildAndCapture also writes the
    /// review screenshots to art/blender/buildings/food-and-drink/.
    /// </summary>
    public static class FoodAndDrinkGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/FoodAndDrinkGallery.unity";
        public const string GroundPath = "Assets/Mogul/Content/Scenes/Dev/FoodAndDrinkGalleryGround.asset";
        public const string ReviewFolder = "../art/blender/buildings/food-and-drink/";
        public static readonly float BaseAltitude = BaseProfile.ValleyFloor + 20f;
        /// <summary>The valley ends here (north of it the map is Mountain).</summary>
        public const float ValleyEndZ = 120f;
        /// <summary>East of this the map is Valley at every Z.</summary>
        public const float ValleyStripX = 290f;
        public const float GentleStartZ = 124f;
        public const float SteepStartZ = 216f;
        public const float GentleDegrees = 20f;
        public const float SteepDegrees = 30f;
        /// <summary>Fronts and terraces (+Z in the model) turned to face south: downhill, towards the camera.</summary>
        public const float Yaw = 180f;

        public const float CameraPitch = 42f;
        public const float CameraFieldOfView = 60f;

        private const int SizeX = 341;
        private const int SizeZ = 301;

        public const float ValleyRowZ = 60f;
        public const float GentleRowZ = 170f;
        public const float SteepRowZ = 262f;

        /// <summary>The back valley row (bars and clubs); restaurants stand on <see cref="RestaurantRowZ"/>.</summary>
        public const float BarRowZ = 90f;

        public const float RestaurantRowZ = 32f;

        /// <summary>Valley designs a row, and the spacing between their centres.</summary>
        private const int ValleyPerRow = 10;
        private const float ValleySpacing = 30f;

        private static readonly float[] MountainX = { 15f, 47f, 85f, 133f, 184f, 225f };

        /// <summary>Valley south of <see cref="ValleyEndZ"/> and in the east strip (a valley bank for the TooSteep example), mountain elsewhere.</summary>
        public sealed class Regions : IMapRegions
        {
            public MapRegion Classify(float x, float z) => z < ValleyEndZ || x >= ValleyStripX ? MapRegion.Valley : MapRegion.Mountain;
        }

        /// <summary>Flat valley, then a 20° slope rising north, then a 30° slope.</summary>
        public static HeightField Field()
        {
            var field = new HeightField(SizeX, SizeZ, 1f);
            var gentle = math.tan(math.radians(GentleDegrees));
            var steep = math.tan(math.radians(SteepDegrees));
            for (var z = 0; z < SizeZ; z++)
            {
                var h = BaseAltitude + math.clamp(z - GentleStartZ, 0f, SteepStartZ - GentleStartZ) * gentle
                        + math.max(0f, z - SteepStartZ) * steep;
                for (var x = 0; x < SizeX; x++)
                {
                    field[x, z] = h;
                }
            }

            return field;
        }

        /// <summary>Every placement in the gallery: design, centre, yaw, and the issue it is expected to give.</summary>
        public static IEnumerable<(string Name, VenueDesign Design, float2 Centre, float Yaw, VenuePlacementIssue Expected)> Placements()
        {
            // Restaurants on the front row, bars and clubs behind (game-play-food-drink-catalogue-expansion: 20 valley designs).
            var restaurants = VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Valley && d.Kind == VenueKind.Restaurant).ToArray();
            var bars = VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Valley && d.Kind != VenueKind.Restaurant).ToArray();
            for (var i = 0; i < restaurants.Length; i++)
            {
                var z = RestaurantRowZ - (i / ValleyPerRow) * 25f;
                yield return (restaurants[i].Name, restaurants[i], new float2(20f + ValleySpacing * (i % ValleyPerRow), z), Yaw, VenuePlacementIssue.None);
            }

            for (var i = 0; i < bars.Length; i++)
            {
                yield return (bars[i].Name, bars[i], new float2(20f + ValleySpacing * (i % ValleyPerRow), BarRowZ), Yaw, VenuePlacementIssue.None);
            }

            var mountain = VenueCatalogue.All.Where(d => d.PlacementClass != VenuePlacementClass.Valley).ToArray();
            for (var i = 0; i < mountain.Length; i++)
            {
                var d = mountain[i];
                yield return ($"{d.Name} on 20°", d, new float2(MountainX[i], GentleRowZ), Yaw, VenuePlacementIssue.None);
                if (d.Id == "venue.restaurant.mountain-lodge")
                {
                    yield return ($"Invalid TooUneven: {d.Name} on 30°", d, new float2(MountainX[i], SteepRowZ), Yaw, VenuePlacementIssue.TooUneven);
                }
                else if (d.PlacementClass == VenuePlacementClass.Slopeside)
                {
                    // 26–32 m deep with the wrap-around terrace: more than 15 m of drop on 30° in any direction.
                    yield return ($"Invalid TooUneven: {d.Name} on 30°", d, new float2(MountainX[i], SteepRowZ), Yaw, VenuePlacementIssue.TooUneven);
                }
                else if (d.Id == "venue.dancing.apres-ski")
                {
                    // 26 m deep would drop 15.01 m on 30°: turned across the slope (24 m wide drops 13.9 m).
                    yield return ($"{d.Name} on 30° (across the slope)", d, new float2(MountainX[i], SteepRowZ), 270f, VenuePlacementIssue.None);
                }
                else
                {
                    yield return ($"{d.Name} on 30°", d, new float2(MountainX[i], SteepRowZ), Yaw, VenuePlacementIssue.None);
                }
            }

            var hut = VenueCatalogue.Get("venue.restaurant.alpine-hut");
            yield return ("Invalid OutsideMap: " + hut.Name, hut, new float2(4f, 240f), Yaw, VenuePlacementIssue.OutsideMap);
            var disco = VenueCatalogue.Get("venue.dancing.disco");
            yield return ("Invalid OutsideValley: " + disco.Name, disco, new float2(200f, 116f), Yaw, VenuePlacementIssue.OutsideValley);
            var pub = VenueCatalogue.Get("venue.bar.village-pub");
            yield return ("Invalid TooSteep: " + pub.Name, pub, new float2(312f, GentleRowZ), Yaw, VenuePlacementIssue.TooSteep);
        }

        [MenuItem("Mogul/Food and drink/Build gallery")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var set = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenuePrefabBuilder.PrefabSetPath);
            if (set == null)
            {
                throw new FileNotFoundException("Build the venue prefabs first.", VenuePrefabBuilder.PrefabSetPath);
            }

            var field = Field();
            var regions = new Regions();
            var ground = new GameObject("Ground");
            ground.AddComponent<MeshFilter>().sharedMesh = GroundMesh(field);
            ground.AddComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Scenes/Dev/ApartmentGalleryGround.mat");

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.75f, 0.88f);
            camera.fieldOfView = CameraFieldOfView;
            camera.farClipPlane = 3000f;
            PointCamera(camera, field, new float2(150f, ValleyRowZ), 230f, 0f, CameraPitch);

            new GameObject("Snow cycle").AddComponent<BuildingSnowCycle>();

            var root = new GameObject("Venues").transform;
            foreach (var (name, design, centre, yaw, expected) in Placements())
            {
                var view = (VenueView)PrefabUtility.InstantiatePrefab(set.Get(design.Id), root);
                view.name = name;
                var result = view.Place(field, BaseProfile, regions, centre, yaw);
                if (result.Issue != expected)
                {
                    throw new System.InvalidOperationException($"{name}: expected {expected}, got {result.Issue}");
                }

                if (result.Issue == VenuePlacementIssue.OutsideMap)
                {
                    // Shown where it was tried, floor on the ground at its centre, half over the edge.
                    view.transform.SetPositionAndRotation(
                        new Vector3(centre.x, BaseProfile.ToWorldY(field.AltitudeAt(math.max(centre.x, 0f), centre.y)), centre.y),
                        Quaternion.Euler(0f, yaw, 0f));
                }

                view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
                Debug.Log($"[FoodAndDrinkGallery] {name}: {result.Issue}, floor {result.FloorAltitude - result.MinGroundAltitude:F1} m above the lowest ground, " +
                          $"{view.PoleMatrices.Count} poles, {view.BraceMatrices.Count} brace diagonals");
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[FoodAndDrinkGallery] Saved {ScenePath}");
        }

        /// <summary>Builds the gallery and writes the review screenshots (batch mode).</summary>
        public static void BuildAndCapture()
        {
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Build();
                Shader.SetGlobalVector("_MogulSnowColour", Color.white);
                Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));
                var field = Field();
                var views = Object.FindObjectsByType<VenueView>(FindObjectsInactive.Include).ToList();
                foreach (var v in views)
                {
                    VenuePoles.Add(v); // OnEnable does not run in edit mode
                }

                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    foreach (var v in views)
                    {
                        v.SetSnowLevelOverride(level);
                    }

                    var tag = level.ToString().ToLowerInvariant();
                    Capture($"gallery_valley_{tag}.png", field, new float2(150f, ValleyRowZ), 200f, 0f, CameraPitch);
                    Capture($"gallery_mountain_{tag}.png", field, new float2(140f, 215f), 230f, 0f, CameraPitch);
                }

                foreach (var v in views)
                {
                    v.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                }

                // From the east, level with the slopes: poles meeting the ground and the braces under the long ones.
                Capture("gallery_poles_side_heavy.png", field, new float2(140f, 225f), 150f, -90f, 12f);
                // Close on the 30° row from below, south-east.
                Capture("gallery_poles_30deg_close_heavy.png", field, new float2(100f, SteepRowZ - 12f), 70f, -35f, 15f);
                // The invalid placements.
                Capture("gallery_invalid_heavy.png", field, new float2(250f, 150f), 190f, 30f, 35f);

                // The party show (game-play-food-drink-catalogue-expansion 7.3): close on the two slopeside venues, and far
                // away so the glow stands in for the impostors.
                VenuePartyRig.SetTime(1.3f);
                foreach (var v in views.Where(v => v.Design.PlacementClass == VenuePlacementClass.Slopeside))
                {
                    v.SetParty(true);
                }

                foreach (var v in views.Where(v => v.IsPartyOn))
                {
                    var p = v.transform.position;
                    Capture($"gallery_party_{v.Design.Name.Replace(' ', '_').ToLowerInvariant()}.png", field, new float2(p.x, p.z), 48f, 0f, 30f);
                }

                Capture("gallery_party_distant.png", field, new float2(205f, GentleRowZ), 900f, 0f, CameraPitch);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        /// <summary>
        /// The camera at <paramref name="pitch"/>, <paramref name="distance"/> from the target, looking north turned by
        /// <paramref name="yaw"/> (−90: from the east, looking west).
        /// </summary>
        public static void PointCamera(Camera camera, HeightField field, float2 at, float distance, float yaw, float pitch)
        {
            var target = new Vector3(at.x, BaseProfile.ToWorldY(field.AltitudeAt(at.x, at.y)), at.y);
            camera.transform.position = target + Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * distance;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position);
        }

        public static void Capture(string file, HeightField field, float2 at, float distance, float yaw, float pitch)
        {
            var camera = Camera.main;
            PointCamera(camera, field, at, distance, yaw, pitch);
            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = target;
                for (var i = 0; i < 2; i++) // warm-up: the first render after a change can miss a shader variant
                {
                    VenuePoles.Draw(camera, camera);
                    camera.Render();
                }

                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[FoodAndDrinkGallery] Captured {path} ({VenuePoles.LastPoleInstances} poles, {VenuePoles.LastBraceInstances} braces, {VenuePoles.LastDrawCalls} instanced calls)");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
            }
        }

        private static Mesh GroundMesh(HeightField field)
        {
            const int step = 2; // the slope kinks sit on even metres, so the coarser ground matches the field exactly
            var nx = (field.SizeX - 1) / step + 1;
            var nz = (field.SizeZ - 1) / step + 1;
            var vertices = new Vector3[nx * nz];
            for (var z = 0; z < nz; z++)
            {
                for (var x = 0; x < nx; x++)
                {
                    vertices[z * nx + x] = new Vector3(x * step, BaseProfile.ToWorldY(field[x * step, z * step]), z * step);
                }
            }

            var triangles = new List<int>();
            for (var z = 0; z < nz - 1; z++)
            {
                for (var x = 0; x < nx - 1; x++)
                {
                    var i = z * nx + x;
                    triangles.AddRange(new[] { i, i + nx, i + nx + 1, i, i + nx + 1, i + 1 });
                }
            }

            var mesh = new Mesh { name = "Food and drink gallery ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(GroundPath);
            AssetDatabase.CreateAsset(mesh, GroundPath);
            return mesh;
        }
    }
}
