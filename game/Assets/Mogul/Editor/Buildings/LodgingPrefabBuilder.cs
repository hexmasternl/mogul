using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the nine lodging prefabs from the Blender exports (art/blender/buildings/lodging/build_lodging.py;
    /// game-play-chalets-guesthouses-hostels tasks 3.1–3.3, lodging-models spec), as <see cref="ApartmentPrefabBuilder"/>
    /// does for apartments: root (LodgingModelView, LODGroup at 25% / 4%) with Body, SnowCap_Heavy, Poles and Impostor
    /// children; the roof submesh is the slot whose material is a <c>BuildingRoof_*</c>; the impostors of every design
    /// at every snow level are baked into one 9 × 4 atlas through <see cref="BuildingImpostorBaker"/>. Writes the
    /// LodgingPrefabSet keyed by design id. The designs are listed here by id (the lodging catalogue is built
    /// separately, task 1.1), with the footprint, levels and triangle budget the specs give them.
    /// Run from Mogul ▸ Accommodation ▸ Build lodging prefabs, or
    /// -executeMethod Mogul.Editor.Buildings.LodgingPrefabBuilder.BuildAll.
    /// </summary>
    public static class LodgingPrefabBuilder
    {
        public const string ModelFolder = "Assets/Mogul/Content/Models/Buildings/Lodging/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/Lodging/";
        public const string SetPath = PrefabFolder + "LodgingPrefabSet.asset";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/LodgingImpostors.png";
        public const string ImpostorMeshesPath = ModelFolder + "LodgingImpostors.asset";
        public const string ImpostorMaterialPath = BuildingContent.MaterialsFolder + "LodgingImpostor.mat";
        public const string PaletteMaterialPath = ApartmentPrefabBuilder.PaletteMaterialPath;

        /// <summary>LOD0 above 25%, LOD1 above 4%, impostor until culled (as apartments).</summary>
        public static readonly float[] LodHeights = ApartmentPrefabBuilder.LodHeights;

        public const int CellSize = ApartmentPrefabBuilder.CellSize;
        public const int Columns = 9; // designs
        public const int Rows = 4;    // snow levels

        /// <summary>One lodging design as the specs give it (lodging-catalogue: footprint and levels; lodging-models: budget).</summary>
        public readonly struct Design
        {
            public Design(string id, string modelName, Vector2 footprintM, int levels, int triangleBudget)
            {
                Id = id;
                ModelName = modelName;
                FootprintM = footprintM;
                Levels = levels;
                TriangleBudget = triangleBudget;
            }

            public string Id { get; }

            public string ModelName { get; }

            /// <summary>Width (local X) × depth (local Z) in metres, excluding roof overhangs.</summary>
            public Vector2 FootprintM { get; }

            public int Levels { get; }

            /// <summary>Detailed level including the Heavy snow cap; LOD1 must stay within 30 % of it.</summary>
            public int TriangleBudget { get; }
        }

        /// <summary>The nine designs in catalogue order (chalets, guesthouses, hostels; Small, Medium, Large).</summary>
        public static readonly IReadOnlyList<Design> Designs = new[]
        {
            new Design("chalet.small", "Lodging_Chalet_Small", new Vector2(10f, 8f), 2, 10000),
            new Design("chalet.medium", "Lodging_Chalet_Medium", new Vector2(12f, 9f), 2, 14000),
            new Design("chalet.large", "Lodging_Chalet_Large", new Vector2(14f, 11f), 3, 20000),
            new Design("guesthouse.small", "Lodging_Guesthouse_Small", new Vector2(12f, 10f), 2, 10000),
            new Design("guesthouse.medium", "Lodging_Guesthouse_Medium", new Vector2(14f, 11f), 3, 14000),
            new Design("guesthouse.large", "Lodging_Guesthouse_Large", new Vector2(18f, 12f), 3, 20000),
            new Design("hostel.small", "Lodging_Hostel_Small", new Vector2(14f, 10f), 2, 10000),
            new Design("hostel.medium", "Lodging_Hostel_Medium", new Vector2(18f, 12f), 3, 14000),
            new Design("hostel.large", "Lodging_Hostel_Large", new Vector2(24f, 12f), 4, 20000),
        };

        /// <summary>The design with <paramref name="designId"/>.</summary>
        public static Design Get(string designId)
        {
            foreach (var d in Designs)
            {
                if (d.Id == designId)
                {
                    return d;
                }
            }

            throw new System.ArgumentException($"No lodging design '{designId}'.", nameof(designId));
        }

        public static string ModelPath(string designId) => $"{ModelFolder}{Get(designId).ModelName}.fbx";

        public static string PrefabPath(string designId) => $"{PrefabFolder}{Get(designId).ModelName}.prefab";

        /// <summary>Atlas cell of a design and level: column = design index, row = level.</summary>
        public static RectInt Cell(int designIndex, BuildingSnowLevel level) =>
            new RectInt(designIndex * CellSize, (int)level * CellSize, CellSize, CellSize);

        [MenuItem("Mogul/Accommodation/Build lodging prefabs")]
        public static void BuildAll()
        {
            BuildingContent.EnsureRoofMaterials();
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            Directory.CreateDirectory(PrefabFolder);
            var roofs = BuildingContent.LoadRoofMaterials();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(Columns, Rows, CellSize);
            var entries = new List<LodgingPrefabSet.Entry>();
            var built = new List<(Design Design, GameObject Root, Bounds Box)>();

            try
            {
                BuildingImpostorBaker.SetUpBakeLighting();
                for (var i = 0; i < Designs.Count; i++)
                {
                    var design = Designs[i];
                    var root = Assemble(design, roofs, palette, out var box);
                    built.Add((design, root, box));
                    var view = root.GetComponent<LodgingModelView>();
                    var index = i;
                    BuildingImpostorBaker.Bake(root, view.Impostor.GetComponent<Renderer>(), view.SetSnowLevelOverride,
                        level => Cell(index, level), box, atlas);
                    root.SetActive(false);
                }

                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);
                var impostorMaterial = BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "LodgingImpostor", AtlasPath);

                if (AssetDatabase.LoadAssetAtPath<Object>(ImpostorMeshesPath) != null)
                {
                    AssetDatabase.DeleteAsset(ImpostorMeshesPath);
                }

                var first = true;
                for (var i = 0; i < built.Count; i++)
                {
                    var (design, root, box) = built[i];
                    var meshes = new Mesh[4];
                    for (var level = 0; level < 4; level++)
                    {
                        var mesh = BuildingImpostorBaker.ImpostorMesh(box, Cell(i, (BuildingSnowLevel)level), atlas.width, atlas.height);
                        mesh.name = $"{design.ModelName}_Impostor_{(BuildingSnowLevel)level}";
                        if (first)
                        {
                            AssetDatabase.CreateAsset(mesh, ImpostorMeshesPath);
                            first = false;
                        }
                        else
                        {
                            AssetDatabase.AddObjectToAsset(mesh, ImpostorMeshesPath);
                        }

                        meshes[level] = mesh;
                    }

                    root.SetActive(true);
                    FinishPrefab(design, root, impostorMaterial, meshes);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(design.Id));
                    entries.Add(new LodgingPrefabSet.Entry { DesignId = design.Id, Prefab = prefab.GetComponent<LodgingModelView>() });
                }

                var set = AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>(SetPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<LodgingPrefabSet>();
                    AssetDatabase.CreateAsset(set, SetPath);
                }

                set.Entries = entries.ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                foreach (var (_, root, _) in built)
                {
                    Object.DestroyImmediate(root);
                }

                Object.DestroyImmediate(atlas);
                if (!string.IsNullOrEmpty(previous))
                {
                    EditorSceneManager.OpenScene(previous);
                }
                else
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
        }

        /// <summary>Root with Body, SnowCap_Heavy, Poles and Impostor; the view is configured without impostor meshes yet.</summary>
        private static GameObject Assemble(Design design, Material[] roofs, Material palette, out Bounds box)
        {
            var name = design.ModelName;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design.Id));
            if (model == null)
            {
                throw new FileNotFoundException("Lodging model is missing; export it from Blender first.", ModelPath(design.Id));
            }

            var instance = (GameObject)Object.Instantiate(model);
            var root = new GameObject(name);
            var body = Child(root.transform, "Body");
            var cap = Child(root.transform, "SnowCap_Heavy");
            var poles = Child(root.transform, "Poles");
            var impostor = Child(root.transform, "Impostor");

            var body0 = Take(instance, name + "_LOD0", body).GetComponent<MeshRenderer>();
            var body1 = Take(instance, name + "_LOD1", body).GetComponent<MeshRenderer>();
            var cap0 = Take(instance, name + "_SnowCap_LOD0", cap).GetComponent<MeshRenderer>();
            var cap1 = Take(instance, name + "_SnowCap_LOD1", cap).GetComponent<MeshRenderer>();
            // Heavy snow banks, one per wall side (game-art-detail-lodging 4.1): under the cap, LOD0 only.
            var banks = instance.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name.StartsWith(name + ApartmentPrefabBuilder.BankPrefix)).OrderBy(r => r.name).ToArray();
            foreach (var bank in banks)
            {
                Take(instance, bank.name, cap);
            }

            Object.DestroyImmediate(instance);

            foreach (var r in new[] { cap0, cap1 })
            {
                // Converted models keep their imported detail material on the cap (snow kind in the AO colour).
                if (!IsDetail(r.sharedMaterial))
                {
                    r.sharedMaterials = new[] { palette };
                }

                // A thin layer on the roof: its shadow is hidden under the roof's own (as hotels and retail).
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            var slot = System.Array.FindIndex(body0.sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof"));
            if (slot < 0)
            {
                throw new System.InvalidOperationException($"{name} has no BuildingRoof* slot; check the FBX import remap.");
            }

            if (IsDetailRoof(body0.sharedMaterials[slot]))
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

            var view = root.AddComponent<LodgingModelView>();
            view.Configure(design.Id, roofs, new Renderer[] { body0, body1 }, slot, cap.gameObject, poles, palette,
                impostor.GetComponent<MeshFilter>());
            view.ConfigureBanks(banks, design.FootprintM);
            return root;
        }

        private static bool IsDetail(Material m) => m != null && m.shader != null && m.shader.name == Import.ModelImport.DetailShaderName;

        private static bool IsDetailRoof(Material m) => m != null && m.shader != null && m.shader.name == BuildingContent.RoofDetailShader;

        private static void FinishPrefab(Design design, GameObject root, Material impostorMaterial, Mesh[] impostorMeshes)
        {
            var view = root.GetComponent<LodgingModelView>();
            var body = root.transform.Find("Body");
            var cap = root.transform.Find("SnowCap_Heavy");
            var impostor = root.transform.Find("Impostor");
            impostor.GetComponent<MeshRenderer>().sharedMaterial = impostorMaterial;
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            var roofs = Enumerable.Range(0, Rows).Select(l => view.RoofMaterial((BuildingSnowLevel)l)).ToArray();
            view.Configure(design.Id, roofs, view.RoofRenderers.ToArray(), view.RoofSlot,
                cap.gameObject, view.Poles, palette, impostor.GetComponent<MeshFilter>(), impostorMeshes);
            view.SetSnowLevelOverride(null);
            view.SetSnowLevel(BuildingSnowLevel.Moderate);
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

        private static Transform Take(GameObject instance, string objectName, Transform parent)
        {
            var t = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == objectName);
            if (t == null)
            {
                throw new System.InvalidOperationException($"The model has no object '{objectName}'.");
            }

            t.SetParent(parent, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
