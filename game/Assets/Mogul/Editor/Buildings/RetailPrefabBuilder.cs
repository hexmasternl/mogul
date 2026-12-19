using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the retail prefabs from the Blender exports (art/blender/buildings/retail/build_retail.py;
    /// game-play-ski-rental-and-shop task 2.1, retail-models spec), as <see cref="ServicePrefabBuilder"/> does for the
    /// service buildings: root (RetailModelView, LODGroup at 25% / 4% like apartments) with Body, SnowCap_Heavy, Plinth
    /// and Impostor children; the roof submesh is the slot whose material is a <c>BuildingRoof_*</c>; the impostors of
    /// every design at every snow level are baked into one 4 × 4 atlas through the apartment impostor path
    /// (<see cref="BuildingImpostorBaker"/>). Writes RetailPrefabSet.
    /// Run from Mogul ▸ Services ▸ Build retail prefabs, or -executeMethod Mogul.Editor.Buildings.RetailPrefabBuilder.BuildAll.
    /// </summary>
    public static class RetailPrefabBuilder
    {
        public const string ModelFolder = "Assets/Mogul/Content/Models/Buildings/Retail/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/Retail/";
        public const string SetPath = PrefabFolder + "RetailPrefabSet.asset";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/RetailImpostors.png";
        public const string ImpostorMeshesPath = ModelFolder + "RetailImpostors.asset";
        public const string ImpostorMaterialPath = BuildingContent.MaterialsFolder + "RetailImpostor.mat";
        public const string PaletteMaterialPath = ApartmentPrefabBuilder.PaletteMaterialPath;

        /// <summary>LOD0 above 25%, LOD1 above 4%, impostor until culled (as apartments and service buildings).</summary>
        public static readonly float[] LodHeights = ApartmentPrefabBuilder.LodHeights;

        public const int CellSize = ApartmentPrefabBuilder.CellSize;
        public const int Columns = 4; // designs
        public const int Rows = 4;    // snow levels

        /// <summary>The model name of a design: <c>retail.slope-side-rental</c> is <c>Retail_SlopeSideRental</c>.</summary>
        public static string ModelName(string designId) => designId switch
        {
            RetailCatalogue.SkiRentalId => "Retail_SkiRental",
            RetailCatalogue.SlopeSideRentalId => "Retail_SlopeSideRental",
            RetailCatalogue.SportsShopId => "Retail_SportsShop",
            RetailCatalogue.SlopeSideShopId => "Retail_SlopeSideShop",
            _ => throw new System.ArgumentException($"No retail model for '{designId}'.", nameof(designId)),
        };

        /// <summary>Triangle budget of the detailed level, snow cap included (retail-models spec).</summary>
        public static int TriangleBudget(in RetailDesign design) => design.ValleyOnly ? 10000 : 6000;

        /// <summary>Triangle budget of the simplified level: 30% of the detailed level's (retail-models spec).</summary>
        public static int Lod1TriangleBudget(in RetailDesign design) => TriangleBudget(design) * 3 / 10;

        public static string ModelPath(string designId) => $"{ModelFolder}{ModelName(designId)}.fbx";

        public static string PrefabPath(string designId) => $"{PrefabFolder}{ModelName(designId)}.prefab";

        /// <summary>Atlas cell of a design and level: column = catalogue index, row = level.</summary>
        public static RectInt Cell(int designIndex, BuildingSnowLevel level) =>
            new RectInt(designIndex * CellSize, (int)level * CellSize, CellSize, CellSize);

        [MenuItem("Mogul/Services/Build retail prefabs")]
        public static void BuildAll()
        {
            BuildingContent.EnsureRoofMaterials();
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            Directory.CreateDirectory(PrefabFolder);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(Columns, Rows, CellSize);
            var entries = new List<RetailPrefabSet.Entry>();
            var built = new List<(RetailDesign Design, GameObject Root, Bounds Box, Material[] Roofs)>();

            try
            {
                BuildingImpostorBaker.SetUpBakeLighting();
                for (var i = 0; i < RetailCatalogue.All.Count; i++)
                {
                    var design = RetailCatalogue.All[i];
                    var root = Assemble(design, palette, out var box, out var designRoofs);
                    built.Add((design, root, box, designRoofs));
                    var view = root.GetComponent<RetailModelView>();
                    var index = i;
                    BuildingImpostorBaker.Bake(root, view.Impostor.GetComponent<Renderer>(), view.SetSnowLevelOverride,
                        level => Cell(index, level), box, atlas);
                    root.SetActive(false);
                }

                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);
                var impostorMaterial = BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "RetailImpostor", AtlasPath);

                if (AssetDatabase.LoadAssetAtPath<Object>(ImpostorMeshesPath) != null)
                {
                    AssetDatabase.DeleteAsset(ImpostorMeshesPath);
                }

                var first = true;
                for (var i = 0; i < built.Count; i++)
                {
                    var (design, root, box, designRoofs) = built[i];
                    var meshes = new Mesh[4];
                    for (var level = 0; level < 4; level++)
                    {
                        var mesh = BuildingImpostorBaker.ImpostorMesh(box, Cell(i, (BuildingSnowLevel)level), atlas.width, atlas.height);
                        mesh.name = $"{ModelName(design.Id)}_Impostor_{(BuildingSnowLevel)level}";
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
                    FinishPrefab(design, root, designRoofs, impostorMaterial, meshes);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(design.Id));
                    entries.Add(new RetailPrefabSet.Entry { DesignId = design.Id, Prefab = prefab.GetComponent<RetailModelView>() });
                }

                var set = AssetDatabase.LoadAssetAtPath<RetailPrefabSet>(SetPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<RetailPrefabSet>();
                    AssetDatabase.CreateAsset(set, SetPath);
                }

                set.Entries = entries.ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                foreach (var (_, root, _, _) in built)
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

        /// <summary>Batch mode: builds the prefabs, then gives the Game scene's retail presenter the prefab set.</summary>
        public static void BuildAllAndSetUpScene()
        {
            BuildAll();
            Scenes.GameSceneSetup.AddRetailFromCommandLine();
        }

        /// <summary>Root with Body, SnowCap_Heavy, Plinth and Impostor; the view is configured without impostor meshes yet.</summary>
        private static GameObject Assemble(in RetailDesign design, Material palette, out Bounds box, out Material[] roofs)
        {
            var name = ModelName(design.Id);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design.Id));
            if (model == null)
            {
                throw new FileNotFoundException("Retail model is missing; export it from Blender first.", ModelPath(design.Id));
            }

            var instance = (GameObject)Object.Instantiate(model);
            var root = new GameObject(name);
            var body = Child(root.transform, "Body");
            var cap = Child(root.transform, "SnowCap_Heavy");
            var plinth = Child(root.transform, "Plinth");
            var impostor = Child(root.transform, "Impostor");

            var body0 = Take(instance, name + "_LOD0", body).GetComponent<MeshRenderer>();
            var body1 = Take(instance, name + "_LOD1", body).GetComponent<MeshRenderer>();
            var cap0 = Take(instance, name + "_SnowCap_LOD0", cap).GetComponent<MeshRenderer>();
            var cap1 = Take(instance, name + "_SnowCap_LOD1", cap).GetComponent<MeshRenderer>();
            Object.DestroyImmediate(instance);

            foreach (var r in new[] { cap0, cap1 })
            {
                // Detailed model (game-art-detail-retail 4.1): the cap keeps its imported detail material (snow kind
                // in the AO colour); an unconverted model falls back to the palette.
                if (!IsDetail(r.sharedMaterial))
                {
                    r.sharedMaterials = new[] { palette };
                }

                // A thin layer on the roof: its shadow is hidden under the roof's own (as hotels).
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // The roof slot: BuildingRoofDetail_* on the detailed models (roof slot first), BuildingRoof_* before.
            var slot = System.Array.FindIndex(body0.sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof"));
            if (slot < 0 || System.Array.FindIndex(body1.sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof")) != slot)
            {
                throw new System.InvalidOperationException($"{name} has no BuildingRoof* slot at the same index on both levels; check the FBX import remap.");
            }

            roofs = BuildingContent.LoadRoofMaterialsFor(body0.sharedMaterials[slot]);

            box = body0.bounds;
            box.Encapsulate(cap0.bounds);

            plinth.gameObject.AddComponent<MeshFilter>();
            plinth.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette;
            impostor.gameObject.AddComponent<MeshFilter>();
            impostor.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var view = root.AddComponent<RetailModelView>();
            view.Configure(design.Id, roofs, new Renderer[] { body0, body1 }, slot, cap.gameObject,
                plinth.GetComponent<MeshFilter>(), impostor.GetComponent<MeshFilter>());
            return root;
        }

        private static void FinishPrefab(in RetailDesign design, GameObject root, Material[] roofs, Material impostorMaterial, Mesh[] impostorMeshes)
        {
            var view = root.GetComponent<RetailModelView>();
            var body = root.transform.Find("Body");
            var cap = root.transform.Find("SnowCap_Heavy");
            var impostor = root.transform.Find("Impostor");
            impostor.GetComponent<MeshRenderer>().sharedMaterial = impostorMaterial;
            view.Configure(design.Id, roofs, view.RoofRenderers.ToArray(), view.RoofSlot, cap.gameObject, view.Plinth,
                impostor.GetComponent<MeshFilter>(), impostorMeshes);
            view.SetSnowLevelOverride(null);
            view.SetSnowLevel(BuildingSnowLevel.Moderate);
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

        private static bool IsDetail(Material m) => m != null && m.shader != null && m.shader.name == Import.ModelImport.DetailShaderName;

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
