using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>What a terrain tree prototype stands for: a tree species or a kind of rock.</summary>
    public enum PrototypeKind : byte
    {
        Spruce = 0,
        Pine = 1,
        Larch = 2,
        Boulder = 10,
        Outcrop = 11,
    }

    /// <summary>
    /// The committed base map (<c>BaseMap.asset</c>, design §6): references to the generated tiles, heights,
    /// snow mask and backdrop, plus the data the terrain does not hold itself (roads, paths, shacks,
    /// viewpoints, the corridor) and the audit result at generation time. Trees and rocks live only in the
    /// tiles' tree instances; <see cref="BuildCover"/> reads them back for the audit.
    /// </summary>
    public sealed class BaseMapDefinition : ScriptableObject
    {
        public const int TilesPerSide = 2;
        public const float TileSize = MapAltitude.MapSize / TilesPerSide;

        /// <summary>World Y of the bottom of every tile, and the height range they cover.</summary>
        public const float TileBaseY = -50f;
        public const float TileHeight = MapAltitude.StoredMax - MapAltitude.StoredMin;

        [Header("Generation")]
        public string SettingsHash;
        public int GeneratorVersion;
        public int Seed;
        public BaseMapSettingsAsset Settings;

        [Header("Assets")]
        [Tooltip("Row-major by tile: index = tz * 2 + tx (tx east, tz north).")]
        public TerrainData[] Tiles = new TerrainData[TilesPerSide * TilesPerSide];
        public Material TerrainMaterial;
        public TextAsset Heights;

        /// <summary>The committed small cover (SmallCoverCodec) and its prefabs in SmallCoverKind order (game-art-detail-nature D5).</summary>
        public TextAsset SmallCover;
        public GameObject[] SmallCoverPrefabs = Array.Empty<GameObject>();
        public Texture2D SnowMask;
        public Mesh Backdrop;
        public Material BackdropMaterial;
        public GameObject MountainHut;
        public GameObject HayBarn;

        [Tooltip("For each terrain tree prototype: what it represents.")]
        public PrototypeKind[] PrototypeKinds = Array.Empty<PrototypeKind>();

        [Header("Cover kept outside the terrain")]
        public List<TerrainTrack> Tracks = new List<TerrainTrack>();
        public List<ShackPlacement> Shacks = new List<ShackPlacement>();
        public List<float2> Viewpoints = new List<float2>();
        public List<float2> Corridor = new List<float2>();

        [Header("Audit at generation")]
        public bool AuditPassed;
        [TextArea(4, 30)] public string AuditReport;

        /// <summary>World position of a tile's south-west corner.</summary>
        public static Vector3 TileOrigin(int tx, int tz) => new Vector3(tx * TileSize, TileBaseY, tz * TileSize);

        public HeightField LoadHeightField() => HeightField.FromBytes(Heights.bytes);

        /// <summary>The committed small cover; empty when the map has none.</summary>
        public List<SmallCoverPlacement> LoadSmallCover() => SmallCoverCodec.Read(SmallCover != null ? SmallCover.bytes : null);

        /// <summary>The map's cover as the audit sees it: tracks, shacks and viewpoints from this asset, trees and rocks from the tiles.</summary>
        public MapCover BuildCover()
        {
            var cover = new MapCover();
            cover.Tracks.AddRange(Tracks);
            cover.Shacks.AddRange(Shacks);
            cover.Viewpoints.AddRange(Viewpoints);
            for (var tz = 0; tz < TilesPerSide; tz++)
            {
                for (var tx = 0; tx < TilesPerSide; tx++)
                {
                    var tile = Tiles[tz * TilesPerSide + tx];
                    if (tile == null)
                    {
                        continue;
                    }

                    var origin = TileOrigin(tx, tz);
                    foreach (var instance in tile.treeInstances)
                    {
                        var position = new float2(origin.x + instance.position.x * TileSize, origin.z + instance.position.z * TileSize);
                        var kind = PrototypeKinds[instance.prototypeIndex];
                        var yaw = math.degrees(instance.rotation);
                        switch (kind)
                        {
                            case PrototypeKind.Boulder:
                            case PrototypeKind.Outcrop:
                                cover.Rocks.Add(new RockPlacement
                                {
                                    Kind = kind == PrototypeKind.Boulder ? RockKind.Boulder : RockKind.Outcrop,
                                    Position = position,
                                    Scale = instance.widthScale,
                                    RotationDegrees = yaw,
                                });
                                break;
                            default:
                                cover.Trees.Add(new TreePlacement
                                {
                                    Species = (TreeSpecies)(byte)kind,
                                    Position = position,
                                    Scale = instance.widthScale,
                                    RotationDegrees = yaw,
                                });
                                break;
                        }
                    }
                }
            }

            return cover;
        }
    }
}
