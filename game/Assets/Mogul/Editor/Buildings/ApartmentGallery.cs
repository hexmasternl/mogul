using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// The apartment review scene (apartment task 6.1): all 8 designs × 4 snow levels placed by
    /// <see cref="ApartmentPlacement"/> on a gentle synthetic slope (rows: None, Light, Moderate, Heavy from the
    /// camera back), plus one invalid placement on a steep bank, labelled with its reason. Fronts face +Z, towards
    /// the camera, downhill. Mogul ▸ Apartments ▸ Build gallery; -executeMethod …ApartmentGallery.BuildAndCapture
    /// also writes review screenshots next to the Blender sources.
    /// </summary>
    public static class ApartmentGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/ApartmentGallery.unity";
        public const string ReviewFolder = "../art/blender/buildings/apartments/";
        public const float SlopeDegrees = 5f;
        public const float SteepDegrees = 22f;
        public const float BaseAltitude = 1400f;
        /// <summary>Fronts (+Z in the model) turned to face south, downhill, towards the review camera.</summary>
        public const float Yaw = 180f;
        private const float ColumnSpacing = 24f;
        private const float RowSpacing = 32f;
        private const int SizeX = 241;
        private const int SizeZ = 201;

        /// <summary>Map position of a design (column) at a snow level (row; None is furthest uphill).</summary>
        public static float2 Slot(int designIndex, BuildingSnowLevel level) =>
            new float2(26f + designIndex * ColumnSpacing, 160f - (int)level * RowSpacing);

        /// <summary>Where the invalid example stands: on the steep bank in the front-left corner.</summary>
        public static readonly float2 InvalidSlot = new float2(30f, 30f);

        /// <summary>The gallery ground: a gentle slope rising to the north, with a steep bank in the south-west.</summary>
        public static HeightField Field()
        {
            var field = new HeightField(SizeX, SizeZ, 1f);
            var gentle = math.tan(math.radians(SlopeDegrees));
            var steep = math.tan(math.radians(SteepDegrees));
            for (var z = 0; z < SizeZ; z++)
            {
                for (var x = 0; x < SizeX; x++)
                {
                    var h = BaseAltitude + z * gentle;
                    // The bank: a steep cross-slope in x over the front-left corner, faded in smoothly.
                    var bank = math.smoothstep(55f, 45f, z) * math.smoothstep(60f, 50f, x);
                    h += bank * (50f - x) * steep;
                    field[x, z] = h;
                }
            }

            return field;
        }

        [MenuItem("Mogul/Apartments/Build gallery")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Loaded after the new scene: opening a scene unloads unused assets.
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            if (set == null)
            {
                throw new FileNotFoundException("Build the apartment prefabs first.", ApartmentPrefabBuilder.PrefabSetPath);
            }
            var field = Field();

            var ground = new GameObject("Ground");
            ground.AddComponent<MeshFilter>().sharedMesh = GroundMesh(field);
            ground.AddComponent<MeshRenderer>().sharedMaterial = GroundMaterial();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, 25f, 0f); // from the south-west, onto the fronts
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.75f, 0.88f);
            camera.fieldOfView = 40f;
            camera.farClipPlane = 1000f;
            PointCamera(camera, Overview);

            var root = new GameObject("Apartments").transform;
            for (var i = 0; i < ApartmentCatalogue.All.Count; i++)
            {
                var design = ApartmentCatalogue.All[i];
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    var view = Spawn(set, design, root);
                    view.name = $"{view.name} ({level})";
                    var result = view.Place(field, BaseProfile, Slot(i, level), Yaw);
                    if (!result.IsValid)
                    {
                        throw new System.InvalidOperationException($"{design.Id} at {level}: {result.Issue}");
                    }

                    view.SetSnowLevelOverride(level);
                }
            }

            var invalid = Spawn(set, ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular), root);
            invalid.name = "Invalid placement";
            var issue = invalid.Place(field, BaseProfile, InvalidSlot, Yaw);
            invalid.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
            Label(root, $"Can't build here: {Reason(issue.Issue)}",
                new Vector3(InvalidSlot.x + 16f, invalid.transform.position.y + 12f, InvalidSlot.y));

            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                var slot = Slot(ApartmentCatalogue.All.Count - 1, level) + new float2(26f, 0f);
                Label(root, level.ToString(), new Vector3(slot.x,
                    BaseProfile.ToWorldY(field.AltitudeAt(slot.x, slot.y)) + 3f, slot.y));
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[ApartmentGallery] Saved {ScenePath}; invalid example: {issue.Issue}");
        }

        public static string Reason(PlacementIssue issue) => issue switch
        {
            PlacementIssue.TooSteep => "too steep",
            PlacementIssue.TooUneven => "ground too uneven",
            PlacementIssue.OutsideMap => "outside the map",
            _ => "ok",
        };

        /// <summary>Builds the gallery and writes the review screenshots (batch mode).</summary>
        public static void BuildAndCapture()
        {
            // Synchronous shader compilation: a variant still compiling would render with the wrong roof snow.
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Build();
                Capture("gallery_overview.png", Overview);
                Capture("gallery_heavy_close.png", (new Vector3(70f, 32f, 8f), new Vector3(70f, 9f, 66f)));
                Capture("gallery_invalid.png", (new Vector3(58f, 30f, -18f), new Vector3(30f, 12f, 30f)));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        public static (Vector3 Position, Vector3 Target) Overview => (new Vector3(110f, 95f, -95f), new Vector3(110f, 4f, 100f));

        private static void PointCamera(Camera camera, (Vector3 Position, Vector3 Target) view)
        {
            camera.transform.position = view.Position + Vector3.up * (BaseAltitude - BaseProfile.ValleyFloor);
            var target = view.Target + Vector3.up * (BaseAltitude - BaseProfile.ValleyFloor);
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position);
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
                camera.Render(); // warm-up: the first render after opening a scene can miss a shader variant
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[ApartmentGallery] Captured {path}");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
            }
        }

        private static ApartmentView Spawn(ApartmentPrefabSet set, ApartmentDesign design, Transform parent)
        {
            var prefab = set.Get(design.Id);
            var view = ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent)).GetComponent<ApartmentView>();
            return view;
        }

        private static void Label(Transform parent, string text, Vector3 position)
        {
            var go = new GameObject("Label: " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(25f, 0f, 0f); // readable from the camera in the south
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 64;
            mesh.characterSize = 0.35f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = new Color(0.75f, 0.1f, 0.1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        }

        private static Mesh GroundMesh(HeightField field)
        {
            const int step = 2;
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

            var mesh = new Mesh { name = "Gallery ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            const string path = "Assets/Mogul/Content/Scenes/Dev/ApartmentGalleryGround.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material GroundMaterial()
        {
            const string path = "Assets/Mogul/Content/Scenes/Dev/ApartmentGalleryGround.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", new Color(0.93f, 0.95f, 0.98f));
                material.SetFloat("_Smoothness", 0.1f);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>For checks: every placed apartment in the open gallery scene, with its level.</summary>
        public static IEnumerable<ApartmentView> Placed() => Object.FindObjectsByType<ApartmentView>(FindObjectsInactive.Include)
            .Where(v => v.name != "Invalid placement");
    }
}
