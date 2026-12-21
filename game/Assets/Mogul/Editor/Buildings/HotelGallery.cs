using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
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
    /// The hotel review scene (hotel task 7.1): every size × variant × shape (rows, Small in front, Large at the
    /// back) at 0, 2 and the maximum sections per wing (columns), placed by <see cref="HotelPlacement"/> on a flat
    /// synthetic valley; an east strip with one refused placement per reason (outside the valley, too steep, too
    /// uneven, outside the map), each labelled; and a <see cref="BuildingSnowCycle"/> button. Fronts face south
    /// (−Z), towards the camera. Mogul ▸ Hotels ▸ Build gallery; -executeMethod …HotelGallery.BuildAndCapture also
    /// writes review screenshots next to the Blender sources.
    /// </summary>
    public static class HotelGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/HotelGallery.unity";
        public const string ReviewFolder = "../art/blender/buildings/hotels/";
        public static readonly float FloorAltitude = BaseProfile.ValleyFloor + 2f;
        public const float Yaw = 180f;
        public const float Spacing = 2f;
        public const float Width = 600f;
        public const float Depth = 680f;

        /// <summary>The refused examples stand east of this line.</summary>
        public const float StripX = 450f;

        public const float RowSpacing = 50f;
        public static readonly float[] ColumnX = { 50f, 160f, 330f };

        public const float SteepDegrees = 8f;
        public const float UnevenDegrees = 3f;

        public static readonly (HotelPlacementIssue Issue, float2 At)[] Refused =
        {
            (HotelPlacementIssue.OutsideValley, new float2(520f, 50f)),
            (HotelPlacementIssue.TooSteep, new float2(520f, 232f)),
            (HotelPlacementIssue.TooUneven, new float2(520f, 432f)),
            (HotelPlacementIssue.OutsideMap, new float2(590f, 560f)),
        };

        /// <summary>The layout shown for the refused examples.</summary>
        public static HotelLayout RefusedLayout => new HotelLayout(HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular), HotelShape.Straight, 1, 1);

        /// <summary>The 12 rows: size, then variant, then shape.</summary>
        public static IEnumerable<(HotelSize Size, HotelVariant Variant, HotelShape Shape)> Rows()
        {
            foreach (HotelSize size in System.Enum.GetValues(typeof(HotelSize)))
            {
                foreach (HotelVariant variant in System.Enum.GetValues(typeof(HotelVariant)))
                {
                    foreach (HotelShape shape in System.Enum.GetValues(typeof(HotelShape)))
                    {
                        yield return (size, variant, shape);
                    }
                }
            }
        }

        public static int[] SectionCounts(in HotelDesign design) => new[] { 0, 2, design.MaxSectionsPerWing };

        /// <summary>Every gallery hotel: layout and position (the centre of the entrance front edge).</summary>
        public static IEnumerable<(HotelLayout Layout, float2 At)> Slots()
        {
            var row = 0;
            foreach (var (size, variant, shape) in Rows())
            {
                var design = HotelCatalogue.Get(size, variant);
                var counts = SectionCounts(design);
                for (var c = 0; c < counts.Length; c++)
                {
                    yield return (new HotelLayout(design, shape, counts[c], counts[c]), new float2(ColumnX[c], 30f + row * RowSpacing));
                }

                row++;
            }
        }

        /// <summary>The valley everywhere except an apron in the south-east corner of the strip.</summary>
        public sealed class Regions : IMapRegions
        {
            public MapRegion Classify(float x, float z) => x > StripX && z < 58f ? MapRegion.Apron : MapRegion.Valley;
        }

        /// <summary>Flat valley floor; in the strip a ridge rising at 8° and a 3° cross-slope.</summary>
        public static HeightField Field()
        {
            var sizeX = (int)(Width / Spacing) + 1;
            var sizeZ = (int)(Depth / Spacing) + 1;
            var field = new HeightField(sizeX, sizeZ, Spacing);
            var steep = math.tan(math.radians(SteepDegrees));
            var uneven = math.tan(math.radians(UnevenDegrees));
            for (var iz = 0; iz < sizeZ; iz++)
            {
                for (var ix = 0; ix < sizeX; ix++)
                {
                    var x = ix * Spacing;
                    var z = iz * Spacing;
                    var h = FloorAltitude;
                    var inStrip = math.smoothstep(StripX, StripX + 20f, x);
                    if (z > 150f && z < 330f)
                    {
                        h += inStrip * steep * (90f - math.abs(z - 240f));
                    }

                    var band = math.smoothstep(380f, 400f, z) * math.smoothstep(500f, 480f, z);
                    h += band * uneven * math.max(0f, x - StripX);
                    field[ix, iz] = h;
                }
            }

            return field;
        }

        [MenuItem("Mogul/Hotels/Build gallery")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = AssetDatabase.LoadAssetAtPath<HotelKitSet>(HotelContent.KitSetPath);
            if (kit == null)
            {
                throw new FileNotFoundException("Build the hotel kit set first.", HotelContent.KitSetPath);
            }

            var field = Field();
            var regions = new Regions();
            var ground = new GameObject("Ground");
            ground.AddComponent<MeshFilter>().sharedMesh = GroundMesh(field);
            ground.AddComponent<MeshRenderer>().sharedMaterial = GroundMaterial();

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
            camera.fieldOfView = 40f;
            camera.farClipPlane = 3000f;
            PointCamera(camera, Overview);

            new GameObject("Snow cycle").AddComponent<BuildingSnowCycle>();

            var root = new GameObject("Hotels").transform;
            foreach (var (layout, at) in Slots())
            {
                var view = Spawn(kit, layout, root, $"{layout.Design.Size} {layout.Design.Variant} {layout.Shape} {layout.LeftSections}+{layout.RightSections}");
                var result = view.Place(field, BaseProfile, regions, at, Yaw);
                if (!result.IsValid)
                {
                    throw new System.InvalidOperationException($"{view.name}: {result.Issue}");
                }

                view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
            }

            var rowIndex = 0;
            foreach (var (size, variant, shape) in Rows())
            {
                var z = 30f + rowIndex++ * RowSpacing;
                Label(root, $"{size} · {variant} · {shape}", new Vector3(ColumnX[0], BaseProfile.ToWorldY(FloorAltitude) + 1.5f, z - 9f), 0.6f,
                    new Color(0.1f, 0.15f, 0.3f));
            }

            foreach (var (issue, at) in Refused)
            {
                var view = Spawn(kit, RefusedLayout, root, $"Refused: {issue}");
                var result = view.Place(field, BaseProfile, regions, at, Yaw);
                if (result.Issue != issue)
                {
                    throw new System.InvalidOperationException($"Expected {issue} at {at}, got {result.Issue}");
                }

                if (issue == HotelPlacementIssue.OutsideMap)
                {
                    // Place() leaves a hotel outside the map where it is; stand it there anyway to show the example.
                    view.transform.SetPositionAndRotation(new Vector3(at.x, BaseProfile.ToWorldY(FloorAltitude), at.y), Quaternion.Euler(0f, Yaw, 0f));
                }

                view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
                Label(root, $"Can't build here: {Reason(issue)}", new Vector3(at.x, view.transform.position.y + 22f, at.y), 0.45f,
                    new Color(0.75f, 0.1f, 0.1f));
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[HotelGallery] Saved {ScenePath}");
        }

        public static string Reason(HotelPlacementIssue issue) => issue switch
        {
            HotelPlacementIssue.OutsideMap => "outside the map",
            HotelPlacementIssue.OutsideValley => "outside the valley",
            HotelPlacementIssue.SpaceTaken => "space taken",
            HotelPlacementIssue.TooSteep => "too steep",
            HotelPlacementIssue.TooUneven => "ground too uneven",
            _ => "ok",
        };

        public static (Vector3 Position, Vector3 Target) Overview => (new Vector3(300f, 420f, -330f), new Vector3(290f, 0f, 330f));

        /// <summary>Builds the gallery and writes the review screenshots (batch mode).</summary>
        public static void BuildAndCapture()
        {
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Build();
                Capture("gallery_overview_moderate.png", Overview);
                Capture("gallery_small_medium_close.png", (new Vector3(190f, 90f, -90f), new Vector3(190f, 5f, 160f)));
                Capture("gallery_large_close.png", (new Vector3(220f, 150f, 200f), new Vector3(220f, 20f, 520f)));
                Capture("gallery_angled_back.png", (new Vector3(330f, 110f, 700f), new Vector3(330f, 10f, 430f)));
                Capture("gallery_refused.png", (new Vector3(560f, 160f, -120f), new Vector3(530f, 5f, 300f)));
                SetLevel(BuildingSnowLevel.Heavy);
                Capture("gallery_overview_heavy.png", Overview);
                Capture("gallery_heavy_close.png", (new Vector3(190f, 90f, -90f), new Vector3(190f, 5f, 160f)));
                SetLevel(BuildingSnowLevel.None);
                Capture("gallery_none_close.png", (new Vector3(190f, 90f, -90f), new Vector3(190f, 5f, 160f)));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        private static void SetLevel(BuildingSnowLevel level)
        {
            foreach (var view in Object.FindObjectsByType<HotelView>(FindObjectsInactive.Include))
            {
                view.SetSnowLevelOverride(level);
            }
        }

        private static void PointCamera(Camera camera, (Vector3 Position, Vector3 Target) view)
        {
            var lift = Vector3.up * BaseProfile.ToWorldY(FloorAltitude);
            camera.transform.position = view.Position + lift;
            camera.transform.rotation = Quaternion.LookRotation(view.Target + lift - camera.transform.position);
        }

        public static void Capture(string file, (Vector3 Position, Vector3 Target) view)
        {
            var camera = Camera.main;
            PointCamera(camera, view);
            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = target;
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[HotelGallery] Captured {path}");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
            }
        }

        private static HotelView Spawn(HotelKitSet kit, in HotelLayout layout, Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<HotelView>();
            view.Configure(kit, layout);
            return view;
        }

        private static void Label(Transform parent, string text, Vector3 position, float size, Color colour)
        {
            var go = new GameObject("Label: " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 64;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = colour;
            go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        }

        private static Mesh GroundMesh(HeightField field)
        {
            var nx = field.SizeX;
            var nz = field.SizeZ;
            var vertices = new Vector3[nx * nz];
            for (var z = 0; z < nz; z++)
            {
                for (var x = 0; x < nx; x++)
                {
                    vertices[z * nx + x] = new Vector3(x * field.Spacing, BaseProfile.ToWorldY(field[x, z]), z * field.Spacing);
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

            var mesh = new Mesh { name = "Hotel gallery ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            const string path = "Assets/Mogul/Content/Scenes/Dev/HotelGalleryGround.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material GroundMaterial() =>
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Scenes/Dev/ApartmentGalleryGround.mat");

        /// <summary>For checks: every gallery hotel in the open scene (not the refused examples).</summary>
        public static IEnumerable<HotelView> Placed() => Object.FindObjectsByType<HotelView>(FindObjectsInactive.Include)
            .Where(v => !v.name.StartsWith("Refused"));
    }
}
