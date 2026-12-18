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

        public static string PrefabPath(ApartmentDesign d) => $"{PrefabFolder}Apartment_{d.Size}_{d.Variant}.prefab";

        public static string ModelPath(ApartmentDesign d) => $"{ModelFolder}Apartment_{d.Size}_{d.Variant}.fbx";

        /// <summary>Atlas cell of a design and level: column = catalogue index, row = level.</summary>
        public static RectInt Cell(int designIndex, BuildingSnowLevel level) =>
            new RectInt(designIndex * CellSize, (int)level * CellSize, CellSize, CellSize);

        [MenuItem("Mogul/Apartments/Build prefabs")]
        public static void BuildAll()
        {
            ApartmentContent.EnsureRoofMaterials();
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            Directory.CreateDirectory(PrefabFolder);
            var roofs = Enumerable.Range(0, 4)
                .Select(i => AssetDatabase.LoadAssetAtPath<Material>(ApartmentContent.RoofMaterialPath((BuildingSnowLevel)i))).ToArray();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(Columns, Rows, CellSize);
            var impostorMeshes = new List<Mesh>();
            var entries = new List<ApartmentPrefabSet.Entry>();
            var built = new List<(ApartmentDesign Design, GameObject Root, Bounds Box)>();

            try
            {
                BuildingImpostorBaker.SetUpBakeLighting();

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
                        var mesh = ImpostorMesh(box, Cell(i, (BuildingSnowLevel)level), atlas.width, atlas.height);
                        mesh.name = $"Apartment_{design.Size}_{design.Variant}_Impostor_{(BuildingSnowLevel)level}";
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
            // Heavy snow banks, one per wall side (game-art-detail-apartments 2.7, 4.2): under the cap, LOD0 only.
            var banks = instance.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name.StartsWith(name + BankPrefix)).OrderBy(r => r.name).ToArray();
            foreach (var bank in banks)
            {
                Take(bank.name, cap);
            }

            Object.DestroyImmediate(instance);

            // Converted models keep their imported detail material on the cap (snow kind in the AO colour).
            foreach (var r in new[] { cap0, cap1 }.Where(r => !IsDetail(r.sharedMaterial)))
            {
                r.sharedMaterials = new[] { palette };
            }

            var slot = System.Array.FindIndex(body0.sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof"));
            if (slot >= 0 && IsDetailRoof(body0.sharedMaterials[slot]))
            {
                roofs = BuildingContent.LoadRoofMaterialsFor(body0.sharedMaterials[slot]);
            }

            box = body0.bounds;
            box.Encapsulate(cap0.bounds);
            foreach (var bank in banks)
            {
                box.Encapsulate(bank.bounds);
            }

            impostor.gameObject.AddComponent<MeshFilter>();
            impostor.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var view = root.AddComponent<ApartmentView>();
            view.Configure(design.Id, roofs, new Renderer[] { body0, body1 }, slot, cap.gameObject, poles, palette,
                impostor.GetComponent<MeshFilter>());
            view.ConfigureBanks(banks);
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
            roofs = Enumerable.Range(0, Rows).Select(l => view.RoofMaterial((BuildingSnowLevel)l)).ToArray();
            view.Configure(design.Id, roofs, renderers, view.RoofSlot, cap.gameObject, view.Poles, palette,
                impostor.GetComponent<MeshFilter>(), impostorMeshes);
            view.SetSnowLevelOverride(null);
            cap.gameObject.SetActive(false); // Moderate at the start of a game

            var group = root.TryGetComponent<LODGroup>(out var existing) ? existing : root.AddComponent<LODGroup>();
            var name = root.name;
            Renderer R(Transform parent, string n) => parent.Find(n).GetComponent<Renderer>();
            group.SetLODs(new[]
            {
                new LOD(LodHeights[0], new[] { R(body, name + "_LOD0"), R(cap, name + "_SnowCap_LOD0") }.Concat(view.SnowBanks).ToArray()),
                new LOD(LodHeights[1], new[] { R(body, name + "_LOD1"), R(cap, name + "_SnowCap_LOD1") }),
                new LOD(LodHeights[2], new Renderer[] { impostor.GetComponent<MeshRenderer>() }),
            });
            group.RecalculateBounds();
        }

        /// <summary>The name prefix (after the design name) of the bank objects in the FBX.</summary>
        public const string BankPrefix = "_SnowCap_Bank";

        private static bool IsDetail(Material m) => m != null && m.shader != null && m.shader.name == Import.ModelImport.DetailShaderName;

        private static bool IsDetailRoof(Material m) => m != null && m.shader != null && m.shader.name == BuildingContent.RoofDetailShader;

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // --- impostor baking (the shared apartment impostor path, BuildingImpostorBaker) ----------------------------

        private static void Bake(ApartmentView view, int designIndex, Bounds box, Texture2D atlas) =>
            BuildingImpostorBaker.Bake(view.gameObject, view.Impostor != null ? view.Impostor.GetComponent<Renderer>() : null,
                view.SetSnowLevelOverride, level => Cell(designIndex, level), box, atlas);

        private static Mesh ImpostorMesh(Bounds box, RectInt cell, int atlasWidth, int atlasHeight) =>
            BuildingImpostorBaker.ImpostorMesh(box, cell, atlasWidth, atlasHeight);

        private static void ConfigureAtlasImport() => BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);

        private static Material EnsureImpostorMaterial() =>
            BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "ApartmentImpostor", AtlasPath);
    }
}
