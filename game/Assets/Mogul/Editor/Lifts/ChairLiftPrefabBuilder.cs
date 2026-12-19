using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Chair;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build chairlift prefabs (chair task 4.7): a prefab per exported station and bullwheel in
    /// Content/Prefabs/Lifts/Chair, and the ChairLiftModelInfo with the tower and chair meshes and sitting points.
    /// </summary>
    public static class ChairLiftPrefabBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Lifts/Chair/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Lifts/Chair/";
        public const string InfoPath = PrefabFolder + "ChairLiftModelInfo.asset";

        /// <summary>Blender kit name per type id (art/blender/lifts/chair/chair_kit.py TYPES).</summary>
        public static readonly (string TypeId, string Kit)[] Types =
        {
            (ChairLiftCatalogue.DoubleId, "Double"),
            (ChairLiftCatalogue.TripleId, "Triple"),
            (ChairLiftCatalogue.QuadId, "Quad"),
        };

        public static readonly string[] TypeParts =
        {
            "BaseStation", "TopStation", "Bullwheel", "TowerHead_Support", "TowerHead_Compression", "Chair_BarUp", "Chair_BarDown",
        };

        public static readonly string[] SharedParts = { "Tower_Foundation", "Tower_MastSegment", "Tower_Ladder" };

        public static string Root(string kit, string part) => kit == null ? $"ChairLift_{part}" : $"ChairLift_{kit}_{part}";

        public static string ModelPath(string kit, string part) => $"{ModelFolder}{Root(kit, part)}.fbx";

        public static string PrefabPath(string kit, string part) => $"{PrefabFolder}{Root(kit, part)}.prefab";

        public static Mesh LoadMesh(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath(kit, part)).OfType<Mesh>().FirstOrDefault(m => m.name == $"{Root(kit, part)}_LOD{lod}");

        private static Mesh[] Lods(string kit, string part) =>
            Enumerable.Range(0, ChairLiftModelInfo.LodCount).Select(l => LoadMesh(kit, part, l)).ToArray();

        /// <summary>The sitting point empties of a chair model, in its frame, ordered by name.</summary>
        public static Vector3[] SittingPoints(string kit)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, "Chair_BarUp"));
            return model.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("SitPoint"))
                .OrderBy(t => t.name).Select(t => model.transform.InverseTransformPoint(t.position)).ToArray();
        }

        [MenuItem("Mogul/Build chairlift prefabs")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabFolder);
            var kits = new List<ChairLiftModelInfo.Kit>();
            foreach (var (typeId, kit) in Types)
            {
                var prefabs = new Dictionary<string, GameObject>();
                foreach (var part in new[] { "BaseStation", "TopStation", "Bullwheel" })
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
                    if (model == null)
                    {
                        throw new FileNotFoundException("Export the chairlift kit first (art/blender/lifts/chair/build_chair.py).", ModelPath(kit, part));
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name = Root(kit, part);
                    if (part is "BaseStation" or "TopStation")
                    {
                        // The buildings' snow switch: roofs follow the detail roof level, the Heavy caps only at Heavy.
                        TowLiftPrefabBuilder.AddSnowSwitch(instance);
                    }

                    prefabs[part] = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(kit, part));
                    Object.DestroyImmediate(instance);
                }

                var points = SittingPoints(kit);
                kits.Add(new ChairLiftModelInfo.Kit
                {
                    TypeId = typeId,
                    BaseStation = prefabs["BaseStation"],
                    TopStation = prefabs["TopStation"],
                    Bullwheel = prefabs["Bullwheel"],
                    HeadSupport = Lods(kit, "TowerHead_Support"),
                    HeadCompression = Lods(kit, "TowerHead_Compression"),
                    ChairBarUp = Lods(kit, "Chair_BarUp"),
                    ChairBarDown = Lods(kit, "Chair_BarDown"),
                    SittingPoints = points,
                    SeatWidth = SeatWidth(LoadMesh(kit, "Chair_BarUp", 0)),
                });
            }

            var info = AssetDatabase.LoadAssetAtPath<ChairLiftModelInfo>(InfoPath);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<ChairLiftModelInfo>();
                AssetDatabase.CreateAsset(info, InfoPath);
            }

            info.Kits = kits.ToArray();
            info.TowerFoundation = Lods(null, "Tower_Foundation");
            info.TowerMastSegment = Lods(null, "Tower_MastSegment");
            info.TowerLadder = Lods(null, "Tower_Ladder");
            info.GripToSeat = ChairLiftCatalogue.GripToSeat;
            // The detailed models carry the Detail UV and the AO colour (game-art-detail-chair-lifts 5.1): the merged
            // towers and the instanced chairs draw with the shared palette detail material.
            info.Palette = ModelImport.EnsurePaletteDetailMaterial();
            info.Cable = TowLiftPrefabBuilder.EnsureCableMaterial();
            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChairLifts] {kits.Count} kits in {InfoPath}");
        }

        /// <summary>Width of the seat cushions: the extent in X of the vertices at the seat surface height.</summary>
        public static float SeatWidth(Mesh chair)
        {
            var seat = chair.vertices.Where(v => Mathf.Abs(v.y + ChairLiftCatalogue.GripToSeat) < 1e-3f && v.z > -0.27f).ToArray();
            return seat.Length == 0 ? 0f : seat.Max(v => v.x) - seat.Min(v => v.x);
        }
    }
}
