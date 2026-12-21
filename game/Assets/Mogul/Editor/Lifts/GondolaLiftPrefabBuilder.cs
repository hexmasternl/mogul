using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Gondola;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build gondola lift prefabs (game-play-gondola-lift tasks 3.1–3.2, game-art-detail-gondolas 3.1): makes
    /// sure MogulCabinGlass exists and the kit is imported with it (and the cabin body as the palette detail material),
    /// saves a prefab per station (with the buildings' snow switch) and bullwheel in Content/Prefabs/Lifts/Gondola, and fills the GondolaLiftModelInfo with the tower head and cabin meshes, their
    /// submeshes, the sitting points, the parking slots and the palette offsets of the six cabin colours.
    /// </summary>
    public static class GondolaLiftPrefabBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Lifts/Gondola/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Lifts/Gondola/";
        public const string InfoPath = PrefabFolder + "GondolaLiftModelInfo.asset";

        /// <summary>Blender kit name per type id (art/blender/lifts/gondola/gondola_kit.py TYPES).</summary>
        public static readonly (string TypeId, string Kit)[] Types =
        {
            (GondolaLiftCatalogue.Gondola8Id, "Eight"),
            (GondolaLiftCatalogue.Gondola10Id, "Ten"),
        };

        public static readonly string[] PrefabParts = { "BaseStation", "TopStation", "MidStation", "Bullwheel" };

        public static readonly string[] TypeParts =
            PrefabParts.Concat(new[] { "TowerHead_Support", "TowerHead_Compression", "Cabin_DoorsClosed", "Cabin_DoorsOpen" }).ToArray();

        /// <summary>
        /// Palette index (row × 8 + column, row 0 at v = 0) of each cabin colour's swatch, in
        /// <see cref="GondolaCabinColours"/> order (art/blender/mogul_blender.py SWATCHES: signal-red, rental-blue,
        /// cabin-green, lift-yellow, snow, graphite). The body's UVs sit on the first.
        /// </summary>
        public static readonly int[] ColourSwatches = { 37, 55, 61, 22, 0, 62 };

        public static string Root(string kit, string part) => $"Gondola_{kit}_{part}";

        public static string ModelPath(string kit, string part) => $"{ModelFolder}{Root(kit, part)}.fbx";

        public static string PrefabPath(string kit, string part) => $"{PrefabFolder}{Root(kit, part)}.prefab";

        public static Mesh LoadMesh(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath(kit, part)).OfType<Mesh>().FirstOrDefault(m => m.name == $"{Root(kit, part)}_LOD{lod}");

        private static Mesh[] Lods(string kit, string part) =>
            Enumerable.Range(0, GondolaLiftModelInfo.LodCount).Select(l => LoadMesh(kit, part, l)).ToArray();

        /// <summary>Centre UV of a palette swatch.</summary>
        public static Vector2 SwatchUv(int index) =>
            new Vector2((index % ModelImport.PaletteCells + 0.5f) / ModelImport.PaletteCells, (index / ModelImport.PaletteCells + 0.5f) / ModelImport.PaletteCells);

        /// <summary>The UV offset from the first cabin colour's swatch to each colour's swatch.</summary>
        public static Vector2[] ColourOffsets() => ColourSwatches.Select(i => SwatchUv(i) - SwatchUv(ColourSwatches[0])).ToArray();

        /// <summary>Child empties of a model whose name contains <paramref name="marker"/>, in its frame, ordered by name.</summary>
        public static Vector3[] Points(string kit, string part, string marker)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
            return model.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(marker))
                .OrderBy(t => t.name, StringComparer.Ordinal).Select(t => model.transform.InverseTransformPoint(t.position)).ToArray();
        }

        /// <summary>
        /// The cabin's submeshes from its LOD0 renderer: roof (the detail roof), windows (MogulCabinGlass) and body: of
        /// the two palette submeshes, the one whose UVs all sit on the first cabin colour's swatch.
        /// </summary>
        public static (int Roof, int Window, int Body) CabinSubmeshes(string kit, int lod = 0, string part = "Cabin_DoorsClosed")
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
            var renderer = model.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name.EndsWith($"_LOD{lod}"));
            var materials = renderer.sharedMaterials;
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var roof = Array.FindIndex(materials, m => m != null && RoofNames.Contains(m.name));
            var window = Array.FindIndex(materials, m => m != null && m.name == ModelImport.CabinGlassMaterialName);
            var uvs = mesh.uv;
            var red = SwatchUv(ColourSwatches[0]);
            var body = -1;
            for (var s = 0; s < materials.Length && s < mesh.subMeshCount; s++)
            {
                if (materials[s] != null && s > 0 && PaletteNames.Contains(materials[s].name)
                    && mesh.GetIndices(s).All(i => (uvs[i] - red).sqrMagnitude < 1e-6f))
                {
                    body = s;
                }
            }

            return (roof, window, body);
        }

        /// <summary>The cabin roof's material: the Moderate detail roof (detailed kit) or the old slate roof.</summary>
        private static readonly string[] RoofNames =
        {
            Path.GetFileNameWithoutExtension(Buildings.BuildingContent.RoofDetailMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate)),
            ModelImport.RoofMaterials[0].Name,
        };

        /// <summary>The palette materials the cabin body may import as: the palette detail material or the old palette.</summary>
        private static readonly string[] PaletteNames = { ModelImport.DetailMaterialName, ModelImport.PaletteMaterialName };

        [MenuItem("Mogul/Build gondola lift prefabs")]
        public static void Build()
        {
            var glass = ModelImport.EnsureCabinGlassMaterial();
            Reimport();
            Directory.CreateDirectory(PrefabFolder);
            var kits = new List<GondolaLiftModelInfo.Kit>();
            foreach (var (typeId, kit) in Types)
            {
                var prefabs = new Dictionary<string, GameObject>();
                foreach (var part in PrefabParts)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
                    if (model == null)
                    {
                        throw new FileNotFoundException("Export the gondola kit first (art/blender/lifts/gondola/build_gondola.py).", ModelPath(kit, part));
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name = Root(kit, part);
                    if (part != "Bullwheel")
                    {
                        // The buildings' snow switch (game-art-detail-gondolas 1.2): the hall roofs follow the detail
                        // roof level, the Heavy caps (roof lip, icicles, banks, rolls) show only at Heavy.
                        TowLiftPrefabBuilder.AddSnowSwitch(instance);
                    }

                    prefabs[part] = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(kit, part));
                    Object.DestroyImmediate(instance);
                }

                var (roof, window, body) = CabinSubmeshes(kit);
                var closed = Lods(kit, "Cabin_DoorsClosed");
                kits.Add(new GondolaLiftModelInfo.Kit
                {
                    TypeId = typeId,
                    BaseStation = prefabs["BaseStation"],
                    TopStation = prefabs["TopStation"],
                    MidStation = prefabs["MidStation"],
                    Bullwheel = prefabs["Bullwheel"],
                    HeadSupport = Lods(kit, "TowerHead_Support"),
                    HeadCompression = Lods(kit, "TowerHead_Compression"),
                    CabinClosed = closed,
                    CabinOpen = Lods(kit, "Cabin_DoorsOpen"),
                    RoofSubmesh = roof,
                    WindowSubmesh = window,
                    BodySubmesh = body,
                    SittingPoints = Points(kit, "Cabin_DoorsClosed", "SitPoint"),
                    ParkingSlots = Points(kit, "BaseStation", "ParkingSlot"),
                    CabinWidth = BodyWidth(closed[0], body),
                });
            }

            var info = AssetDatabase.LoadAssetAtPath<GondolaLiftModelInfo>(InfoPath);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<GondolaLiftModelInfo>();
                AssetDatabase.CreateAsset(info, InfoPath);
            }

            info.Kits = kits.ToArray();
            info.TowerFoundation = Enumerable.Range(0, GondolaLiftModelInfo.LodCount)
                .Select(l => ChairLiftPrefabBuilder.LoadMesh(null, "Tower_Foundation", l)).ToArray();
            info.TowerMastSegment = Enumerable.Range(0, GondolaLiftModelInfo.LodCount)
                .Select(l => DetachableLiftPrefabBuilder.LoadMesh(null, "Tower_MastSegment_L", l)).ToArray();
            info.ColourOffsets = ColourOffsets();
            // The detailed models carry the Detail UV and the AO colour (game-art-detail-gondolas 3.1): the merged
            // towers and the instanced cabins draw with the shared palette detail material (instanced), the cabin
            // roofs with the Moderate detail roof.
            info.Palette = ModelImport.EnsurePaletteDetailMaterial();
            info.Cable = TowLiftPrefabBuilder.EnsureCableMaterial();
            info.Glass = glass;
            info.Roof = AssetDatabase.LoadAssetAtPath<Material>(Buildings.BuildingContent.RoofDetailMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate));
            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GondolaLifts] {kits.Count} kits in {InfoPath}");
        }

        /// <summary>Re-imports the kit's models whose window material is not yet remapped to MogulCabinGlass.</summary>
        private static void Reimport()
        {
            foreach (var (_, kit) in Types)
            {
                foreach (var part in TypeParts)
                {
                    var path = ModelPath(kit, part);
                    if (AssetImporter.GetAtPath(path) is ModelImporter importer
                        && !importer.GetExternalObjectMap().Any(e => e.Key.name == ModelImport.CabinGlassMaterialName))
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
        }

        /// <summary>Width across the line of a cabin's body submesh (its outer walls).</summary>
        public static float BodyWidth(Mesh cabin, int body)
        {
            if (body < 0)
            {
                return 0f;
            }

            var vertices = cabin.vertices;
            var used = cabin.GetIndices(body).Select(i => vertices[i]).Where(v => v.y < -1.5f).ToArray();
            // The open door leaves stand outside the wall; the wall's own corners bound the width.
            var xs = used.Select(v => v.x).ToArray();
            var left = xs.Min();
            var right = xs.Where(x => x < -left + 0.01f).Max();
            return right - left;
        }
    }
}
