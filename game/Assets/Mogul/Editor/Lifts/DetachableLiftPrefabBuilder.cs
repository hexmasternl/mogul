using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Detachable;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build detachable lift prefabs (detachable task 4.7, game-art-detail-detachable-lifts 4.1): makes sure
    /// MogulChairCover exists and the kit is
    /// imported with it, saves a prefab per terminal (with the buildings' snow switch) and bullwheel in
    /// Content/Prefabs/Lifts/Detachable, and fills the
    /// DetachableLiftModelInfo with the tower and chair meshes, the cover submesh and the sitting points.
    /// </summary>
    public static class DetachableLiftPrefabBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Lifts/Detachable/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Lifts/Detachable/";
        public const string InfoPath = PrefabFolder + "DetachableLiftModelInfo.asset";

        /// <summary>Blender kit name per type id (art/blender/lifts/detachable/detach_kit.py TYPES).</summary>
        public static readonly (string TypeId, string Kit)[] Types =
        {
            (DetachableLiftCatalogue.QuadId, "Quad"),
            (DetachableLiftCatalogue.SixId, "Six"),
            (DetachableLiftCatalogue.EightId, "Eight"),
        };

        /// <summary>The chair part per pose, in <see cref="DetachableChairPose"/> order.</summary>
        public static readonly string[] ChairParts =
        {
            "Chair_BarUp", "Chair_BarDown", "Chair_BarUp_CoverOpen", "Chair_BarDown_CoverOpen", "Chair_BarDown_CoverClosed", "Chair_BarUp_CoverClosed",
        };

        public static readonly string[] TypeParts =
            new[] { "BaseTerminal", "TopTerminal", "Bullwheel", "TowerHead_Support", "TowerHead_Compression" }.Concat(ChairParts).ToArray();

        public static readonly string[] SharedParts = { "Tower_MastSegment_L" };

        public static string Root(string kit, string part) => kit == null ? $"Detachable_{part}" : $"Detachable_{kit}_{part}";

        public static string ModelPath(string kit, string part) => $"{ModelFolder}{Root(kit, part)}.fbx";

        public static string PrefabPath(string kit, string part) => $"{PrefabFolder}{Root(kit, part)}.prefab";

        public static Mesh LoadMesh(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath(kit, part)).OfType<Mesh>().FirstOrDefault(m => m.name == $"{Root(kit, part)}_LOD{lod}");

        private static Mesh[] Lods(string kit, string part) =>
            Enumerable.Range(0, DetachableLiftModelInfo.LodCount).Select(l => LoadMesh(kit, part, l)).ToArray();

        /// <summary>The sitting point empties of a chair model, in its frame, ordered by name.</summary>
        public static Vector3[] SittingPoints(string kit)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, "Chair_BarUp"));
            return model.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("SitPoint"))
                .OrderBy(t => t.name).Select(t => model.transform.InverseTransformPoint(t.position)).ToArray();
        }

        /// <summary>The submesh index of the cover in a cover pose's LOD0 (its renderer material named MogulChairCover).</summary>
        public static int CoverSubmesh(string kit, string part)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
            var renderer = model.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name.EndsWith("_LOD0"));
            return Array.FindIndex(renderer.sharedMaterials, m => m != null && m.name == ModelImport.ChairCoverMaterialName);
        }

        [MenuItem("Mogul/Build detachable lift prefabs")]
        public static void Build()
        {
            var cover = ModelImport.EnsureChairCoverMaterial();
            ReimportWithCover();
            Directory.CreateDirectory(PrefabFolder);
            var kits = new List<DetachableLiftModelInfo.Kit>();
            foreach (var (typeId, kit) in Types)
            {
                var prefabs = new Dictionary<string, GameObject>();
                foreach (var part in new[] { "BaseTerminal", "TopTerminal", "Bullwheel" })
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
                    if (model == null)
                    {
                        throw new FileNotFoundException("Export the detachable kit first (art/blender/lifts/detachable/build_detachable.py).", ModelPath(kit, part));
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name = Root(kit, part);
                    if (part is "BaseTerminal" or "TopTerminal")
                    {
                        // The buildings' snow switch (game-art-detail-detachable-lifts 4.1, 4.2): the curved roof and
                        // the machine-room roof follow the detail roof level, the Heavy caps show only at Heavy.
                        TowLiftPrefabBuilder.AddSnowSwitch(instance);
                    }

                    prefabs[part] = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(kit, part));
                    Object.DestroyImmediate(instance);
                }

                kits.Add(new DetachableLiftModelInfo.Kit
                {
                    TypeId = typeId,
                    BaseTerminal = prefabs["BaseTerminal"],
                    TopTerminal = prefabs["TopTerminal"],
                    Bullwheel = prefabs["Bullwheel"],
                    HeadSupport = Lods(kit, "TowerHead_Support"),
                    HeadCompression = Lods(kit, "TowerHead_Compression"),
                    Chairs = ChairParts.SelectMany(p => Lods(kit, p)).ToArray(),
                    CoverSubmesh = CoverSubmesh(kit, "Chair_BarDown_CoverClosed"),
                    SittingPoints = SittingPoints(kit),
                    SeatWidth = SeatWidth(LoadMesh(kit, "Chair_BarUp", 0)),
                });
            }

            var info = AssetDatabase.LoadAssetAtPath<DetachableLiftModelInfo>(InfoPath);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<DetachableLiftModelInfo>();
                AssetDatabase.CreateAsset(info, InfoPath);
            }

            info.Kits = kits.ToArray();
            info.TowerFoundation = Enumerable.Range(0, DetachableLiftModelInfo.LodCount)
                .Select(l => ChairLiftPrefabBuilder.LoadMesh(null, "Tower_Foundation", l)).ToArray();
            info.TowerMastSegment = Lods(null, "Tower_MastSegment_L");
            info.GripToSeat = DetachableLiftCatalogue.GripToSeat;
            // The detailed models carry the Detail UV and the AO colour (game-art-detail-detachable-lifts 4.1): the
            // merged towers and the instanced chairs draw with the shared palette detail material.
            info.Palette = ModelImport.EnsurePaletteDetailMaterial();
            info.Cable = TowLiftPrefabBuilder.EnsureCableMaterial();
            info.Cover = cover;
            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DetachableLifts] {kits.Count} kits in {InfoPath}");
        }

        /// <summary>Re-imports the kit's models whose cover material is not yet remapped to MogulChairCover.</summary>
        private static void ReimportWithCover()
        {
            foreach (var (_, kit) in Types)
            {
                foreach (var part in ChairParts.Skip(2))
                {
                    var path = ModelPath(kit, part);
                    if (AssetImporter.GetAtPath(path) is ModelImporter importer
                        && !importer.GetExternalObjectMap().Any(e => e.Key.name == ModelImport.ChairCoverMaterialName))
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
        }

        /// <summary>Width of the seat pads: the extent in X of the vertices at the seat surface height.</summary>
        public static float SeatWidth(Mesh chair)
        {
            var seat = chair.vertices.Where(v => Mathf.Abs(v.y + DetachableLiftCatalogue.GripToSeat) < 1e-3f && Mathf.Abs(v.z) < 0.31f).ToArray();
            return seat.Length == 0 ? 0f : seat.Max(v => v.x) - seat.Min(v => v.x);
        }
    }
}
