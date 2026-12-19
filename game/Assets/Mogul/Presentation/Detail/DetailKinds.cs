using System;
using UnityEngine;

namespace Mogul.Presentation.Detail
{
    /// <summary>
    /// The detail kind table (game-art-detail-foundation design D3), generated from <c>DetailKinds.json</c> next to
    /// the detail atlas by <c>DetailAtlasImport</c>. Entry <c>i</c> is the kind whose index is written into the G
    /// channel of a converted model's vertex colour (index / 255) and the slice <c>i</c> of the detail texture
    /// arrays; its tile size is the patch of the model's <c>Detail</c> UV (UV1, metres) one slice covers.
    /// </summary>
    public sealed class DetailKinds : ScriptableObject
    {
        /// <summary>Slices in the detail texture arrays; kinds 11-15 are reserved and hold <c>plain</c>.</summary>
        public const int SliceCount = 16;

        [Serializable]
        public struct Entry
        {
            public int Index;
            public string Name;
            public float TileU;
            public float TileV;
            public float Smoothness;
            public float Metallic;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        /// <summary>The entry of a kind index; <c>plain</c> (index 0) for an index the table does not hold.</summary>
        public Entry Get(int index)
        {
            foreach (var e in _entries)
            {
                if (e.Index == index)
                {
                    return e;
                }
            }

            return _entries.Length > 0 ? _entries[0] : default;
        }

        /// <summary>
        /// The 16 tile sizes for the shader's constant array: (tileU, tileV, 1 / tileU, 1 / tileV) per slice.
        /// </summary>
        public Vector4[] TileSizes()
        {
            var sizes = new Vector4[SliceCount];
            for (var i = 0; i < SliceCount; i++)
            {
                var e = Get(i);
                var u = e.TileU > 0f ? e.TileU : 1f;
                var v = e.TileV > 0f ? e.TileV : 1f;
                sizes[i] = new Vector4(u, v, 1f / u, 1f / v);
            }

            return sizes;
        }
    }
}
