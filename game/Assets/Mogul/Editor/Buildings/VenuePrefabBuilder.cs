using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the 26 food and drink prefabs from the Blender exports in Models/Buildings/FoodAndDrink
    /// (assets-restaurants-and-bars design §5–6, tasks 4.3–4.4; game-play-food-drink-catalogue-expansion tasks 7.1, 7.2):
    /// root with <see cref="VenueView"/> and a three-level LODGroup, children Body (LOD0, LOD1), SnowCap_Heavy (detail material,
    /// off at the start), Impostor (12-triangle box) and, for valley designs, Plinth. Every design is baked at every snow
    /// level into one atlas of <see cref="Columns"/> × <see cref="Rows"/> cells (VenueImpostors.png): design i sits in
    /// column i % Columns of band i / Columns, a band being four rows, one per snow level (see <see cref="Cell"/>),
    /// through the apartment impostor path; poles are drawn at run time and so never in the bake. The impostor meshes
    /// (four per design) live in VenueImpostors.asset; the prefabs start
    /// on Moderate. Writes VenuePrefabSet.asset mapping every catalogue id to its prefab.
    /// Mogul ▸ Food and drink ▸ Build venue prefabs, or -executeMethod Mogul.Editor.Buildings.VenuePrefabBuilder.BuildAll.
    /// </summary>
    public static class VenuePrefabBuilder
    {
        public const string ModelFolder = "Assets/Mogul/Content/Models/Buildings/FoodAndDrink/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/FoodAndDrink/";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/VenueImpostors.png";
        public const string ImpostorMeshesPath = ModelFolder + "VenueImpostors.asset";
        public const string ImpostorMaterialPath = BuildingContent.MaterialsFolder + "VenueImpostor.mat";
        public const string PrefabSetPath = PrefabFolder + "VenuePrefabSet.asset";
        public const string PaletteMaterialPath = ApartmentPrefabBuilder.PaletteMaterialPath;

        /// <summary>The shared detail material the converted venue bodies import with; the Heavy caps use it too.</summary>
        public const string DetailMaterialPath = BuildingContent.MaterialsFolder + "MogulPaletteDetail.mat";

        /// <summary>The child holding the PartyAnchor_* and PartyArea_* empties of the party venues (design 6).</summary>
        public const string PartyAnchorsName = VenuePartyRig.AnchorsName;

        /// <summary>Distance at which LOD0 hands over to LOD1, as the other converted buildings (look-and-feel §5).</summary>
        public const float Lod0Distance = 120f;
        public const int CellSize = ApartmentPrefabBuilder.CellSize;
        /// <summary>Atlas columns; 8 × 256 px keeps the atlas within 2,048 × 4,096 for up to 32 designs.</summary>
        public const int Columns = 8;

        /// <summary>Snow levels per band.</summary>
        public const int LevelsPerBand = 4;

        /// <summary>Atlas rows: one band of four snow levels per <see cref="Columns"/> designs.</summary>
        public const int Rows = LevelsPerBand * 4;

        /// <summary>As apartments and service buildings (25 %, 4 %, impostor until 0.15 %).</summary>
        public static readonly float[] LodHeights = ApartmentPrefabBuilder.LodHeights;

        /// <summary>The model and prefab name of every catalogue id (Venue_{PascalName}).</summary>
        public static string ModelName(string designId) => designId switch
        {
            "venue.restaurant.schnitzel-paradise" => "Venue_SchnitzelParadise",
            "venue.restaurant.regular" => "Venue_RegularRestaurant",
            "venue.restaurant.alpine-hut" => "Venue_AlpineHut",
            "venue.restaurant.panorama" => "Venue_PanoramaRestaurant",
            "venue.restaurant.mountain-lodge" => "Venue_MountainLodge",
            "venue.bar.village-pub" => "Venue_VillagePub",
            "venue.bar.lounge" => "Venue_LoungeBar",
            "venue.bar.apres-ski" => "Venue_ApresSkiBar",
            "venue.dancing.disco" => "Venue_Disco",
            "venue.dancing.nightclub" => "Venue_Nightclub",
            "venue.dancing.apres-ski" => "Venue_ApresSkiDancing",
            "venue.restaurant.pizzeria" => "Venue_Pizzeria",
            "venue.restaurant.bierstube" => "Venue_Bierstube",
            "venue.restaurant.kaesestube" => "Venue_Kaesestube",
            "venue.restaurant.burger-shack" => "Venue_BurgerShack",
            "venue.restaurant.steakhouse" => "Venue_SteakhouseGrill",
            "venue.restaurant.noodle-bar" => "Venue_NoodleBar",
            "venue.restaurant.gourmet-edelweiss" => "Venue_GourmetEdelweiss",
            "venue.restaurant.creperie" => "Venue_Creperie",
            "venue.bar.schnapps-huette" => "Venue_SchnappsHuette",
            "venue.bar.vinothek" => "Venue_Vinothek",
            "venue.bar.irish-pub" => "Venue_IrishPub",
            "venue.bar.igloo" => "Venue_IglooBar",
            "venue.bar.karaoke" => "Venue_KaraokeBar",
            "venue.dancing.party-alm" => "Venue_PartyAlm",
            "venue.dancing.snow-lounge" => "Venue_SnowLounge",
            _ => throw new System.ArgumentException($"No model for '{designId}'.", nameof(designId)),
        };

        public static string ModelPath(string designId) => $"{ModelFolder}{ModelName(designId)}.fbx";

        public static string PrefabPath(string designId) => $"{PrefabFolder}{ModelName(designId)}.prefab";

        /// <summary>The atlas cell of a design (catalogue index) at a snow level.</summary>
        public static RectInt Cell(int designIndex, BuildingSnowLevel level) =>
            new RectInt(designIndex % Columns * CellSize, (designIndex / Columns * LevelsPerBand + (int)level) * CellSize, CellSize, CellSize);

        /// <summary>The apartment atlas import settings, with room for the 4,096 px tall atlas (default max is 2,048).</summary>
        public static void ConfigureAtlas()
        {
            BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);
            if (AssetImporter.GetAtPath(AtlasPath) is TextureImporter importer && importer.maxTextureSize < 4096)
            {
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
        }

        private sealed class Built
        {
            public string Id;
            public GameObject Root;
            public MeshRenderer[] Bodies;
            public GameObject Cap;
            public MeshFilter Impostor;
            public MeshFilter Plinth;
            public Bounds Box;
            public GameObject Instance;
        }

        [MenuItem("Mogul/Food and drink/Build venue prefabs")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabFolder);
            BuildingContent.EnsureRoofMaterials();
            BuildingContent.EnsureRoofDetailMaterials();
            var roofs = BuildingContent.LoadRoofMaterials(true);
            var detail = AssetDatabase.LoadAssetAtPath<Material>(DetailMaterialPath);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            var previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(Columns, Rows, CellSize);
            var built = new List<Built>();
            try
            {
                BuildingImpostorBaker.SetUpBakeLighting();
                for (var i = 0; i < VenueCatalogue.All.Count; i++)
                {
                    var b = BuildOne(VenueCatalogue.All[i], roofs, detail);
                    built.Add(b);
                    var index = i;
                    BuildingImpostorBaker.Bake(b.Root, b.Impostor.GetComponent<MeshRenderer>(), level => SetLevel(b, roofs, level),
                        level => Cell(index, level), b.Box, atlas);
                    b.Root.SetActive(false); // out of the next design's bake
                }

                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                ConfigureAtlas();
                var impostorMaterial = BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "VenueImpostor", AtlasPath);

                if (AssetDatabase.LoadAssetAtPath<Object>(ImpostorMeshesPath) != null)
                {
                    AssetDatabase.DeleteAsset(ImpostorMeshesPath);
                }

                var set = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(PrefabSetPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<VenuePrefabSet>();
                    AssetDatabase.CreateAsset(set, PrefabSetPath);
                }

                var entries = new List<VenuePrefabSet.Entry>();
                for (var i = 0; i < built.Count; i++)
                {
                    var b = built[i];
                    b.Root.SetActive(true);
                    var meshes = new Mesh[4];
                    foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                    {
                        var mesh = BuildingImpostorBaker.ImpostorMesh(b.Box, Cell(i, level), atlas.width, atlas.height);
                        mesh.name = $"{ModelName(b.Id)}_Impostor_{level}";
                        if (i == 0 && level == BuildingSnowLevel.None)
                        {
                            AssetDatabase.CreateAsset(mesh, ImpostorMeshesPath);
                        }
                        else
                        {
                            AssetDatabase.AddObjectToAsset(mesh, ImpostorMeshesPath);
                        }

                        meshes[(int)level] = mesh;
                    }

                    var impostorRenderer = b.Impostor.GetComponent<MeshRenderer>();
                    impostorRenderer.sharedMaterial = impostorMaterial;
                    b.Impostor.sharedMesh = meshes[(int)BuildingSnowLevel.Moderate];
                    SetLevel(b, roofs, null); // Moderate at the start of a game
                    var body0 = b.Bodies[0];
                    var body1 = b.Bodies[1];
                    var caps = b.Cap.GetComponentsInChildren<MeshRenderer>(true);
                    SetLods(b.Root, new[]
                    {
                        new List<Renderer> { body0, caps.First(r => r.name.EndsWith("_LOD0")) },
                        new List<Renderer> { body1, caps.First(r => r.name.EndsWith("_LOD1")) },
                        new List<Renderer> { impostorRenderer },
                    });
                    var view = b.Root.AddComponent<VenueView>();
                    view.Configure(b.Id, roofs, b.Bodies.Cast<Renderer>().ToArray(), b.Cap, b.Plinth, palette, b.Impostor, meshes);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(b.Root, PrefabPath(b.Id));
                    entries.Add(new VenuePrefabSet.Entry { DesignId = b.Id, Prefab = prefab.GetComponent<VenueView>() });
                }

                set.Entries = entries.ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
                Debug.Log($"[VenuePrefabBuilder] Built {entries.Count} venue prefabs and a {atlas.width}×{atlas.height} impostor atlas.");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                Object.DestroyImmediate(atlas);
                foreach (var b in built)
                {
                    Object.DestroyImmediate(b.Instance);
                    Object.DestroyImmediate(b.Root);
                }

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

        private static Built BuildOne(in VenueDesign design, Material[] roofs, Material detail)
        {
            var name = ModelName(design.Id);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design.Id));
            if (model == null)
            {
                throw new FileNotFoundException("Venue model is missing; export it from Blender first.", ModelPath(design.Id));
            }

            var instance = (GameObject)Object.Instantiate(model);
            foreach (var group in instance.GetComponentsInChildren<LODGroup>(true))
            {
                Object.DestroyImmediate(group); // the importer's own group; the prefab gets a new one
            }

            var root = new GameObject(name);
            var body = Child(root.transform, "Body");
            var cap = Child(root.transform, "SnowCap_Heavy");
            var impostor = Child(root.transform, "Impostor");
            var body0 = Take(instance, name + "_LOD0", body);
            var body1 = Take(instance, name + "_LOD1", body);
            var cap0 = Take(instance, name + "_SnowCap_LOD0", cap);
            var cap1 = Take(instance, name + "_SnowCap_LOD1", cap);
            foreach (var r in new[] { cap0, cap1 })
            {
                r.sharedMaterials = new[] { detail };
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (!body0.sharedMaterials.Any(m => roofs.Contains(m)))
            {
                throw new System.InvalidOperationException($"{name} has no BuildingRoof_* slot; check the FBX import remap.");
            }

            MeshFilter plinth = null;
            if (design.PlacementClass == VenuePlacementClass.Valley)
            {
                var p = Child(root.transform, "Plinth");
                plinth = p.gameObject.AddComponent<MeshFilter>();
                p.gameObject.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            }

            TakePartyAnchors(instance, root.transform);
            var filter = impostor.gameObject.AddComponent<MeshFilter>();
            impostor.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var box = body0.bounds;
            box.Encapsulate(cap0.bounds);
            return new Built
            {
                Id = design.Id, Root = root, Bodies = new[] { body0, body1 }, Cap = cap.gameObject, Impostor = filter,
                Plinth = plinth, Box = box, Instance = instance,
            };
        }

        private static void SetLevel(Built b, Material[] roofs, BuildingSnowLevel? level)
        {
            var roof = roofs[(int)(level ?? BuildingSnowLevel.Moderate)];
            foreach (var r in b.Bodies)
            {
                var materials = r.sharedMaterials;
                for (var s = 0; s < materials.Length; s++)
                {
                    if (roofs.Contains(materials[s]))
                    {
                        materials[s] = roof;
                    }
                }

                r.sharedMaterials = materials;
            }

            b.Cap.SetActive(level == BuildingSnowLevel.Heavy);
        }

        private static void SetLods(GameObject root, IReadOnlyList<List<Renderer>> renderers)
        {
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(Enumerable.Range(0, 3).Select(i => new LOD(LodHeights[i], renderers[i].ToArray())).ToArray());
            group.RecalculateBounds();
            var heights = HeightsFor(group.size);
            var lods = group.GetLODs();
            for (var i = 0; i < lods.Length; i++)
            {
                lods[i].screenRelativeTransitionHeight = heights[i];
            }

            group.SetLODs(lods);
        }

        /// <summary>
        /// LOD heights for a venue of LODGroup <paramref name="size"/> metres: LOD0 hands over at <see cref="Lod0Distance"/>
        /// with the game camera's 60° vertical field of view; LOD1 and the impostor keep the shared heights below it.
        /// </summary>
        public static float[] HeightsFor(float size)
        {
            var lod0 = Mathf.Clamp(size / (2f * Lod0Distance * Mathf.Tan(30f * Mathf.Deg2Rad)), LodHeights[1] * 1.5f, 0.5f);
            return new[] { lod0, Mathf.Min(LodHeights[1], lod0 * 0.6f), LodHeights[2] };
        }

        /// <summary>Moves the party anchors and areas (PartyAnchor_*, PartyArea_*) of the model under <paramref name="root"/>.</summary>
        private static void TakePartyAnchors(GameObject instance, Transform root)
        {
            var found = instance.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("PartyAnchor_") || t.name.StartsWith("PartyArea_") || t.name.StartsWith("PartyString_")).ToList();
            if (found.Count == 0)
            {
                return;
            }

            var holder = Child(root, PartyAnchorsName);
            foreach (var t in found)
            {
                t.SetParent(holder, true);
            }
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
