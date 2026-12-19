using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Builds the service building and vehicle prefabs from the Blender exports (game-play-build-service-buildings
    /// design §6, §10, task 4.1).
    /// Buildings: root (ServiceBuildingView, LODGroup at 25% / 4% like apartments) with Body, SnowCap_Heavy, Plinth,
    /// Vehicles and Impostor children; the roof submesh is the slot whose material is a <c>BuildingRoof_*</c>; the
    /// impostors of every building at every snow level are baked into one 3 × 4 atlas through the apartment impostor
    /// path (<see cref="BuildingImpostorBaker"/>). Vehicles: root (ServiceVehicleView, LODGroup with LOD0, LOD1 and a
    /// cull height) with a Body child. Writes ServiceVehiclePrefabSet and ServiceBuildingPrefabSet.
    /// Run from Mogul ▸ Services ▸ Build prefabs, or -executeMethod Mogul.Editor.Buildings.ServicePrefabBuilder.BuildAll.
    /// </summary>
    public static class ServicePrefabBuilder
    {
        public const string BuildingModelFolder = "Assets/Mogul/Content/Models/Buildings/Services/";
        public const string VehicleModelFolder = "Assets/Mogul/Content/Models/Vehicles/";
        public const string BuildingPrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/Services/";
        public const string VehiclePrefabFolder = "Assets/Mogul/Content/Prefabs/Vehicles/";
        public const string BuildingSetPath = BuildingPrefabFolder + "ServiceBuildingPrefabSet.asset";
        public const string VehicleSetPath = VehiclePrefabFolder + "ServiceVehiclePrefabSet.asset";
        public const string AtlasPath = "Assets/Mogul/Content/Textures/ServiceImpostors.png";
        public const string ImpostorMeshesPath = BuildingModelFolder + "ServiceImpostors.asset";
        public const string ImpostorMaterialPath = BuildingContent.MaterialsFolder + "ServiceImpostor.mat";
        public const string PaletteMaterialPath = ApartmentPrefabBuilder.PaletteMaterialPath;

        /// <summary>Buildings: LOD0 above 25%, LOD1 above 4%, impostor until culled (as apartments).</summary>
        public static readonly float[] BuildingLodHeights = ApartmentPrefabBuilder.LodHeights;

        /// <summary>Vehicles: LOD0 above 4% of the screen height, LOD1 above 0.5% (about 5 px at 1080p), then culled.</summary>
        public static readonly float[] VehicleLodHeights = { 0.04f, 0.005f };

        public const int CellSize = ApartmentPrefabBuilder.CellSize;
        public const int Columns = 3; // buildings
        public const int Rows = 4;    // snow levels

        public static string ModelName(ServiceBuildingKind kind) => $"Service_{kind}";

        public static string ModelName(ServiceVehicleKind kind) => kind switch
        {
            ServiceVehicleKind.SnowmobileWithRescueSled => "Vehicle_SnowmobileRescueSled",
            _ => $"Vehicle_{kind}",
        };

        /// <summary>Triangle budget of a building's detailed level, snow cap included (look-and-feel §5).</summary>
        public static int TriangleBudget(ServiceBuildingKind kind) => kind == ServiceBuildingKind.MaintenanceGarage ? 14000 : 10000;

        /// <summary>Triangle budget of the simplified level: 30% of the detailed level's.</summary>
        public static int Lod1TriangleBudget(ServiceBuildingKind kind) => TriangleBudget(kind) * 3 / 10;

        public static string ModelPath(ServiceBuildingKind kind) => $"{BuildingModelFolder}{ModelName(kind)}.fbx";

        public static string ModelPath(ServiceVehicleKind kind) => $"{VehicleModelFolder}{ModelName(kind)}.fbx";

        public static string PrefabPath(ServiceBuildingKind kind) => $"{BuildingPrefabFolder}{ModelName(kind)}.prefab";

        public static string PrefabPath(ServiceVehicleKind kind) => $"{VehiclePrefabFolder}{ModelName(kind)}.prefab";

        /// <summary>Atlas cell of a building and level: column = catalogue index, row = level.</summary>
        public static RectInt Cell(int designIndex, BuildingSnowLevel level) =>
            new RectInt(designIndex * CellSize, (int)level * CellSize, CellSize, CellSize);

        /// <summary>Builds the vehicle prefabs only (batch mode: <c>-executeMethod</c>); the building set keeps pointing at the same set.</summary>
        [MenuItem("Mogul/Services/Build vehicle prefabs")]
        public static void BuildVehiclePrefabs() => BuildVehicles();

        [MenuItem("Mogul/Services/Build prefabs")]
        public static void BuildAll()
        {
            var vehicles = BuildVehicles();
            BuildBuildings(vehicles);
        }

        // --- vehicles ----------------------------------------------------------------------------------------------

        public static ServiceVehiclePrefabSet BuildVehicles()
        {
            Directory.CreateDirectory(VehiclePrefabFolder);
            var detail = Import.ModelImport.EnsurePaletteDetailMaterial();
            var lit = Import.ModelImport.EnsureVehicleLampMaterial();
            var entries = new List<ServiceVehiclePrefabSet.Entry>();
            foreach (var kind in ServiceVehicles.All)
            {
                var name = ModelName(kind);
                var instance = Instantiate(ModelPath(kind));
                var root = new GameObject(name);
                try
                {
                    // game-art-detail-service-vehicles 3.1: every vehicle (the winch groomer too) is its own model with
                    // a body and a lamp object per level and, on snowmobiles, the Seat / Hitch / Load markers.
                    var body = Child(root.transform, "Body");
                    var lod0 = Take(instance, name + "_LOD0", body).GetComponent<MeshRenderer>();
                    var lod1 = Take(instance, name + "_LOD1", body).GetComponent<MeshRenderer>();
                    var lamps0 = Take(instance, name + "_Lamps_LOD0", body).GetComponent<MeshRenderer>();
                    var lamps1 = Take(instance, name + "_Lamps_LOD1", body).GetComponent<MeshRenderer>();
                    foreach (var r in new[] { lod0, lod1 })
                    {
                        r.sharedMaterials = Enumerable.Repeat(detail, r.sharedMaterials.Length).ToArray();
                    }

                    foreach (var r in new[] { lamps0, lamps1 })
                    {
                        r.sharedMaterial = detail; // unlit; ServiceVehicleView.SetLamps swaps to the lit VehicleLamp
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    // LOD1 is a few dozen pixels tall at most: its shadow is not worth a shadow pass.
                    lod1.shadowCastingMode = ShadowCastingMode.Off;
                    var view = root.AddComponent<ServiceVehicleView>();
                    view.Configure(kind);
                    view.ConfigureParts(new Renderer[] { lamps0, lamps1 }, detail, lit,
                        Marker(instance, name, "Seat", root.transform), Marker(instance, name, "Hitch", root.transform),
                        Marker(instance, name, "Load", root.transform));
                    var group = root.AddComponent<LODGroup>();
                    group.SetLODs(new[]
                    {
                        new LOD(VehicleLodHeights[0], new Renderer[] { lod0, lamps0 }),
                        new LOD(VehicleLodHeights[1], new Renderer[] { lod1, lamps1 }),
                    });
                    group.RecalculateBounds();
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(kind));
                    entries.Add(new ServiceVehiclePrefabSet.Entry { KindId = ServiceVehicles.IdOf(kind), Prefab = prefab.GetComponent<ServiceVehicleView>() });
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                    Object.DestroyImmediate(root);
                }
            }

            var set = LoadOrCreate<ServiceVehiclePrefabSet>(VehicleSetPath);
            set.Entries = entries.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        /// <summary>
        /// Moves the marker empty <c>&lt;name&gt;_&lt;marker&gt;</c> of a vehicle model under the prefab root as
        /// <paramref name="marker"/>, keeping its position in the model; null when the model has none.
        /// </summary>
        private static Transform Marker(GameObject instance, string name, string marker, Transform root)
        {
            var t = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name + "_" + marker);
            if (t == null)
            {
                return null;
            }

            var local = instance.transform.InverseTransformPoint(t.position);
            t.SetParent(root, false);
            t.localPosition = local;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.name = marker;
            return t;
        }

        // --- buildings ---------------------------------------------------------------------------------------------

        public static void BuildBuildings(ServiceVehiclePrefabSet vehicles)
        {
            BuildingContent.EnsureRoofMaterials();
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // bake every snow level with its compiled variant
            Directory.CreateDirectory(BuildingPrefabFolder);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            var previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atlas = BuildingImpostorBaker.NewAtlas(Columns, Rows, CellSize);
            var entries = new List<ServiceBuildingPrefabSet.Entry>();
            var built = new List<(ServiceBuildingDesign Design, GameObject Root, Bounds Box, Material[] Roofs)>();

            try
            {
                BuildingImpostorBaker.SetUpBakeLighting();
                for (var i = 0; i < ServiceBuildingCatalogue.All.Count; i++)
                {
                    var design = ServiceBuildingCatalogue.All[i];
                    var root = Assemble(design, palette, out var box, out var designRoofs);
                    built.Add((design, root, box, designRoofs));
                    var view = root.GetComponent<ServiceBuildingView>();
                    var index = i;
                    BuildingImpostorBaker.Bake(root, view.Impostor.GetComponent<Renderer>(), view.SetSnowLevelOverride,
                        level => Cell(index, level), box, atlas);
                    root.SetActive(false);
                }

                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", AtlasPath), atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
                BuildingImpostorBaker.ConfigureAtlasImport(AtlasPath);
                var impostorMaterial = BuildingImpostorBaker.EnsureImpostorMaterial(ImpostorMaterialPath, "ServiceImpostor", AtlasPath);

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
                        mesh.name = $"{ModelName(design.Kind)}_Impostor_{(BuildingSnowLevel)level}";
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
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(design.Kind));
                    entries.Add(new ServiceBuildingPrefabSet.Entry { DesignId = design.Id, Prefab = prefab.GetComponent<ServiceBuildingView>() });
                }

                var set = LoadOrCreate<ServiceBuildingPrefabSet>(BuildingSetPath);
                set.Entries = entries.ToArray();
                set.Vehicles = vehicles;
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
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

        /// <summary>Root with Body, SnowCap_Heavy, Plinth, Vehicles and Impostor; the view is configured without impostor meshes yet.</summary>
        private static GameObject Assemble(ServiceBuildingDesign design, Material palette, out Bounds box, out Material[] roofs)
        {
            var name = ModelName(design.Kind);
            var instance = Instantiate(ModelPath(design.Kind));
            var root = new GameObject(name);
            var body = Child(root.transform, "Body");
            var cap = Child(root.transform, "SnowCap_Heavy");
            var plinth = Child(root.transform, "Plinth");
            var vehicles = Child(root.transform, "Vehicles");
            var impostor = Child(root.transform, "Impostor");

            var body0 = Take(instance, name + "_LOD0", body).GetComponent<MeshRenderer>();
            var body1 = Take(instance, name + "_LOD1", body).GetComponent<MeshRenderer>();
            var cap0 = Take(instance, name + "_SnowCap_LOD0", cap).GetComponent<MeshRenderer>();
            var cap1 = Take(instance, name + "_SnowCap_LOD1", cap).GetComponent<MeshRenderer>();
            Object.DestroyImmediate(instance);

            foreach (var r in new[] { cap0, cap1 })
            {
                // Detailed model (game-art-detail-amenities-services 5.1): the cap keeps its imported detail material
                // (snow kind in the AO colour); an unconverted model falls back to the palette.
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

            var view = root.AddComponent<ServiceBuildingView>();
            view.Configure(design.Id, roofs, new Renderer[] { body0, body1 }, slot, cap.gameObject,
                plinth.GetComponent<MeshFilter>(), vehicles, impostor.GetComponent<MeshFilter>());
            return root;
        }

        private static void FinishPrefab(ServiceBuildingDesign design, GameObject root, Material[] roofs, Material impostorMaterial, Mesh[] impostorMeshes)
        {
            var view = root.GetComponent<ServiceBuildingView>();
            var body = root.transform.Find("Body");
            var cap = root.transform.Find("SnowCap_Heavy");
            var impostor = root.transform.Find("Impostor");
            impostor.GetComponent<MeshRenderer>().sharedMaterial = impostorMaterial;
            view.Configure(design.Id, roofs, view.RoofRenderers.ToArray(), view.RoofSlot, cap.gameObject, view.Plinth,
                view.VehicleRoot, impostor.GetComponent<MeshFilter>(), impostorMeshes);
            view.SetSnowLevelOverride(null);
            cap.gameObject.SetActive(false); // Moderate at the start of a game

            var group = root.TryGetComponent<LODGroup>(out var existing) ? existing : root.AddComponent<LODGroup>();
            var name = root.name;
            Renderer R(Transform parent, string n) => parent.Find(n).GetComponent<Renderer>();
            group.SetLODs(new[]
            {
                new LOD(BuildingLodHeights[0], new[] { R(body, name + "_LOD0"), R(cap, name + "_SnowCap_LOD0") }),
                new LOD(BuildingLodHeights[1], new[] { R(body, name + "_LOD1"), R(cap, name + "_SnowCap_LOD1") }),
                new LOD(BuildingLodHeights[2], new Renderer[] { impostor.GetComponent<MeshRenderer>() }),
            });
            group.RecalculateBounds();
        }

        // --- helpers -----------------------------------------------------------------------------------------------

        private static GameObject Instantiate(string modelPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                throw new FileNotFoundException("Service model is missing; export it from Blender first.", modelPath);
            }

            return (GameObject)Object.Instantiate(model);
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

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }
    }
}
