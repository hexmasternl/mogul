using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the 8 apartment prefabs from the Blender exports (apartment design §6, tasks 5.2–5.3):
    /// root (ApartmentView, LODGroup at 25% / 4%) with Body, SnowCap_Heavy, Poles and Impostor children; bakes the
    /// impostors of every design at every snow level into one 8 × 4 atlas, with one 12-triangle box card per level;
    /// and writes the ApartmentPrefabSet that maps catalogue ids to prefabs.
    /// Run from Mogul ▸ Apartments ▸ Build prefabs, or -executeMethod Mogul.Editor.Buildings.ApartmentPrefabBuilder.BuildAll.
    /// </summary>
    public static class ApartmentPrefabBuilder
    {
        public const string ModelFolder = "Assets/Mogul/Content/Models/Buildings/Apartments/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/Apartments/";
        public const string PrefabSetPath = PrefabFolder + "ApartmentPrefabSet.asset";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/ApartmentImpostors.png";
        public const string ImpostorMeshesPath = ModelFolder + "ApartmentImpostors.asset";
        public const string ImpostorMaterialPath = ApartmentContent.MaterialsFolder + "ApartmentImpostor.mat";
        public const string PaletteMaterialPath = "Assets/Mogul/Content/Materials/MogulPalette.mat";

        /// <summary>Screen-relative heights: LOD0 above 25%, LOD1 above 4%, impostor until culled.</summary>
        public static readonly float[] LodHeights = { 0.25f, 0.04f, 0.0015f };

        public const int CellSize = 256;
        public const int Columns = 8; // designs
        public const int Rows = 4;    // snow levels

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

        public static string PrefabPath(ApartmentDesign d) => $"{PrefabFolder}Apartment_{d.Size}_{d.Variant}.prefab";

        public static string ModelPath(ApartmentDesign d) => $"{ModelFolder}Apartment_{d.Size}_{d.Variant}.fbx";

        /// <summary>Atlas cell of a design and level: column = catalogue index, row = level.</summary>
        public static RectInt Cell(int designIndex, ApartmentSnowLevel level) =>
            new RectInt(designIndex * CellSize, (int)level * CellSize, CellSize, CellSize);

        [MenuItem("Mogul/Apartments/Build prefabs")]
        public static void BuildAll()
        {
            ApartmentContent.EnsureRoofMaterials();
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            Directory.CreateDirectory(PrefabFolder);
            var roofs = Enumerable.Range(0, 4)
                .Select(i => AssetDatabase.LoadAssetAtPath<Material>(ApartmentContent.RoofMaterialPath((ApartmentSnowLevel)i))).ToArray();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = new Texture2D(Columns * CellSize, Rows * CellSize, TextureFormat.RGBA32, false);
            atlas.SetPixels32(Enumerable.Repeat(new Color32(0, 0, 0, 0), atlas.width * atlas.height).ToArray());
            var impostorMeshes = new List<Mesh>();
            var entries = new List<ApartmentPrefabSet.Entry>();
            var built = new List<(ApartmentDesign Design, GameObject Root, Bounds Box)>();

            try
            {
                var light = new GameObject("Bake Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.68f);
                Shader.SetGlobalVector("_MogulSnowColour", Color.white);
                Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));

                for (var i = 0; i < ApartmentCatalogue.All.Count; i++)
                {
                    var design = ApartmentCatalogue.All[i];
                    var root = Assemble(design, roofs, palette, out var box);
                    built.Add((design, root, box));
                    Bake(root.GetComponent<ApartmentView>(), i, box, atlas);
                    root.SetActive(false);
                }

                // Atlas: keyed background becomes transparent; saved as a PNG next to the palette.
                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                ConfigureAtlasImport();
                var impostorMaterial = EnsureImpostorMaterial();

                // One box card per design and level, all stored as sub-assets of one mesh asset.
                if (AssetDatabase.LoadAssetAtPath<Object>(ImpostorMeshesPath) != null)
                {
                    AssetDatabase.DeleteAsset(ImpostorMeshesPath);
                }

                for (var i = 0; i < built.Count; i++)
                {
                    var (design, root, box) = built[i];
                    var meshes = new Mesh[4];
                    for (var level = 0; level < 4; level++)
                    {
                        var mesh = ImpostorMesh(box, Cell(i, (ApartmentSnowLevel)level), atlas.width, atlas.height);
                        mesh.name = $"Apartment_{design.Size}_{design.Variant}_Impostor_{(ApartmentSnowLevel)level}";
                        if (impostorMeshes.Count == 0)
                        {
                            AssetDatabase.CreateAsset(mesh, ImpostorMeshesPath);
                        }
                        else
                        {
                            AssetDatabase.AddObjectToAsset(mesh, ImpostorMeshesPath);
                        }

                        impostorMeshes.Add(mesh);
                        meshes[level] = mesh;
                    }

                    root.SetActive(true);
                    FinishPrefab(design, root, roofs, palette, impostorMaterial, meshes);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(design));
                    entries.Add(new ApartmentPrefabSet.Entry { DesignId = design.Id, Prefab = prefab.GetComponent<ApartmentView>() });
                }

                var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(PrefabSetPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<ApartmentPrefabSet>();
                    AssetDatabase.CreateAsset(set, PrefabSetPath);
                }

                set.Entries = entries.ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Object.DestroyImmediate(atlas);
                if (!string.IsNullOrEmpty(previous))
                {
                    EditorSceneManager.OpenScene(previous);
                }
                else
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }

                _ = scene;
            }
        }

        /// <summary>Root with Body, SnowCap_Heavy, Poles and Impostor; the view is configured without impostor meshes yet.</summary>
        private static GameObject Assemble(ApartmentDesign design, Material[] roofs, Material palette, out Bounds box)
        {
            var name = $"Apartment_{design.Size}_{design.Variant}";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design));
            if (model == null)
            {
                throw new FileNotFoundException("Apartment model is missing; export it from Blender first.", ModelPath(design));
            }

            var instance = (GameObject)Object.Instantiate(model);
            var root = new GameObject(name);
            var body = Child(root.transform, "Body");
            var cap = Child(root.transform, "SnowCap_Heavy");
            var poles = Child(root.transform, "Poles");
            var impostor = Child(root.transform, "Impostor");

            Transform Take(string objectName, Transform parent)
            {
                var t = instance.GetComponentsInChildren<Transform>(true).First(x => x.name == objectName);
                t.SetParent(parent, false);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one;
                return t;
            }

            var body0 = Take(name + "_LOD0", body).GetComponent<MeshRenderer>();
            var body1 = Take(name + "_LOD1", body).GetComponent<MeshRenderer>();
            var cap0 = Take(name + "_SnowCap_LOD0", cap).GetComponent<MeshRenderer>();
            var cap1 = Take(name + "_SnowCap_LOD1", cap).GetComponent<MeshRenderer>();
            Object.DestroyImmediate(instance);

            foreach (var r in new[] { cap0, cap1 })
            {
                r.sharedMaterials = new[] { palette };
            }

            var slot = System.Array.FindIndex(body0.sharedMaterials, m => m != null && m.name.StartsWith("ApartmentRoof_"));
            box = body0.bounds;
            box.Encapsulate(cap0.bounds);

            impostor.gameObject.AddComponent<MeshFilter>();
            impostor.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var view = root.AddComponent<ApartmentView>();
            view.Configure(design.Id, roofs, new Renderer[] { body0, body1 }, slot, cap.gameObject, poles, palette,
                impostor.GetComponent<MeshFilter>());
            return root;
        }

        private static void FinishPrefab(ApartmentDesign design, GameObject root, Material[] roofs, Material palette,
            Material impostorMaterial, Mesh[] impostorMeshes)
        {
            var view = root.GetComponent<ApartmentView>();
            var body = root.transform.Find("Body");
            var cap = root.transform.Find("SnowCap_Heavy");
            var impostor = root.transform.Find("Impostor");
            impostor.GetComponent<MeshRenderer>().sharedMaterial = impostorMaterial;
            var renderers = view.RoofRenderers.ToArray();
            view.Configure(design.Id, roofs, renderers, view.RoofSlot, cap.gameObject, view.Poles, palette,
                impostor.GetComponent<MeshFilter>(), impostorMeshes);
            view.SetSnowLevelOverride(null);
            cap.gameObject.SetActive(false); // Moderate at the start of a game

            var group = root.TryGetComponent<LODGroup>(out var existing) ? existing : root.AddComponent<LODGroup>();
            var name = root.name;
            Renderer R(Transform parent, string n) => parent.Find(n).GetComponent<Renderer>();
            group.SetLODs(new[]
            {
                new LOD(LodHeights[0], new[] { R(body, name + "_LOD0"), R(cap, name + "_SnowCap_LOD0") }),
                new LOD(LodHeights[1], new[] { R(body, name + "_LOD1"), R(cap, name + "_SnowCap_LOD1") }),
                new LOD(LodHeights[2], new Renderer[] { impostor.GetComponent<MeshRenderer>() }),
            });
            group.RecalculateBounds();
        }

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // --- impostor baking ---------------------------------------------------------------------------------------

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

        private static void Bake(ApartmentView view, int designIndex, Bounds box, Texture2D atlas)
        {
            var camera = new GameObject("Bake Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Key;
            camera.enabled = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            var impostor = view.Impostor != null ? view.Impostor.GetComponent<Renderer>() : null;
            if (impostor != null)
            {
                impostor.enabled = false;
            }

            // Draw LOD0 only while baking.
            var lod1 = view.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD1")).ToArray();
            foreach (var r in lod1)
            {
                r.enabled = false;
            }

            try
            {
                foreach (ApartmentSnowLevel level in System.Enum.GetValues(typeof(ApartmentSnowLevel)))
                {
                    view.SetSnowLevelOverride(level);
                    var cell = Cell(designIndex, level);
                    foreach (Face face in System.Enum.GetValues(typeof(Face)))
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
                view.SetSnowLevelOverride(null);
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
        private static Mesh ImpostorMesh(Bounds box, RectInt cell, int atlasWidth, int atlasHeight)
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

        private static void ConfigureAtlasImport()
        {
            if (AssetImporter.GetAtPath(AtlasPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static Material EnsureImpostorMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ImpostorMaterialPath);
            var created = material == null;
            if (created)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "ApartmentImpostor" };
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            if (created)
            {
                AssetDatabase.CreateAsset(material, ImpostorMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }
    }
}
