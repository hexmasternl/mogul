using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Hotels
{
    /// <summary>The five modules of the hotel kit; end caps are separate left and right exports (design §3).</summary>
    public enum HotelKitModule
    {
        EndCapLeft,
        Section,
        EntranceStraight,
        EntranceAngled,
        EndCapRight,
    }

    /// <summary>
    /// The pieces stacked per module (game-art-detail-hotels D3, D5): ground floor, one guest floor in three variants
    /// (Guest = A plain, GuestB chairs and a table, GuestC a ski bag and towel or a lounger; LOD0 only, LOD1 uses
    /// Guest), roof, the Heavy roof cap and the Heavy snow banks at the foot of the walls. Values are serialized.
    /// </summary>
    public enum HotelPiece
    {
        Ground = 0,
        Guest = 1,
        Roof = 2,
        SnowCap = 3,
        GuestB = 4,
        GuestC = 5,
        SnowBank = 6,
    }

    /// <summary>
    /// The hotel kit meshes (design §3, task 5.5; game-art-detail-hotels): variant × module × piece × LOD (0, 1), each with the flag of which
    /// of its submeshes use the roof material, plus the shared detail palette material and the four detail roof materials.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Hotel kit set", fileName = "HotelKitSet")]
    public sealed class HotelKitSet : ScriptableObject
    {
        public const int Lods = 2;

        [Serializable]
        public struct Entry
        {
            public HotelVariant Variant;
            public HotelKitModule Module;
            public HotelPiece Piece;
            public int Lod;
            public Mesh Mesh;

            [Tooltip("Per submesh: true where the FBX slot is the roof material, false for the palette.")]
            public bool[] RoofSubmeshes;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        [SerializeField] private Material _palette;
        [Tooltip("Roof materials per snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];

        private Dictionary<int, Entry> _index;

        public Entry[] Entries
        {
            get => _entries;
            set
            {
                _entries = value ?? Array.Empty<Entry>();
                _index = null;
            }
        }

        public Material Palette
        {
            get => _palette;
            set => _palette = value;
        }

        public Material[] RoofMaterials
        {
            get => _roofMaterials;
            set => _roofMaterials = value;
        }

        /// <summary>The Guest variants A, B, C (design D3).</summary>
        public static readonly HotelPiece[] GuestVariants = { HotelPiece.Guest, HotelPiece.GuestB, HotelPiece.GuestC };

        /// <summary>The pieces exported at a LOD: every piece at LOD0, one Guest variant at LOD1.</summary>
        public static HotelPiece[] PiecesAt(int lod) => lod == 0
            ? new[] { HotelPiece.Ground, HotelPiece.Guest, HotelPiece.GuestB, HotelPiece.GuestC, HotelPiece.Roof, HotelPiece.SnowCap, HotelPiece.SnowBank }
            : new[] { HotelPiece.Ground, HotelPiece.Guest, HotelPiece.Roof, HotelPiece.SnowCap, HotelPiece.SnowBank };

        /// <summary>The piece a request maps to: Guest variants B and C fall back to Guest above LOD0 (props are LOD0 only).</summary>
        public static HotelPiece Resolve(HotelPiece piece, int lod) =>
            lod > 0 && (piece == HotelPiece.GuestB || piece == HotelPiece.GuestC) ? HotelPiece.Guest : piece;

        public static int Key(HotelVariant variant, HotelKitModule module, HotelPiece piece, int lod) =>
            (((int)variant * 8 + (int)module) * 8 + (int)piece) * 4 + lod;

        public bool TryGet(HotelVariant variant, HotelKitModule module, HotelPiece piece, int lod, out Entry entry)
        {
            if (_index == null || _index.Count != _entries.Length)
            {
                _index = new Dictionary<int, Entry>(_entries.Length);
                foreach (var e in _entries)
                {
                    _index[Key(e.Variant, e.Module, e.Piece, e.Lod)] = e;
                }
            }

            return _index.TryGetValue(Key(variant, module, Resolve(piece, lod), lod), out entry) && entry.Mesh != null;
        }

        public Entry Get(HotelVariant variant, HotelKitModule module, HotelPiece piece, int lod) =>
            TryGet(variant, module, piece, lod, out var e)
                ? e
                : throw new KeyNotFoundException($"No hotel kit mesh {variant} {module} {piece} LOD{lod}.");

        /// <summary>The kit module for a laid-out module (HotelGeometry).</summary>
        public static HotelKitModule ModuleOf(HotelModuleKind kind, HotelSide side) => kind switch
        {
            HotelModuleKind.Section => HotelKitModule.Section,
            HotelModuleKind.EntranceStraight => HotelKitModule.EntranceStraight,
            HotelModuleKind.EntranceAngled => HotelKitModule.EntranceAngled,
            _ => side == HotelSide.Left ? HotelKitModule.EndCapLeft : HotelKitModule.EndCapRight,
        };

        private void OnValidate() => _index = null;
    }
}
