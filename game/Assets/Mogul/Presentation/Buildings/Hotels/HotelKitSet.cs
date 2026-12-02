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

    /// <summary>The pieces stacked per module: ground floor, one guest floor, roof and the Heavy snow cap.</summary>
    public enum HotelPiece
    {
        Ground,
        Guest,
        Roof,
        SnowCap,
    }

    /// <summary>
    /// The hotel kit meshes (design §3, task 5.5): variant × module × piece × LOD (0, 1), each with the flag of which
    /// of its submeshes use the roof material, plus the shared palette and the four building roof materials.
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

            return _index.TryGetValue(Key(variant, module, piece, lod), out entry) && entry.Mesh != null;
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
