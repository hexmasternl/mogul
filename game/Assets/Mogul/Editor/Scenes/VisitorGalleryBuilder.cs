using System.IO;
using System.Linq;
using Mogul.Presentation.Visitors;
using Mogul.Tools.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Builds VisitorGallery.unity (assets-visitor-characters task 6.1): a snow ground, the <see cref="VisitorGallery"/>
    /// grid (20 characters × 11 poses, facing south towards the camera), a Quad chair (bar down) and a ridden T-bar
    /// carrier with riders, the skier/boarder pair 300 m away on its own, and a UIDocument on the Mogul panel settings
    /// (token theme) for the "Randomise colours" panel. Mogul ▸ Visitors ▸ Build gallery;
    /// -executeMethod Mogul.Editor.Scenes.VisitorGalleryBuilder.BuildAndCapture also writes the review screenshots to
    /// art/blender/characters/visitors/.
    /// </summary>
    public static class VisitorGalleryBuilder
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/VisitorGallery.unity";
        public const string ReviewFolder = "../art/blender/characters/visitors/";
        private const string VisitorFolder = "Assets/Mogul/Content/Models/Characters/Visitors/";

        /// <summary>The game's default view: 450 m out, pitch about 32° there (25° at 40 m to 55° at 1,800 m), 50° field of view.</summary>
        public const float GameDistance = 450f;
        public const float GamePitch = 32f;
        public const float GameFieldOfView = 50f;

        public static readonly Vector3 ChairGrip = new(-6f, 3.4f, 8f);
        public static readonly Vector3 TBarOrigin = new(-6f, VisitorAttachPoints.TBarBarBelowOrigin + VisitorAttachPoints.TBarRidingHeight, 20f);
        public static readonly Vector3 PairAt = new(15f, 0f, -300f);

        [MenuItem("Mogul/Visitors/Build gallery")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(15f, 0f, -150f);
            ground.transform.localScale = new Vector3(120f, 1f, 120f);
            ground.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Scenes/Dev/ApartmentGalleryGround.mat");
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.75f, 0.88f);
            camera.fieldOfView = GameFieldOfView;
            camera.farClipPlane = 3000f;
            Point(camera, new Vector3(12f, 0f, 14f), 40f, 35f, 0f);
            camera.gameObject.AddComponent<DevFreeCamera>();

            var chair = Part("Quad chair (bar down)", "Assets/Mogul/Content/Models/Lifts/Chair/ChairLift_Quad_Chair_BarDown.fbx", ChairGrip);
            var tBar = Part("T-bar carrier (ridden)", "Assets/Mogul/Content/Models/Lifts/Tow/TowLift_TBar_CarrierRidden.fbx", TBarOrigin);
            var pair = new GameObject("Skier and boarder pair").transform;
            pair.position = PairAt;

            var root = new GameObject("Visitor gallery");
            var document = root.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Mogul/UI/Resources/MogulPanelSettings.asset");
            var gallery = root.AddComponent<VisitorGallery>();
            gallery.Set = AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(VisitorFolder + "VisitorCharacterSet.asset");
            gallery.Material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/Visitor.mat");
            gallery.Cull = AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Mogul/Presentation/Shaders/VisitorCull.compute");
            gallery.Chair = chair;
            gallery.TBar = tBar;
            gallery.Pair = pair;
            gallery.Rebuild();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[VisitorGallery] Saved {ScenePath} with {gallery.Count} visitors");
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
                var gallery = Object.FindAnyObjectByType<VisitorGallery>();
                var camera = Camera.main;
                var rows = VisitorGallery.Poses.Length * VisitorGallery.RowSpacing;
                var width = 20 * VisitorGallery.ColumnSpacing;

                Point(camera, new Vector3(width * 0.5f - 4f, 0f, rows * 0.45f), 46f, 38f, 0f);
                Capture(gallery, camera, "visitors_gallery_overview.png");
                // The first rows close: standing with gear, walking, resting; women left, men right.
                Point(camera, new Vector3(width * 0.25f, 0.9f, 2.5f), 14f, 14f, 0f);
                Capture(gallery, camera, "visitors_gallery_women_close.png");
                Point(camera, new Vector3(width * 0.75f, 0.9f, 2.5f), 14f, 14f, 0f);
                Capture(gallery, camera, "visitors_gallery_men_close.png");
                // Lift and run rows close.
                Point(camera, new Vector3(width * 0.5f, 0.9f, 7f * VisitorGallery.RowSpacing), 20f, 22f, 0f);
                Capture(gallery, camera, "visitors_gallery_lift_and_run_rows.png");
                // The chair and T-bar riders, from the front-left.
                Point(camera, new Vector3(ChairGrip.x, 1.2f, 14f), 11f, 15f, 35f);
                Capture(gallery, camera, "visitors_gallery_lifts.png");
                // Skier and boarder at the default game camera distance, and at two closer zooms.
                foreach (var distance in new[] { GameDistance, 150f, 60f })
                {
                    Point(camera, PairAt, distance, GamePitch, 0f);
                    Capture(gallery, camera, $"visitors_gallery_pair_{distance:0}m.png");
                }

                var before = gallery.Items.Select(i => i.Colours).ToArray();
                gallery.Randomise();
                var changed = gallery.Items.Where((item, i) => item.Colours != before[i]).Count();
                Debug.Log($"[VisitorGallery] Randomise changed the colours of {changed} of {before.Length} visitors");
                Point(camera, new Vector3(width * 0.5f - 4f, 0f, rows * 0.45f), 46f, 38f, 0f);
                Capture(gallery, camera, "visitors_gallery_overview_randomised.png");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        private static Transform Part(string name, string fbx, Vector3 at)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var lod0 = model.GetComponentsInChildren<MeshFilter>().First(f => f.sharedMesh.name.EndsWith("LOD0", System.StringComparison.Ordinal));
            var part = new GameObject(name);
            part.AddComponent<MeshFilter>().sharedMesh = lod0.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = lod0.GetComponent<MeshRenderer>().sharedMaterials;
            // Turned to face south, towards the gallery camera: riders face the part's +Z.
            part.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
            return part.transform;
        }

        private static void Point(Camera camera, Vector3 target, float distance, float pitch, float heading)
        {
            camera.transform.position = target + Quaternion.Euler(pitch, heading, 0f) * Vector3.back * distance;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position);
        }

        private static void Capture(VisitorGallery gallery, Camera camera, string file)
        {
            const int width = 1920;
            const int height = 1080;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = rt;
                gallery.DrawFor(camera, 1f);
                camera.Render();
                gallery.DrawFor(camera, 1f);
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[VisitorGallery] Captured {path}");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
            }
        }
    }
}
