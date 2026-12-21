using System.Collections.Generic;
using System.IO;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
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
    /// Review captures of a ski garden with its instructors and the ski school (assets-ski-school task 5.4), made the
    /// way the service gallery makes its captures: an unsaved scene with a snow-white ground over a synthetic 12 %
    /// slope with ripples, a game session on that field, the garden and school built through their session commands
    /// and shown by the game's own presenters (<see cref="SkiSchoolPresenter"/>, <see cref="SkiInstructorPresenter"/>),
    /// two hires so 5 instructors stand in the garden, rendered at 1920 × 1080 into art/blender/services/ski-school/.
    /// Batch mode: -executeMethod Mogul.Editor.Buildings.SkiSchoolGallery.Capture.
    /// </summary>
    public static class SkiSchoolGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ReviewFolder = "../art/blender/services/ski-school/";
        public static readonly float BaseAltitude = BaseProfile.ValleyFloor + 20f;
        public const float Gradient = 0.12f;
        private const int Size = 201;

        public static readonly float2 GardenCentre = new float2(100f, 110f);
        public static readonly float2 SchoolCentre = new float2(122f, 72f);

        /// <summary>Where the staff lineup starts (game-art-detail-staff-uniforms 2.3).</summary>
        public static readonly float2 StaffLineupAt = new float2(70f, 92f);

        private static Mogul.Presentation.Visitors.VisitorRenderer _staff;

        public static HeightField Field()
        {
            var field = new HeightField(Size, Size, 1f);
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    field[x, z] = BaseAltitude + z * Gradient + 0.5f * math.sin(x / 9f) + 0.35f * math.sin(z / 7f);
                }
            }

            return field;
        }

        [MenuItem("Mogul/Services/Capture ski school review")]
        public static void Capture()
        {
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            _staff = StaffGallery.CreateRenderer();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var set = AssetDatabase.LoadAssetAtPath<SkiSchoolPrefabSet>(SkiSchoolPrefabBuilder.PrefabSetPath);
                if (set == null)
                {
                    throw new FileNotFoundException("Build the ski school prefabs first.", SkiSchoolPrefabBuilder.PrefabSetPath);
                }

                var field = Field();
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
                camera.fieldOfView = 60f;
                camera.farClipPlane = 2000f;
                Shader.SetGlobalVector("_MogulSnowColour", Color.white);
                Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));

                var session = GameSession.FromMap(field, new MapCover());
                var root = new GameObject("Ski school");
                var presenter = root.AddComponent<SkiSchoolPresenter>();
                presenter.Prefabs = set;
                presenter.Attach(session);
                var instructors = root.AddComponent<SkiInstructorPresenter>();
                instructors.Attach(session);

                var garden = new BuildSkiGardenCommand(GardenCentre, 0f).Execute(session);
                if (!garden.Built)
                {
                    throw new System.InvalidOperationException($"garden: {garden.Placement.Issue}");
                }

                var schoolAt = SchoolCentre;
                for (var dx = 0f; dx < 60f && !session.CheckSkiSchool(schoolAt, 0f).IsValid; dx += 2f)
                {
                    schoolAt = SchoolCentre + new float2(dx, -dx * 0.25f);
                }

                var school = new BuildSkiSchoolCommand(schoolAt, 0f).Execute(session);
                if (!school.Built)
                {
                    throw new System.InvalidOperationException($"school: {school.Placement.Issue}");
                }

                new HireInstructorCommand(school.School.Id).Execute(session);
                new HireInstructorCommand(school.School.Id).Execute(session);

                // All six staff figures (game-art-detail-staff-uniforms 2.3) left of the garden, facing down the slope.
                StaffGallery.AddLineup(field, StaffLineupAt, 180f, root.transform);

                foreach (var level in new[] { BuildingSnowLevel.Moderate, BuildingSnowLevel.Heavy })
                {
                    foreach (var view in presenter.Gardens)
                    {
                        view.SetSnowLevelOverride(level);
                    }

                    foreach (var view in presenter.Schools)
                    {
                        view.SetSnowLevelOverride(level);
                    }

                    // From down the slope, south-west: the garden's bottom entrance, the instructors and the school.
                    Render(camera, field, new float2(110f, 85f), 85f, 38f, -20f, $"ski_school_review_{level.ToString().ToLowerInvariant()}.png");
                }

                // Close on the instructors in the garden's bottom row.
                Render(camera, field, SkiGardenPlacement.ToWorld(GardenCentre, 0f, new float2(-2f, -17f)), 16f, 25f, -10f, "ski_school_instructors_close.png");
                Render(camera, field, StaffLineupAt + new float2(3.5f, 0f), 11f, 18f, 0f, "staff_lineup_close.png");
                Debug.Log($"[SkiSchoolGallery] {instructors.FigureCount} instructors shown");
            }
            finally
            {
                _staff?.Dispose();
                _staff = null;
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        private static void Render(Camera camera, HeightField field, float2 at, float distance, float pitchDegrees, float yawDegrees, string file)
        {
            var target = new Vector3(at.x, BaseProfile.ToWorldY(field.AltitudeAt(at.x, at.y)), at.y);
            camera.transform.position = target + Quaternion.Euler(pitchDegrees, yawDegrees, 0f) * Vector3.back * distance;
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position);
            const int width = 1920;
            const int height = 1080;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = rt;
                StaffGallery.Draw(_staff, camera); // staff anchors (instructors, the staff lineup) through the visitor renderer
                camera.Render();
                StaffGallery.Draw(_staff, camera);
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReviewFolder, file));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[SkiSchoolGallery] Captured {path}");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
            }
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

            var mesh = new Mesh { name = "Ski school gallery ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
