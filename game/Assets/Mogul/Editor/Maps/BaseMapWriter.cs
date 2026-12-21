using System;
using System.IO;
using Mogul.Editor.Import;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Writes a generated base map to the committed assets in Content/Maps/Base (design §6): the four
    /// TerrainData tiles with layers and tree prototypes, BaseHeights.bytes, SnowMask.png, Backdrop.asset and
    /// BaseMap.asset. Existing assets are updated in place, so their GUIDs stay the same and a second run with
    /// the same settings changes nothing.
    /// </summary>
    public static class BaseMapWriter
    {
        /// <summary>The folder every map's own folder sits in (game-play-map-selection design §3).</summary>
        public const string MapsFolder = "Assets/Mogul/Content/Maps/";

        /// <summary>The base map's folder; the constants below are its files. Other maps have the same files in their own folder.</summary>
        public const string Folder = MapsFolder + "Base/";
        public const string SettingsPath = Folder + "BaseMapSettings.asset";
        public const string DefinitionPath = Folder + "BaseMap.asset";
        public const string HeightsPath = Folder + "BaseHeights.bytes";
        public const string SmallCoverPath = Folder + "SmallCover.bytes";

        /// <summary>The small-cover prefabs in <see cref="SmallCoverKind"/> order (game-art-detail-nature 5.4).</summary>
        public static readonly string[] SmallCoverPrefabs = { "Shrub_Pine", "Shrub_Juniper", "Shrub_Rose", "Log_A", "Log_B" };
        public const string SnowMaskPath = Folder + "SnowMask.png";
        public const string BackdropPath = Folder + "Backdrop.asset";

        /// <summary>Tree prototypes in order; the definition records what each one stands for.</summary>
        public static readonly (string Prefab, PrototypeKind Kind)[] Prototypes =
        {
            ("Spruce_A", PrototypeKind.Spruce), ("Spruce_B", PrototypeKind.Spruce), ("Spruce_C", PrototypeKind.Spruce),
            ("Pine_A", PrototypeKind.Pine), ("Pine_B", PrototypeKind.Pine), ("Pine_C", PrototypeKind.Pine),
            ("Larch_A", PrototypeKind.Larch), ("Larch_B", PrototypeKind.Larch),
            ("Boulder_A", PrototypeKind.Boulder), ("Boulder_B", PrototypeKind.Boulder),
            ("Boulder_C", PrototypeKind.Boulder), ("Boulder_D", PrototypeKind.Boulder),
            ("Outcrop_A", PrototypeKind.Outcrop), ("Outcrop_B", PrototypeKind.Outcrop),
        };

        public static string TilePath(int tx, int tz) => TilePath(Folder, tx, tz);

        public static string TilePath(string folder, int tx, int tz) => $"{folder}Tile_{tx}_{tz}.asset";

        public static string DefinitionPathIn(string folder) => folder + "BaseMap.asset";

        public static string HeightsPathIn(string folder) => folder + "BaseHeights.bytes";

        public static string SmallCoverPathIn(string folder) => folder + "SmallCover.bytes";

        public static string SnowMaskPathIn(string folder) => folder + "SnowMask.png";

        public static string BackdropPathIn(string folder) => folder + "Backdrop.asset";

        public static string PreviewPathIn(string folder) => folder + "Preview.png";

        /// <summary>The map folder an asset lives in ("Assets/…/Maps/LowRange/"); the base map's folder for an asset not on disk.</summary>
        public static string FolderOf(UnityEngine.Object asset)
        {
            var path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;
            return string.IsNullOrEmpty(path) ? Folder : Path.GetDirectoryName(path).Replace('\\', '/') + "/";
        }

        public static BaseMapSettingsAsset LoadOrCreateSettings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<BaseMapSettingsAsset>(SettingsPath);
            if (asset == null)
            {
                Directory.CreateDirectory(Folder);
                asset = ScriptableObject.CreateInstance<BaseMapSettingsAsset>();
                AssetDatabase.CreateAsset(asset, SettingsPath);
                AssetDatabase.SaveAssets();
            }

            return asset;
        }

        /// <summary>
        /// Writes the map into the folder of its settings asset (<c>Content/Maps/&lt;Folder&gt;/</c>), so every catalogue
        /// map keeps its files next to its settings (game-play-map-selection 2.4).
        /// </summary>
        public static BaseMapDefinition Write(GeneratedMap map, AuditReport report, BaseMapSettingsAsset settings)
        {
            var folder = FolderOf(settings);
            var field = map.Heights;
            var cells = field.SizeX - 1;
            if (field.SizeX != field.SizeZ || cells % BaseMapDefinition.TilesPerSide != 0 || !math.ispow2(cells / BaseMapDefinition.TilesPerSide))
            {
                throw new ArgumentException($"A {field.SizeX}² grid cannot be split into {BaseMapDefinition.TilesPerSide}² power-of-two tiles.");
            }

            Directory.CreateDirectory(folder);
            try
            {
                EditorUtility.DisplayProgressBar("Writing base map", "Shared assets", 0f);
                var layers = TerrainAssetFactory.EnsureLayers();
                var terrainMaterial = TerrainAssetFactory.EnsureTerrainMaterial();
                var backdropMaterial = TerrainAssetFactory.EnsureBackdropMaterial();
                var prototypes = LoadPrototypes();

                EditorUtility.DisplayProgressBar("Writing base map", "Heights", 0.1f);
                File.WriteAllBytes(HeightsPathIn(folder), field.ToBytes(ProfileOf(map)));
                AssetDatabase.ImportAsset(HeightsPathIn(folder), ImportAssetOptions.ForceUpdate);

                EditorUtility.DisplayProgressBar("Writing base map", "Snow mask", 0.2f);
                WriteSnowMask(map, folder);

                var definition = LoadOrCreate<BaseMapDefinition>(DefinitionPathIn(folder));
                for (var tz = 0; tz < BaseMapDefinition.TilesPerSide; tz++)
                {
                    for (var tx = 0; tx < BaseMapDefinition.TilesPerSide; tx++)
                    {
                        EditorUtility.DisplayProgressBar("Writing base map", $"Tile {tx},{tz}", 0.3f + 0.15f * (tz * 2 + tx));
                        definition.Tiles[tz * BaseMapDefinition.TilesPerSide + tx] = WriteTile(map, folder, tx, tz, layers, prototypes);
                    }
                }

                EditorUtility.DisplayProgressBar("Writing base map", "Backdrop", 0.9f);
                var backdrop = WriteBackdrop(map, folder);

                definition.SettingsHash = BaseMapSettingsAsset.Hash(map.Settings);
                definition.GeneratorVersion = BaseMapSettings.GeneratorVersion;
                definition.Seed = map.Settings.Seed;
                definition.Settings = settings;
                definition.TerrainMaterial = terrainMaterial;
                definition.Heights = AssetDatabase.LoadAssetAtPath<TextAsset>(HeightsPathIn(folder));
                WriteSmallCover(map, definition);
                definition.SnowMask = AssetDatabase.LoadAssetAtPath<Texture2D>(SnowMaskPathIn(folder));
                definition.Backdrop = backdrop;
                definition.BackdropMaterial = backdropMaterial;
                definition.MountainHut = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.BuildingPrefabFolder + "MountainHut.prefab");
                definition.HayBarn = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.BuildingPrefabFolder + "HayBarn.prefab");
                definition.PrototypeKinds = Array.ConvertAll(Prototypes, p => p.Kind);
                definition.Tracks = new System.Collections.Generic.List<TerrainTrack>(map.Tracks);
                definition.Shacks = new System.Collections.Generic.List<ShackPlacement>(map.Shacks);
                definition.Viewpoints = new System.Collections.Generic.List<float2>(map.Viewpoints);
                definition.Corridor = new System.Collections.Generic.List<float2>(map.Corridor);
                definition.AuditPassed = report.Passed;
                definition.AuditReport = report.ToString();
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssets();
                return definition;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static GameObject[] LoadPrototypes()
        {
            var prefabs = new GameObject[Prototypes.Length];
            for (var i = 0; i < Prototypes.Length; i++)
            {
                var path = ModelImport.NaturePrefabFolder + Prototypes[i].Prefab + ".prefab";
                prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefabs[i] == null)
                {
                    throw new FileNotFoundException("Build the model prefabs first (Mogul > Build model prefabs).", path);
                }
            }

            return prefabs;
        }

        private static TerrainData WriteTile(GeneratedMap map, string folder, int tx, int tz, TerrainLayer[] layers, GameObject[] prototypes)
        {
            var field = map.Heights;
            var cells = (field.SizeX - 1) / BaseMapDefinition.TilesPerSide;
            var resolution = cells + 1;
            var data = LoadOrCreate<TerrainData>(TilePath(folder, tx, tz));
            var profile = ProfileOf(map);

            data.heightmapResolution = resolution;
            data.size = new Vector3(BaseMapDefinition.TileSize, profile.StoredRange, BaseMapDefinition.TileSize);
            var heights = new float[resolution, resolution];
            for (var z = 0; z < resolution; z++)
            {
                for (var x = 0; x < resolution; x++)
                {
                    var altitude = field[tx * cells + x, tz * cells + z];
                    heights[z, x] = math.saturate((altitude - profile.StoredMin) / profile.StoredRange);
                }
            }

            data.SetHeights(0, 0, heights);

            // One splat pixel per grid cell, taking the cell's south-west sample.
            data.terrainLayers = layers;
            data.alphamapResolution = cells;
            data.baseMapResolution = math.min(1024, cells);
            var alphas = new float[cells, cells, 4];
            for (var z = 0; z < cells; z++)
            {
                for (var x = 0; x < cells; x++)
                {
                    var i = ((tz * cells + z) * field.SizeX + tx * cells + x) * 4;
                    for (var l = 0; l < 4; l++)
                    {
                        alphas[z, x, l] = map.Splat[i + l] / 255f;
                    }
                }
            }

            data.SetAlphamaps(0, 0, alphas);

            data.treePrototypes = Array.ConvertAll(prototypes, p => new TreePrototype { prefab = p });
            var origin = BaseMapDefinition.TileOrigin(profile, tx, tz);
            var instances = new System.Collections.Generic.List<TreeInstance>();
            foreach (var tree in map.Trees)
            {
                if (InTile(tree.Position, tx, tz))
                {
                    instances.Add(Instance(field, profile, origin, tree.Position, PrototypeFor((PrototypeKind)(byte)tree.Species, tree.Position),
                        tree.Scale, tree.RotationDegrees));
                }
            }

            foreach (var rock in map.Rocks)
            {
                if (InTile(rock.Position, tx, tz))
                {
                    var kind = rock.Kind == RockKind.Boulder ? PrototypeKind.Boulder : PrototypeKind.Outcrop;
                    instances.Add(Instance(field, profile, origin, rock.Position, PrototypeFor(kind, rock.Position), rock.Scale, rock.RotationDegrees));
                }
            }

            data.SetTreeInstances(instances.ToArray(), false);
            data.RefreshPrototypes();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static bool InTile(float2 p, int tx, int tz) =>
            math.clamp((int)(p.x / BaseMapDefinition.TileSize), 0, 1) == tx &&
            math.clamp((int)(p.y / BaseMapDefinition.TileSize), 0, 1) == tz;

        /// <summary>
        /// Writes the map's small cover to SmallCover.bytes and points the definition at it and at the small-cover
        /// prefabs (game-art-detail-nature 5.4). The definition is saved by the caller.
        /// </summary>
        public static void WriteSmallCover(GeneratedMap map, BaseMapDefinition definition)
        {
            var path = SmallCoverPathIn(FolderOf(definition));
            File.WriteAllBytes(path, SmallCoverCodec.Write(map.SmallCover));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            definition.SmallCover = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            definition.SmallCoverPrefabs = Array.ConvertAll(SmallCoverPrefabs,
                name => AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + name + ".prefab"));
            EditorUtility.SetDirty(definition);
        }

        /// <summary>The variant of a kind is picked from a hash of the position, so variants mix evenly and never change.</summary>
        public static int PrototypeFor(PrototypeKind kind, float2 position)
        {
            var first = Array.FindIndex(Prototypes, p => p.Kind == kind);
            var count = Array.FindAll(Prototypes, p => p.Kind == kind).Length;
            var hash = math.hash(new int2((int)math.round(position.x * 10f), (int)math.round(position.y * 10f)));
            return first + (int)(hash % (uint)count);
        }

        /// <summary>The altitude profile a generated map is written over: its settings' profile.</summary>
        private static MapProfile ProfileOf(GeneratedMap map) => map.Settings.Profile;

        private static TreeInstance Instance(HeightField field, MapProfile profile, Vector3 origin, float2 position, int prototype, float scale, float yawDegrees)
        {
            var altitude = field.AltitudeAt(position.x, position.y);
            return new TreeInstance
            {
                prototypeIndex = prototype,
                position = new Vector3(
                    (position.x - origin.x) / BaseMapDefinition.TileSize,
                    math.saturate((altitude - profile.StoredMin) / profile.StoredRange),
                    (position.y - origin.z) / BaseMapDefinition.TileSize),
                widthScale = scale,
                heightScale = scale,
                rotation = math.radians(yawDegrees),
                color = Color.white,
                lightmapColor = Color.white,
            };
        }

        public static void WriteSnowMask(GeneratedMap map) => WriteSnowMask(map, Folder);

        public static void WriteSnowMask(GeneratedMap map, string folder)
        {
            var snowMaskPath = SnowMaskPathIn(folder);
            const int size = SnowMaskBuilder.DefaultSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            texture.SetPixelData(SnowMaskBuilder.Build(map, size), 0);
            texture.Apply();
            File.WriteAllBytes(snowMaskPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(snowMaskPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(snowMaskPath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        private static Mesh WriteBackdrop(GeneratedMap map, string folder)
        {
            var (vertices, triangles) = BackdropBuilder.Build(map.Settings, map.Heights);
            var mesh = LoadOrCreate<Mesh>(BackdropPathIn(folder));
            mesh.Clear();
            mesh.name = "Backdrop";
            mesh.vertices = Array.ConvertAll(vertices, v => new Vector3(v.x, v.y, v.z));

            // Make sure the faces point up (Unity's front faces wind clockwise): flip the winding if the first one looks down.
            var a = mesh.vertices[triangles[0]];
            var normal = Vector3.Cross(mesh.vertices[triangles[1]] - a, mesh.vertices[triangles[2]] - a);
            if (normal.y < 0f)
            {
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);
                }
            }

            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static T LoadOrCreate<T>(string path) where T : UnityEngine.Object, new()
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = typeof(ScriptableObject).IsAssignableFrom(typeof(T))
                ? (T)(UnityEngine.Object)ScriptableObject.CreateInstance(typeof(T))
                : new T();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
