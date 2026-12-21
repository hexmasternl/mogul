using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts.CableCar;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build cable car prefabs (game-play-cable-car task 5.2): makes sure the shared materials exist and the kit
    /// is imported with them, saves a LODGroup prefab per station, the bullwheel and the tower pieces, composes each
    /// cabin with its doors closed and open into one LODGroup prefab, and fills the CableCarModelInfo with the meshes
    /// and the points read from the exported empties (saddles, stops, standing points, ...).
    /// Batch: <c>-executeMethod Mogul.Editor.Lifts.CableCarPrefabBuilder.Build</c>.
    /// </summary>
    public static class CableCarPrefabBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Lifts/CableCar/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Lifts/CableCar/";
        public const string InfoPath = PrefabFolder + "CableCarModelInfo.asset";

        /// <summary>Blender kit name per type id (art/blender/lifts/cablecar/cablecar_kit.py TYPES) and the cabin size.</summary>
        public static readonly (string TypeId, string Kit, int CabinSize)[] Types =
        {
            ("lift.cablecar.80", "80", 80),
            ("lift.cablecar.100", "100", 100),
            ("lift.cablecar.150", "150", 150),
        };

        public static readonly string[] TypeParts = { "BaseStation", "TopStation", "Cabin", "Doors_Closed", "Doors_Open" };

        public static readonly string[] SharedParts = { "Bullwheel", "Tower_Foot", "Tower_Section", "Tower_Head" };

        public static string Root(string kit, string part) => kit == null ? $"CableCar_{part}" : $"CableCar_{kit}_{part}";

        public static string ModelPath(string kit, string part) => $"{ModelFolder}{Root(kit, part)}.fbx";

        public static string PrefabPath(string kit, string part) => $"{PrefabFolder}{Root(kit, part)}.prefab";

        public static string CabinPrefabPath(string kit, bool open) => $"{PrefabFolder}{Root(kit, open ? "Cabin_DoorsOpen" : "Cabin_DoorsClosed")}.prefab";

        public static Mesh LoadMesh(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath(kit, part)).OfType<Mesh>().FirstOrDefault(m => m.name == $"{Root(kit, part)}_LOD{lod}");

        public static Mesh[] Lods(string kit, string part) =>
            Enumerable.Range(0, CableCarModelInfo.LodCount).Select(l => LoadMesh(kit, part, l)).ToArray();

        /// <summary>The named point empties of a part (name after "{root}_", e.g. Saddle_L1), in the model's frame.</summary>
        public static Dictionary<string, Vector3> Points(string kit, string part)
        {
            var model = LoadModel(kit, part);
            var prefix = Root(kit, part) + "_";
            return model.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith(prefix) && t.GetComponent<MeshFilter>() == null && !t.name.Contains("_LOD"))
                .ToDictionary(t => t.name.Substring(prefix.Length), t => model.transform.InverseTransformPoint(t.position));
        }

        private static Vector3[] Sorted(Dictionary<string, Vector3> points, string prefix) =>
            points.Where(p => p.Key.StartsWith(prefix)).Select(p => p.Value).OrderBy(p => p.x).ToArray();

        private static GameObject LoadModel(string kit, string part)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
            if (model == null)
            {
                throw new FileNotFoundException("Export the cable car kit first (art/blender/lifts/cablecar/build_cablecar.py).", ModelPath(kit, part));
            }

            return model;
        }

        [MenuItem("Mogul/Build cable car prefabs")]
        public static void Build()
        {
            ModelImport.EnsurePaletteMaterial();
            ModelImport.EnsureRoofMaterials();
            var palette = ModelImport.EnsurePaletteDetailMaterial();
            var cover = ModelImport.EnsureCoverMaterial();
            ReimportWithSharedMaterials();
            Directory.CreateDirectory(PrefabFolder);

            var bullwheel = SavePrefab(null, "Bullwheel");
            foreach (var part in SharedParts.Skip(1))
            {
                SavePrefab(null, part);
            }

            var kits = new List<CableCarModelInfo.Kit>();
            foreach (var (typeId, kit, size) in Types)
            {
                var cabin = Lods(kit, "Cabin");
                var cabinPoints = Points(kit, "Cabin");
                kits.Add(new CableCarModelInfo.Kit
                {
                    TypeId = typeId,
                    CabinSize = size,
                    Base = Station(kit, "BaseStation", "Entrance"),
                    Top = Station(kit, "TopStation", "Exit"),
                    CabinDoorsClosed = SaveCabin(kit, false),
                    CabinDoorsOpen = SaveCabin(kit, true),
                    Cabin = cabin,
                    DoorsClosed = Lods(kit, "Doors_Closed"),
                    DoorsOpen = Lods(kit, "Doors_Open"),
                    CoverSubmesh = CoverSubmesh(kit, "Cabin"),
                    StandingPoints = cabinPoints.Where(p => p.Key.StartsWith("Stand_")).OrderBy(p => p.Key).Select(p => p.Value).ToArray(),
                    HangerPivot = cabinPoints["Hanger"],
                    CabinSize2D = new Vector2(cabin[0].bounds.size.z, FloorWidth(cabin[0])),
                });
            }

            var info = AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(InfoPath);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<CableCarModelInfo>();
                AssetDatabase.CreateAsset(info, InfoPath);
            }

            var head = Points(null, "Tower_Head");
            info.Kits = kits.ToArray();
            info.Bullwheel = bullwheel;
            info.BullwheelMeshes = Lods(null, "Bullwheel");
            info.TowerFoot = Lods(null, "Tower_Foot");
            info.TowerSection = Lods(null, "Tower_Section");
            info.TowerHead = Lods(null, "Tower_Head");
            info.TowerSaddles = Sorted(head, "Saddle_");
            info.TowerHaulRollers = Sorted(head, "Haul_");
            // The detailed kit carries the Detail UV and the AO colour (game-art-detail-cable-cars 5.1): the merged
            // towers, the generated plinth and the riders draw with the shared palette detail material, the station
            // roofs import on the Moderate detail roof (the snow switch swaps the level).
            info.Palette = palette;
            info.Cable = TowLiftPrefabBuilder.EnsureCableMaterial();
            info.Cover = cover;
            info.Roof = AssetDatabase.LoadAssetAtPath<Material>(Buildings.BuildingContent.RoofDetailMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate));
            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CableCars] {kits.Count} kits in {InfoPath}");
        }

        private static CableCarModelInfo.Station Station(string kit, string part, string access)
        {
            var points = Points(kit, part);
            var prefab = SavePrefab(kit, part);
            return new CableCarModelInfo.Station
            {
                Prefab = prefab,
                TrackSaddles = Sorted(points, "Saddle_"),
                HaulSaddles = Sorted(points, "Haul_"),
                StopPoints = Sorted(points, "Stop_"),
                BullwheelPivot = points["Bullwheel"],
                Access = points[access],
                PlinthOutline = points.Where(p => p.Key.StartsWith("Plinth_")).OrderBy(p => p.Key).Select(p => p.Value).ToArray(),
                Bounds = LoadMesh(kit, part, 0).bounds,
            };
        }

        private static GameObject SavePrefab(string kit, string part)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(kit, part));
            instance.name = Root(kit, part);
            if (part is "BaseStation" or "TopStation")
            {
                // The buildings' snow switch (game-art-detail-cable-cars 2.4, 5.2): the roofs follow the detail roof
                // level, the Heavy caps (roof lips, icicles, rolls, terrace snow) show only at Heavy.
                TowLiftPrefabBuilder.AddSnowSwitch(instance);
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(kit, part));
            Object.DestroyImmediate(instance);
            return prefab;
        }

        /// <summary>The cabin model with the door leaves of one pose as a child, both in one two-level LODGroup.</summary>
        private static GameObject SaveCabin(string kit, bool open)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(kit, "Cabin"));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = Root(kit, open ? "Cabin_DoorsOpen" : "Cabin_DoorsClosed");
            var doors = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(kit, open ? "Doors_Open" : "Doors_Closed"));
            PrefabUtility.UnpackPrefabInstance(doors, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            doors.transform.SetParent(root.transform, false);
            if (doors.TryGetComponent<LODGroup>(out var doorGroup))
            {
                Object.DestroyImmediate(doorGroup);
            }

            if (!root.TryGetComponent<LODGroup>(out var group))
            {
                group = root.AddComponent<LODGroup>();
            }

            var lods = group.GetLODs();
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var levels = new LOD[CableCarModelInfo.LodCount];
            for (var l = 0; l < levels.Length; l++)
            {
                var height = l < lods.Length ? lods[l].screenRelativeTransitionHeight : ModelImport.LiftLodHeights[l];
                levels[l] = new LOD(height, renderers.Where(r => r.name.EndsWith($"_LOD{l}")).Cast<Renderer>().ToArray());
            }

            group.SetLODs(levels);
            group.RecalculateBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CabinPrefabPath(kit, open));
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>The submesh index of MogulCoverGlass in a part's LOD0 renderer.</summary>
        public static int CoverSubmesh(string kit, string part)
        {
            var renderer = LoadModel(kit, part).GetComponentsInChildren<MeshRenderer>(true).First(r => r.name.EndsWith("_LOD0"));
            return Array.FindIndex(renderer.sharedMaterials, m => m != null && m.name == ModelImport.CoverMaterialName);
        }

        /// <summary>Width of the cabin floor (the walls' outside at floor level).</summary>
        private static float FloorWidth(Mesh cabin)
        {
            var floor = cabin.vertices.Where(v => Mathf.Abs(v.y) < 1e-3f).ToArray();
            return floor.Max(v => v.x) - floor.Min(v => v.x);
        }

        /// <summary>Re-imports the kit's models whose glass or roof material is not yet remapped to the shared one.</summary>
        private static void ReimportWithSharedMaterials()
        {
            var parts = Types.SelectMany(t => TypeParts.Select(p => (t.Kit, p))).Concat(SharedParts.Select(p => ((string)null, p)));
            foreach (var (kit, part) in parts)
            {
                var path = ModelPath(kit, part);
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                {
                    continue;
                }

                var remapped = importer.GetExternalObjectMap().Keys.Select(k => k.name).ToHashSet();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var used = model.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name);
                if (used.Any(n => !remapped.Contains(n)))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }
    }
}
