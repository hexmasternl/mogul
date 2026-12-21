using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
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
    /// The service review scene (game-play-build-service-buildings task 4.4): the three service buildings side by
    /// side with their parked vehicles, placed by <see cref="ServiceBuildingPlacement"/> on a gentle valley slope with
    /// their forecourts facing the camera (south, downhill), and in front of them the three vehicles on their own,
    /// side-on. The camera is the default game camera (60° vertical field of view, 42° pitch, 150 m from the
    /// target); a <see cref="BuildingSnowCycle"/> button steps the snow levels in play mode.
    /// Mogul ▸ Services ▸ Build gallery; -executeMethod …ServiceGallery.BuildAndCapture also writes the review
    /// screenshots next to the Blender sources.
    /// </summary>
    public static class ServiceGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/ServiceGallery.unity";
        public const string ReviewFolder = "../art/blender/buildings/services/";
        public const float SlopeDegrees = 2f;
        public static readonly float BaseAltitude = BaseProfile.ValleyFloor + 20f;
        /// <summary>Fronts (+Z in the model) turned to face south, downhill, towards the camera.</summary>
        public const float Yaw = 180f;
        /// <summary>The standalone vehicles face east, so the camera in the south sees their sides.</summary>
        public const float VehicleYaw = 90f;

        /// <summary>The default game camera (art/blender/buildings/services/build_services.py review).</summary>
        public const float CameraDistance = 150f;
        public const float CameraPitch = 42f;
        public const float CameraFieldOfView = 60f;

        private const int SizeX = 161;
        private const int SizeZ = 121;

        /// <summary>Map position of each building, in catalogue order (west to east).</summary>
        public static float2 BuildingSlot(int designIndex) => designIndex switch
        {
            0 => new float2(42f, 78f),
            1 => new float2(72f, 78f),
            _ => new float2(104f, 78f),
        };

        /// <summary>Map position of each standalone vehicle, in catalogue order (west to east).</summary>
        public static float2 VehicleSlot(int kindIndex) => new float2(46f + kindIndex * 26f, 42f);

        /// <summary>What the camera looks at: the middle of the group on the ground.</summary>
        public static float2 Target => new float2(74f, 62f);

        /// <summary>The gallery ground: a gentle slope rising to the north.</summary>
        public static HeightField Field()
        {
            var field = new HeightField(SizeX, SizeZ, 1f);
            var gentle = math.tan(math.radians(SlopeDegrees));
            for (var z = 0; z < SizeZ; z++)
            {
                for (var x = 0; x < SizeX; x++)
                {
                    field[x, z] = BaseAltitude + z * gentle;
                }
            }

            return field;
        }

        [MenuItem("Mogul/Services/Build gallery")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Loaded after the new scene: opening a scene unloads unused assets.
            var set = AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(ServicePrefabBuilder.BuildingSetPath);
            if (set == null || set.Vehicles == null)
            {
                throw new FileNotFoundException("Build the service prefabs first.", ServicePrefabBuilder.BuildingSetPath);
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
            camera.fieldOfView = CameraFieldOfView;
            camera.farClipPlane = 2000f;
            PointCamera(camera, field, CameraDistance);

            new GameObject("Snow cycle").AddComponent<BuildingSnowCycle>();

            var root = new GameObject("Service buildings").transform;
            for (var i = 0; i < ServiceBuildingCatalogue.All.Count; i++)
            {
                var design = ServiceBuildingCatalogue.All[i];
                var view = (ServiceBuildingView)PrefabUtility.InstantiatePrefab(set.Get(design.Id), root);
                view.name = design.Name;
                var result = view.Place(field, BaseProfile, null, BuildingSlot(i), Yaw);
                if (!result.IsValid)
                {
                    throw new System.InvalidOperationException($"{design.Id}: {result.Issue}");
                }

                view.SpawnVehicles(set.Vehicles);
                view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
            }

            var vehicles = new GameObject("Vehicles").transform;
            for (var i = 0; i < ServiceVehicles.All.Count; i++)
            {
                var kind = ServiceVehicles.All[i];
                var vehicle = (ServiceVehicleView)PrefabUtility.InstantiatePrefab(set.Vehicles.Get(kind), vehicles);
                vehicle.name = ServiceVehicles.NameOf(kind);
                var at = VehicleSlot(i);
                vehicle.transform.SetPositionAndRotation(new Vector3(at.x, BaseProfile.ToWorldY(field.AltitudeAt(at.x, at.y)), at.y),
                    Quaternion.Euler(0f, VehicleYaw, 0f));
            }

            // The staff figures (game-art-detail-staff-uniforms 2.3): workers and medics belong with the service buildings.
            StaffGallery.AddLineup(field, Target + new float2(-4f, -14f), 180f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[ServiceGallery] Saved {ScenePath}");
        }

        /// <summary>Builds the gallery and writes the review screenshots at the default camera distance (batch mode).</summary>
        public static void BuildAndCapture()
        {
            // Synchronous shader compilation: a variant still compiling would render with the wrong roof snow.
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Build();
                Shader.SetGlobalVector("_MogulSnowColour", Color.white);
                Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));
                var field = Field();
                SetLevel(BuildingSnowLevel.Moderate);
                Capture("gallery_default_camera_moderate.png", field, CameraDistance);
                SetLevel(BuildingSnowLevel.Heavy);
                Capture("gallery_default_camera_heavy.png", field, CameraDistance);
                SetLevel(BuildingSnowLevel.None);
                Capture("gallery_close_none.png", field, 70f);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        private static void SetLevel(BuildingSnowLevel level)
        {
            foreach (var view in Object.FindObjectsByType<ServiceBuildingView>(FindObjectsInactive.Include))
            {
                view.SetSnowLevelOverride(level);
            }
        }

        /// <summary>The camera on the default pitch, <paramref name="distance"/> from the target, looking north.</summary>
        public static void PointCamera(Camera camera, HeightField field, float distance)
        {
            var target = new Vector3(Target.x, BaseProfile.ToWorldY(field.AltitudeAt(Target.x, Target.y)), Target.y);
            var pitch = Mathf.Deg2Rad * CameraPitch;
            camera.transform.position = target + new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * distance;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position);
        }

        public static void Capture(string file, HeightField field, float distance)
        {
            var camera = Camera.main;
            PointCamera(camera, field, distance);
            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = target;
                using var staff = StaffGallery.CreateRenderer();
                StaffGallery.Draw(staff, camera); // the staff lineup through the visitor renderer
                camera.Render(); // warm-up: the first render after opening a scene can miss a shader variant
                StaffGallery.Draw(staff, camera);
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[ServiceGallery] Captured {path}");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
                PointCamera(camera, field, CameraDistance);
            }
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

            var mesh = new Mesh { name = "Service gallery ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            const string path = "Assets/Mogul/Content/Scenes/Dev/ServiceGalleryGround.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material GroundMaterial()
        {
            // The apartment gallery's snow-white ground material, shared.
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

        /// <summary>For checks: the standalone vehicles in the open gallery scene (not the parked ones).</summary>
        public static IEnumerable<ServiceVehicleView> Standalone(IEnumerable<ServiceVehicleView> all) =>
            all.Where(v => v.GetComponentInParent<ServiceBuildingView>(true) == null);
    }
}
