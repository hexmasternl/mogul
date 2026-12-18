using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// The apartment impostor path (apartment design §6), shared by every building with baked impostors (apartments,
    /// service buildings): each snow level is rendered from five sides into one atlas cell (front, back, top on the
    /// upper row; left, right on the lower row) with LOD0 only, and shown on a 12-triangle box card over the model.
    /// </summary>
    public static class BuildingImpostorBaker
    {
        /// <summary>Sub-views inside a cell: front, back, top on the first row; left, right on the second.</summary>
        private enum Face
        {
            Front,
            Back,
            Top,
            Left,
            Right,
        }

        private static readonly Color Key = new Color(1f, 0f, 1f, 1f);

        /// <summary>A transparent atlas of <paramref name="columns"/> × <paramref name="rows"/> cells.</summary>
        public static Texture2D NewAtlas(int columns, int rows, int cellSize)
        {
            var atlas = new Texture2D(columns * cellSize, rows * cellSize, TextureFormat.RGBA32, false);
            atlas.SetPixels32(Enumerable.Repeat(new Color32(0, 0, 0, 0), atlas.width * atlas.height).ToArray());
            return atlas;
        }

        /// <summary>The bake lighting: one sun, flat ambient and the snow colours.</summary>
        public static void SetUpBakeLighting()
        {
            var light = new GameObject("Bake Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.68f);
            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));
        }

        private static RectInt SubRect(RectInt cell, Face face)
        {
            var w = cell.width / 3;
            var h = cell.height / 2;
            var i = (int)face;
            var col = i < 3 ? i : i - 3;
            var row = i < 3 ? 1 : 0;
            return new RectInt(cell.x + col * w, cell.y + row * h, w, h);
        }

        /// <summary>The camera frame of each box face: viewing direction, up, and the face's width/height axes.</summary>
        private static (Vector3 Forward, Vector3 Up, Vector3 Right, float Width, float Height) Frame(Face face, Bounds box)
        {
            var s = box.size;
            return face switch
            {
                Face.Front => (Vector3.back, Vector3.up, Vector3.left, s.x, s.y),
                Face.Back => (Vector3.forward, Vector3.up, Vector3.right, s.x, s.y),
                Face.Left => (Vector3.right, Vector3.up, Vector3.back, s.z, s.y),
                Face.Right => (Vector3.left, Vector3.up, Vector3.forward, s.z, s.y),
                _ => (Vector3.down, Vector3.forward, Vector3.right, s.x, s.z),
            };
        }

        /// <summary>
        /// Renders <paramref name="root"/> at every snow level into its cell of <paramref name="atlas"/>.
        /// <paramref name="setLevel"/> shows a level (null clears it); <paramref name="impostor"/> is hidden and every
        /// renderer named <c>*_LOD1</c> is switched off while baking.
        /// </summary>
        public static void Bake(GameObject root, Renderer impostor, Action<BuildingSnowLevel?> setLevel,
            Func<BuildingSnowLevel, RectInt> cellOf, Bounds box, Texture2D atlas)
        {
            var camera = new GameObject("Bake Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Key;
            camera.enabled = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            if (impostor != null)
            {
                impostor.enabled = false;
            }

            // Draw LOD0 only while baking.
            var lod1 = root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD1")).ToArray();
            foreach (var r in lod1)
            {
                r.enabled = false;
            }

            try
            {
                foreach (BuildingSnowLevel level in Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    setLevel(level);
                    var cell = cellOf(level);
                    foreach (Face face in Enum.GetValues(typeof(Face)))
                    {
                        var rect = SubRect(cell, face);
                        var (forward, up, _, width, height) = Frame(face, box);
                        camera.transform.SetPositionAndRotation(box.center - forward * 100f, Quaternion.LookRotation(forward, up));
                        camera.orthographicSize = height / 2f;
                        var rt = RenderTexture.GetTemporary(rect.width, rect.height, 24, RenderTextureFormat.ARGB32);
                        camera.targetTexture = rt;
                        camera.aspect = width / height; // after the target, which resets the aspect
                        camera.Render(); // twice: the first render after a material change can miss a shader variant
                        camera.Render();
                        var previous = RenderTexture.active;
                        RenderTexture.active = rt;
                        var read = new Texture2D(rect.width, rect.height, TextureFormat.RGBA32, false);
                        read.ReadPixels(new Rect(0, 0, rect.width, rect.height), 0, 0);
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        RenderTexture.ReleaseTemporary(rt);
                        var pixels = read.GetPixels32();
                        for (var p = 0; p < pixels.Length; p++)
                        {
                            var c = pixels[p];
                            pixels[p] = c.r > 230 && c.g < 40 && c.b > 230 ? new Color32(0, 0, 0, 0) : new Color32(c.r, c.g, c.b, 255);
                        }

                        atlas.SetPixels32(rect.x, rect.y, rect.width, rect.height, pixels);
                        Object.DestroyImmediate(read);
                    }
                }
            }
            finally
            {
                setLevel(null);
                foreach (var r in lod1)
                {
                    r.enabled = true;
                }

                if (impostor != null)
                {
                    impostor.enabled = true;
                }

                Object.DestroyImmediate(camera.gameObject);
            }
        }

        /// <summary>A 12-triangle box over the model whose faces show the baked views of one atlas cell.</summary>
        public static Mesh ImpostorMesh(Bounds box, RectInt cell, int atlasWidth, int atlasHeight)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            void Quad(Face face, Vector3 normal, RectInt rect)
            {
                var (forward, up, right, width, height) = Frame(face, box);
                // The face is the side of the box the camera looked at: opposite its viewing direction.
                var centre = box.center - forward * Vector3.Scale(box.extents, Abs(forward)).magnitude;
                var inset = 0.5f;
                var u0 = (rect.x + inset) / atlasWidth;
                var u1 = (rect.xMax - inset) / atlasWidth;
                var v0 = (rect.y + inset) / atlasHeight;
                var v1 = (rect.yMax - inset) / atlasHeight;
                var start = vertices.Count;
                var corners = new[]
                {
                    centre - right * width / 2 - up * height / 2, centre - right * width / 2 + up * height / 2,
                    centre + right * width / 2 + up * height / 2, centre + right * width / 2 - up * height / 2,
                };
                vertices.AddRange(corners);
                uvs.AddRange(new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) });
                for (var k = 0; k < 4; k++)
                {
                    normals.Add(normal);
                }

                // Clockwise as seen from outside (Unity front faces).
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            Quad(Face.Front, Vector3.forward, SubRect(cell, Face.Front));
            Quad(Face.Back, Vector3.back, SubRect(cell, Face.Back));
            Quad(Face.Left, Vector3.left, SubRect(cell, Face.Left));
            Quad(Face.Right, Vector3.right, SubRect(cell, Face.Right));
            Quad(Face.Top, Vector3.up, SubRect(cell, Face.Top));
            // Bottom: never seen from the game camera; reuses the top view, facing down.
            var top = SubRect(cell, Face.Top);
            var b = vertices.Count;
            var y = box.min.y;
            vertices.AddRange(new[]
            {
                new Vector3(box.min.x, y, box.min.z), new Vector3(box.max.x, y, box.min.z),
                new Vector3(box.max.x, y, box.max.z), new Vector3(box.min.x, y, box.max.z),
            });
            var tu = (top.x + top.width * 0.5f) / atlasWidth;
            var tv = (top.y + top.height * 0.5f) / atlasHeight;
            uvs.AddRange(Enumerable.Repeat(new Vector2(tu, tv), 4));
            normals.AddRange(Enumerable.Repeat(Vector3.down, 4));
            triangles.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>Imports a baked atlas PNG: sRGB, alpha is transparency, mipmaps, clamped.</summary>
        public static void ConfigureAtlasImport(string atlasPath)
        {
            if (AssetImporter.GetAtPath(atlasPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None; // keep the cell grid (a 3-column atlas is 768 px wide)
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        // --- night-light window mask (game-play-building-night-lights design D5) ------------------------------------

        public const string ImpostorShaderName = "Mogul/BuildingImpostor";
        private static readonly int MaskBakeId = Shader.PropertyToID("_MogulNightMaskBake");
        private static readonly int NightMaskId = Shader.PropertyToID("_NightMask");

        /// <summary>The window mask next to an impostor atlas: <c>XImpostors.png</c> → <c>XImpostorsNightMask.png</c>.</summary>
        public static string NightMaskPath(string atlasPath) => atlasPath.Substring(0, atlasPath.Length - 4) + "NightMask.png";

        /// <summary>
        /// Bakes the window mask of existing building prefabs into the same cell layout as their impostor atlas (the
        /// palette shader draws tagged glazing red and the rest black while <c>_MogulNightMaskBake</c> is set), saves it
        /// as <see cref="NightMaskPath"/>, and moves the impostor material onto <see cref="ImpostorShaderName"/> with the
        /// mask. <paramref name="prefabs"/> are in cell-column order; each has an IBuildingSnowView and an "Impostor"
        /// child whose box mesh bounds are the bake box. Returns the number of mask pixels per building.
        /// </summary>
        public static int[] BakeNightMasks(IReadOnlyList<GameObject> prefabs, Func<int, BuildingSnowLevel, RectInt> cellOf,
            int columns, int rows, int cellSize, string atlasPath, string materialPath)
        {
            ShaderUtil.allowAsyncCompilation = false;
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            var mask = NewAtlas(columns, rows, cellSize);
            var lit = new int[prefabs.Count];
            try
            {
                SetUpBakeLighting();
                Shader.SetGlobalFloat(MaskBakeId, 1f);
                for (var i = 0; i < prefabs.Count; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);
                    var view = go.GetComponent<Presentation.Buildings.IBuildingSnowView>();
                    var impostor = go.transform.Find("Impostor").GetComponent<MeshFilter>();
                    var index = i;
                    Bake(go, impostor.GetComponent<Renderer>(), view.SetSnowLevelOverride, level => cellOf(index, level),
                        impostor.sharedMesh.bounds, mask);
                    Object.DestroyImmediate(go);
                }
            }
            finally
            {
                Shader.SetGlobalFloat(MaskBakeId, 0f);
            }

            // Red glazing → white mask, everything else (walls, roofs, background) → black.
            var pixels = mask.GetPixels32();
            for (var p = 0; p < pixels.Length; p++)
            {
                var c = pixels[p];
                var on = c.a > 0 && c.r > 200 && c.g < 60 && c.b < 60;
                pixels[p] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
            }

            for (var i = 0; i < prefabs.Count; i++)
            {
                var cell = cellOf(i, BuildingSnowLevel.None);
                lit[i] = CountOn(pixels, mask.width, cell);
            }

            mask.SetPixels32(pixels);
            var maskPath = NightMaskPath(atlasPath);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", maskPath), mask.EncodeToPNG());
            Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(maskPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material != null)
            {
                UseImpostorShader(material);
                material.SetTexture(NightMaskId, AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(previous))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(previous);
            }

            return lit;
        }

        private static int CountOn(Color32[] pixels, int width, RectInt cell)
        {
            var n = 0;
            for (var y = cell.y; y < cell.yMax; y++)
            {
                for (var x = cell.x; x < cell.xMax; x++)
                {
                    n += pixels[y * width + x].r > 0 ? 1 : 0;
                }
            }

            return n;
        }

        /// <summary>Moves an impostor material onto the night-light impostor shader, keeping atlas, colour and cutoff.</summary>
        public static void UseImpostorShader(Material material)
        {
            var shader = Shader.Find(ImpostorShaderName);
            if (shader == null || material.shader == shader)
            {
                return;
            }

            var atlas = material.GetTexture("_BaseMap");
            var colour = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            var cutoff = material.HasProperty("_Cutoff") ? material.GetFloat("_Cutoff") : 0.5f;
            material.shader = shader;
            material.SetTexture("_BaseMap", atlas);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Cutoff", cutoff);
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
        }

        /// <summary>The unlit alpha-clipped impostor material on <paramref name="atlasPath"/>, created when missing.</summary>
        public static Material EnsureImpostorMaterial(string materialPath, string name, string atlasPath)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            var created = material == null;
            if (created)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            if (created)
            {
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }
    }
}
