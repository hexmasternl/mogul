using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the ski school prefabs from the Blender exports in Models/Services/SkiSchool (assets-ski-school design §8,
    /// task 3.5): the ski garden, the ski school building and the four instructor variants, each with a LODGroup of three
    /// levels. The views (task 4.1) and the instructor presenter (task 4.3) are added on top of these prefabs.
    /// <list type="bullet">
    /// <item>SkiGarden: Netting, Conveyor and Boards children (LOD0 and LOD1 renderers kept at their garden positions) and
    /// the Distant outline strip with the conveyor box.</item>
    /// <item>SkiSchool: Body, SnowCap_Heavy (off: Moderate at the start) and an Impostor whose 12-triangle box shows the
    /// school baked at every snow level into SkiSchoolImpostors.png (one column, four rows) through the apartment impostor
    /// path; the four meshes live in SkiSchoolImpostors.asset (the prefab starts on Moderate).</item>
    /// </list>
    /// Run from Mogul ▸ Services ▸ Build ski school prefabs, or
    /// -executeMethod Mogul.Editor.Buildings.SkiSchoolPrefabBuilder.BuildAll.
    /// </summary>
    public static class SkiSchoolPrefabBuilder
    {
        public const string ModelFolder = "Assets/Mogul/Content/Models/Services/SkiSchool/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Services/SkiSchool/";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/SkiSchoolImpostors.png";
        public const string ImpostorMeshesPath = ModelFolder + "SkiSchoolImpostors.asset";
        public const string ImpostorMaterialPath = BuildingContent.MaterialsFolder + "SkiSchoolImpostor.mat";
        public const string PaletteMaterialPath = ApartmentPrefabBuilder.PaletteMaterialPath;

        public const string Garden = "SkiGarden";
        public const string School = "SkiSchool";

        /// <summary>Garden (40 m): LOD0 above 20 % of the screen height, LOD1 above 4 %, the outline until 0.4 %.</summary>
        public static readonly float[] GardenLodHeights = { 0.2f, 0.04f, 0.004f };

        /// <summary>School: as apartments and service buildings (25 %, 4 %, impostor until 0.15 %).</summary>
        public static readonly float[] SchoolLodHeights = ApartmentPrefabBuilder.LodHeights;

        public const int CellSize = ApartmentPrefabBuilder.CellSize;

        public static string ModelPath(string model) => $"{ModelFolder}{model}.fbx";

        public static string PrefabPath(string prefab) => $"{PrefabFolder}{prefab}.prefab";

        /// <summary>Every prefab this builder writes.</summary>
        public static IEnumerable<string> PrefabNames => new[] { Garden, School };

        public static RectInt Cell(BuildingSnowLevel level) => new RectInt(0, (int)level * CellSize, CellSize, CellSize);

        [MenuItem("Mogul/Services/Build ski school prefabs")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabFolder);
            BuildGarden();
            BuildSchool();
            AddViews();
            AssetDatabase.SaveAssets();
        }

        public const string PrefabSetPath = PrefabFolder + "SkiSchoolPrefabSet.asset";

        /// <summary>
        /// Puts the views on the garden and school prefabs (task 4.1: <c>SkiGardenView</c>, <c>SkiSchoolView</c> with its
        /// roof renderers, Heavy cap, impostor meshes and a Plinth child on the palette) and writes the prefab set. Runs
        /// without re-exporting or re-baking: -executeMethod Mogul.Editor.Buildings.SkiSchoolPrefabBuilder.AddViews.
        /// </summary>
        [MenuItem("Mogul/Services/Add ski school views")]
        public static void AddViews()
        {
            var roofs = BuildingContent.LoadRoofMaterials();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var garden = PrefabUtility.LoadPrefabContents(PrefabPath(Garden));
            try
            {
                if (!garden.TryGetComponent<Presentation.Buildings.Services.SkiGardenView>(out var view))
                {
                    view = garden.AddComponent<Presentation.Buildings.Services.SkiGardenView>();
                }

                // Converted garden (game-art-detail-ski-school 5.1): its roof slot is a detail roof, so the four
                // detail roof materials; the figures stand on their own ground like the boards.
                var gardenRoof = garden.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials)
                    .FirstOrDefault(m => m != null && m.name.StartsWith("BuildingRoof"));
                view.Configure(BuildingContent.LoadRoofMaterialsFor(gardenRoof), garden.transform.Find("Netting"),
                    garden.transform.Find("Conveyor"), garden.transform.Find("Boards"), garden.transform.Find("Distant"),
                    garden.transform.Find("Figures"));
                PrefabUtility.SaveAsPrefabAsset(garden, PrefabPath(Garden));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(garden);
            }

            var school = PrefabUtility.LoadPrefabContents(PrefabPath(School));
            try
            {
                if (!school.TryGetComponent<Presentation.Buildings.Services.SkiSchoolView>(out var view))
                {
                    view = school.AddComponent<Presentation.Buildings.Services.SkiSchoolView>();
                }

                var body = school.transform.Find("Body").GetComponentsInChildren<MeshRenderer>(true);
                var slot = System.Array.FindIndex(body[0].sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof"));
                var schoolRoofs = BuildingContent.LoadRoofMaterialsFor(body[0].sharedMaterials[slot]);
                var plinth = school.transform.Find("Plinth");
                if (plinth == null)
                {
                    plinth = Child(school.transform, "Plinth");
                    plinth.gameObject.AddComponent<MeshFilter>();
                    plinth.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette;
                }

                var impostorMeshes = AssetDatabase.LoadAllAssetsAtPath(ImpostorMeshesPath).OfType<Mesh>().ToArray();
                var byLevel = System.Enum.GetValues(typeof(BuildingSnowLevel)).Cast<BuildingSnowLevel>()
                    .Select(level => impostorMeshes.FirstOrDefault(m => m.name == $"{School}_Impostor_{level}")
                                     ?? (level == BuildingSnowLevel.None ? AssetDatabase.LoadAssetAtPath<Mesh>(ImpostorMeshesPath) : null))
                    .ToArray();
                var capRoot = school.transform.Find("SnowCap_Heavy");
                view.Configure(schoolRoofs, body.Cast<Renderer>().ToArray(), slot, capRoot.gameObject,
                    plinth.GetComponent<MeshFilter>(), school.transform.Find("Impostor").GetComponent<MeshFilter>(), byLevel);
                view.ConfigureBanks(Banks(capRoot));
                PrefabUtility.SaveAsPrefabAsset(school, PrefabPath(School));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(school);
            }

            var set = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.SkiSchoolPrefabSet>(PrefabSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<Presentation.Buildings.Services.SkiSchoolPrefabSet>();
                AssetDatabase.CreateAsset(set, PrefabSetPath);
            }

            set.Garden = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.SkiGardenView>(PrefabPath(Garden));
            set.School = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.SkiSchoolView>(PrefabPath(School));
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("[SkiSchool] Views added and prefab set written.");
        }

        // --- garden ------------------------------------------------------------------------------------------------

        public static void BuildGarden()
        {
            var instance = Instantiate(ModelPath(Garden));
            var root = new GameObject(Garden);
            try
            {
                var netting = Child(root.transform, "Netting");
                var conveyor = Child(root.transform, "Conveyor");
                var boards = Child(root.transform, "Boards");
                var figures = Child(root.transform, "Figures");
                var distant = Child(root.transform, "Distant");
                var lods = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
                foreach (var t in instance.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.transform).ToArray())
                {
                    var name = t.name;
                    var parent = name.StartsWith(Garden + "_Netting") ? netting
                        : name.StartsWith(Garden + "_Conveyor") ? conveyor
                        : name.StartsWith(Garden + "_Board") ? boards
                        : name.StartsWith(Garden + "_Figure") ? figures
                        : distant;
                    t.SetParent(parent, false); // keeps each board's and figure's garden position
                    var lod = name.EndsWith("_LOD0") ? 0 : name.EndsWith("_LOD1") ? 1 : 2;
                    var r = t.GetComponent<MeshRenderer>();
                    if (lod == 2)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    lods[lod].Add(r);
                }

                SetLods(root, GardenLodHeights, lods);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(Garden));
            }
            finally
            {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(root);
            }
        }

        // --- school ------------------------------------------------------------------------------------------------

        public static void BuildSchool()
        {
            BuildingContent.EnsureRoofMaterials();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            var previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(1, 4, CellSize);
            var instance = Instantiate(ModelPath(School));
            var root = new GameObject(School);
            try
            {
                var body = Child(root.transform, "Body");
                var cap = Child(root.transform, "SnowCap_Heavy");
                var impostor = Child(root.transform, "Impostor");
                var body0 = Take(instance, School + "_LOD0", body);
                var body1 = Take(instance, School + "_LOD1", body);
                var cap0 = Take(instance, School + "_SnowCap_LOD0", cap);
                var cap1 = Take(instance, School + "_SnowCap_LOD1", cap);
                // Heavy snow banks, one per wall side (game-art-detail-ski-school 5.3): under the cap, LOD0 only.
                var banks = instance.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r.name.StartsWith(School + ApartmentPrefabBuilder.BankPrefix)).OrderBy(r => r.name)
                    .Select(r => Take(instance, r.name, cap)).ToArray();
                foreach (var r in new[] { cap0, cap1 }.Concat(banks))
                {
                    // Converted model: the cap keeps its imported detail material (snow kind in the AO colour).
                    if (!IsDetail(r.sharedMaterial))
                    {
                        r.sharedMaterials = new[] { palette };
                    }

                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

                int SlotOf(Renderer r) => System.Array.FindIndex(r.sharedMaterials, m => m != null && m.name.StartsWith("BuildingRoof"));
                if (SlotOf(body0) < 0 || SlotOf(body1) < 0)
                {
                    throw new System.InvalidOperationException($"{School} has no BuildingRoof* slot; check the FBX import remap.");
                }

                var roofs = BuildingContent.LoadRoofMaterialsFor(body0.sharedMaterials[SlotOf(body0)]);
                void SetLevel(BuildingSnowLevel? level)
                {
                    var roof = roofs[(int)(level ?? BuildingSnowLevel.Moderate)];
                    foreach (var r in new[] { body0, body1 })
                    {
                        var materials = r.sharedMaterials;
                        materials[SlotOf(r)] = roof;
                        r.sharedMaterials = materials;
                    }

                    cap.gameObject.SetActive(level == BuildingSnowLevel.Heavy);
                }

                var box = body0.bounds;
                box.Encapsulate(cap0.bounds);
                foreach (var bank in banks)
                {
                    box.Encapsulate(bank.bounds);
                }
                var impostorFilter = impostor.gameObject.AddComponent<MeshFilter>();
                var impostorRenderer = impostor.gameObject.AddComponent<MeshRenderer>();
                impostorRenderer.shadowCastingMode = ShadowCastingMode.Off;

                BuildingImpostorBaker.SetUpBakeLighting();
                BuildingImpostorBaker.Bake(root, impostorRenderer, SetLevel, Cell, box, atlas);
                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);
                impostorRenderer.sharedMaterial = BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "SkiSchoolImpostor", AtlasPath);

                if (AssetDatabase.LoadAssetAtPath<Object>(ImpostorMeshesPath) != null)
                {
                    AssetDatabase.DeleteAsset(ImpostorMeshesPath);
                }

                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    var mesh = BuildingImpostorBaker.ImpostorMesh(box, Cell(level), atlas.width, atlas.height);
                    mesh.name = $"{School}_Impostor_{level}";
                    if (level == BuildingSnowLevel.None)
                    {
                        AssetDatabase.CreateAsset(mesh, ImpostorMeshesPath);
                    }
                    else
                    {
                        AssetDatabase.AddObjectToAsset(mesh, ImpostorMeshesPath);
                    }

                    if (level == BuildingSnowLevel.Moderate)
                    {
                        impostorFilter.sharedMesh = mesh;
                    }
                }

                SetLevel(null); // Moderate at the start of a game
                SetLods(root, SchoolLodHeights, new[]
                {
                    new List<Renderer> { body0, cap0 }.Concat(banks).ToList(),
                    new List<Renderer> { body1, cap1 },
                    new List<Renderer> { impostorRenderer },
                });
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(School));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                Object.DestroyImmediate(atlas);
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(root);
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

        // --- helpers -----------------------------------------------------------------------------------------------

        private static bool IsDetail(Material m) => m != null && m.shader != null && m.shader.name == Import.ModelImport.DetailShaderName;

        /// <summary>The Heavy banks under the school's cap, by name.</summary>
        private static Renderer[] Banks(Transform cap) => cap.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.name.Contains(ApartmentPrefabBuilder.BankPrefix)).OrderBy(r => r.name).Cast<Renderer>().ToArray();

        private static void SetLods(GameObject root, float[] heights, IReadOnlyList<List<Renderer>> renderers)
        {
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(Enumerable.Range(0, 3).Select(i => new LOD(heights[i], renderers[i].ToArray())).ToArray());
            group.RecalculateBounds();
        }

        private static GameObject Instantiate(string modelPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                throw new FileNotFoundException("Ski school model is missing; export it from Blender first.", modelPath);
            }

            var instance = (GameObject)Object.Instantiate(model);
            foreach (var group in instance.GetComponentsInChildren<LODGroup>(true))
            {
                Object.DestroyImmediate(group); // the importer's own group; the prefab gets a new one
            }

            return instance;
        }

        private static MeshRenderer Take(GameObject instance, string objectName, Transform parent)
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
            return t.GetComponent<MeshRenderer>();
        }

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
