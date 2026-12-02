using System.IO;
using Mogul.Editor.Import;
using Mogul.Editor.Maps;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Mogul ▸ Set up Game scene world (design §12): gives <c>Game.unity</c> its <c>World</c> root with the base map
    /// loader, the afternoon sun, the gradient sky, the distance fog and the fixed overview camera. Safe to run
    /// again: it updates what is there. Mogul ▸ Capture overview renders that camera's view to a PNG.
    /// </summary>
    public static class GameSceneSetup
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Game.unity";
        public const string SkyMaterialPath = ModelImport.MaterialsFolder + "MogulSky.mat";
        public const string WorldName = "World";

        /// <summary>The overview camera stands 300 m south of the map, at 1,450 m altitude (design §12).</summary>
        public static readonly Vector3 OverviewPosition = new Vector3(MapAltitude.MapSize * 0.5f, 1450f - MapAltitude.ValleyFloor, -300f);

        public const float OverviewFieldOfView = 60f;

        // Day palette: horizon and fog in the `sky` token, a deeper zenith.
        private static readonly Color Horizon = new Color32(0x9c, 0xc8, 0xee, 0xff);
        private static readonly Color Zenith = new Color32(0x4a, 0x8a, 0xcc, 0xff);
        private static readonly Color BelowHorizon = new Color32(0xc6, 0xd8, 0xea, 0xff);
        private static readonly Color SunColour = new Color(1f, 0.94f, 0.84f);

        [MenuItem("Mogul/Set up Game scene world")]
        public static void SetUp()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.Folder + "BaseMap.asset");
            if (definition == null)
            {
                throw new FileNotFoundException("Generate the base map first (Mogul > Generate base terrain).");
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = Find(scene, WorldName) ?? new GameObject(WorldName);

            var mapObject = Child(world.transform, "Base map");
            var loader = mapObject.GetComponent<BaseMapLoader>();
            if (loader == null)
            {
                loader = mapObject.AddComponent<BaseMapLoader>();
            }

            loader.Map = definition;
            EditorUtility.SetDirty(loader);

            var sun = SetUpSun(scene, world.transform);
            SetUpCamera(scene, world.transform, definition);
            SetUpSkyAndFog(sun);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] World set up in " + ScenePath);
        }

        /// <summary>Batch mode: set up the scene, then capture the overview.</summary>
        public static void SetUpFromCommandLine()
        {
            SetUp();
            CaptureOverview();
        }

        [MenuItem("Mogul/Capture overview")]
        public static void CaptureOverview() => Capture(Path.Combine("..", "Builds", "TestResults", "overview.png"), 1920, 1080, 0f);

        /// <summary>Renders the Game scene's overview camera, with the base map loaded, to a PNG.</summary>
        public static void Capture(string path, int width, int height, float newSnowCm)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var loader = Object.FindAnyObjectByType<BaseMapLoader>();
            var camera = Find(scene, "Main Camera").GetComponent<Camera>();
            loader.Load();
            Mogul.Presentation.Weather.SnowGlobals.SetNewSnow(newSnowCm);
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[GameScene] Overview captured to {Path.GetFullPath(path)}; map loaded in {loader.LoadSeconds:F2} s");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
                // Throw the loaded map away again: reopen the scene from disk.
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        private static Light SetUpSun(Scene scene, Transform world)
        {
            var go = Find(scene, "Sun") ?? new GameObject("Sun", typeof(Light));
            go.transform.SetParent(world, false);
            // From the south-west at 25° elevation: the light travels north-east and down.
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(25f, 45f, 0f));
            var light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = SunColour;
            light.useColorTemperature = false;
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            EditorUtility.SetDirty(light);
            return light;
        }

        private static void SetUpCamera(Scene scene, Transform world, BaseMapDefinition definition)
        {
            var go = Find(scene, "Main Camera");
            if (go == null)
            {
                go = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
            }

            go.transform.SetParent(world, false);
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = OverviewFieldOfView;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 12000f;
            camera.clearFlags = CameraClearFlags.Skybox;
            go.transform.SetPositionAndRotation(OverviewPosition, Quaternion.Euler(OverviewPitch(definition), 0f, 0f));
            EditorUtility.SetDirty(camera);
        }

        /// <summary>
        /// Looking north, tilted so the summit sits just below the top of the picture; the valley then fills the
        /// lower part of the view (positive = down, as Unity's X rotation).
        /// </summary>
        public static float OverviewPitch(BaseMapDefinition definition)
        {
            var field = definition.LoadHeightField();
            var summit = Vector3.zero;
            var best = float.MinValue;
            for (var z = 0; z < field.SizeZ; z += 4)
            {
                for (var x = 0; x < field.SizeX; x += 4)
                {
                    var altitude = field.Heights[z * field.SizeX + x];
                    if (altitude > best)
                    {
                        best = altitude;
                        summit = new Vector3(x * field.Spacing, altitude - MapAltitude.ValleyFloor, z * field.Spacing);
                    }
                }
            }

            var toSummit = summit - OverviewPosition;
            var up = Mathf.Atan2(toSummit.y, new Vector2(toSummit.x, toSummit.z).magnitude) * Mathf.Rad2Deg;
            return -(up - (OverviewFieldOfView * 0.5f - 5f));
        }

        private static void SetUpSkyAndFog(Light sun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Mogul/GradientSky")) { name = "MogulSky" };
                AssetDatabase.CreateAsset(sky, SkyMaterialPath);
            }

            sky.SetColor("_ZenithColour", Zenith);
            sky.SetColor("_HorizonColour", Horizon);
            sky.SetColor("_GroundColour", BelowHorizon);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Horizon;
            RenderSettings.fogStartDistance = 2500f;
            RenderSettings.fogEndDistance = 12000f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.62f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.42f, 0.44f);
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }

                var child = FindIn(root.transform, name);
                if (child != null)
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        private static Transform FindIn(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }

                var deeper = FindIn(child, name);
                if (deeper != null)
                {
                    return deeper;
                }
            }

            return null;
        }

        private static GameObject Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
