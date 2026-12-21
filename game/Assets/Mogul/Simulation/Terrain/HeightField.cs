using System;
using System.IO;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain
{
    /// <summary>
    /// A square-celled grid of altitudes (m above sea level) covering the map from (0, 0) to
    /// ((SizeX − 1) · Spacing, (SizeZ − 1) · Spacing). X runs east, Z runs north. Plain C#, so the
    /// simulation and the generator can use it without Unity Terrain.
    /// </summary>
    public sealed class HeightField
    {
        private const uint Magic = 0x4648474D; // "MGHF" little-endian
        private const int FormatVersion = 1;

        public HeightField(int sizeX, int sizeZ, float spacing, float[] altitudes = null)
        {
            if (sizeX < 2 || sizeZ < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sizeX), "A height field needs at least 2 × 2 samples.");
            }

            if (spacing <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(spacing));
            }

            SizeX = sizeX;
            SizeZ = sizeZ;
            Spacing = spacing;
            Heights = altitudes ?? new float[sizeX * sizeZ];
            if (Heights.Length != sizeX * sizeZ)
            {
                throw new ArgumentException("Altitude array does not match the grid size.", nameof(altitudes));
            }
        }

        public int SizeX { get; }
        public int SizeZ { get; }

        /// <summary>Distance between neighbouring samples (m).</summary>
        public float Spacing { get; }

        /// <summary>Row-major altitudes: index = z · SizeX + x.</summary>
        public float[] Heights { get; }

        /// <summary>Generator version stored with the field, so loaders can detect a regenerated map.</summary>
        public int GeneratorVersion { get; set; }

        public float WidthMetres => (SizeX - 1) * Spacing;
        public float DepthMetres => (SizeZ - 1) * Spacing;

        public float this[int x, int z]
        {
            get => Heights[z * SizeX + x];
            set => Heights[z * SizeX + x] = value;
        }

        /// <summary>Sample at grid coordinates, clamped to the edge.</summary>
        public float Sample(int x, int z)
        {
            x = math.clamp(x, 0, SizeX - 1);
            z = math.clamp(z, 0, SizeZ - 1);
            return Heights[z * SizeX + x];
        }

        /// <summary>Bilinear altitude at a world position in metres; positions outside the map clamp to its edge.</summary>
        public float AltitudeAt(float x, float z)
        {
            var gx = math.clamp(x / Spacing, 0f, SizeX - 1);
            var gz = math.clamp(z / Spacing, 0f, SizeZ - 1);
            var x0 = math.min((int)gx, SizeX - 2);
            var z0 = math.min((int)gz, SizeZ - 2);
            var fx = gx - x0;
            var fz = gz - z0;
            var a = Heights[z0 * SizeX + x0];
            var b = Heights[z0 * SizeX + x0 + 1];
            var c = Heights[(z0 + 1) * SizeX + x0];
            var d = Heights[(z0 + 1) * SizeX + x0 + 1];
            return math.lerp(math.lerp(a, b, fx), math.lerp(c, d, fx), fz);
        }

        /// <summary>
        /// Steepness in degrees along the fall line, measured over <see cref="MapAltitude.SteepnessBaseline"/>
        /// (30 m centred on the point), so a single small bump does not count.
        /// </summary>
        public float SteepnessAt(float x, float z) => SteepnessAt(x, z, MapAltitude.SteepnessBaseline);

        public float SteepnessAt(float x, float z, float baseline)
        {
            var h = baseline * 0.5f;
            var dx = (AltitudeAt(x + h, z) - AltitudeAt(x - h, z)) / EffectiveSpan(x, h, WidthMetres);
            var dz = (AltitudeAt(x, z + h) - AltitudeAt(x, z - h)) / EffectiveSpan(z, h, DepthMetres);
            return math.degrees(math.atan(math.sqrt(dx * dx + dz * dz)));
        }

        /// <summary>Downhill direction (unit vector in X/Z) at a point, or zero on flat ground.</summary>
        public float2 FallDirectionAt(float x, float z)
        {
            var h = MapAltitude.SteepnessBaseline * 0.5f;
            var g = new float2(AltitudeAt(x + h, z) - AltitudeAt(x - h, z), AltitudeAt(x, z + h) - AltitudeAt(x, z - h));
            var len = math.length(g);
            return len < 1e-6f ? float2.zero : -g / len;
        }

        /// <summary>Distance actually spanned by a centred difference once both ends are clamped to the map.</summary>
        private static float EffectiveSpan(float p, float h, float extent)
        {
            var span = math.min(p + h, extent) - math.max(p - h, 0f);
            return math.max(span, 1e-3f);
        }

        public (float min, float max) Range()
        {
            var min = float.MaxValue;
            var max = float.MinValue;
            foreach (var v in Heights)
            {
                min = math.min(min, v);
                max = math.max(max, v);
            }

            return (min, max);
        }

        public HeightField Clone() =>
            new HeightField(SizeX, SizeZ, Spacing, (float[])Heights.Clone()) { GeneratorVersion = GeneratorVersion };

        /// <summary>Serialise over the stored range of <paramref name="profile"/> (its StoredMin..StoredMax).</summary>
        public byte[] ToBytes(MapProfile profile) => ToBytes(profile.StoredMin, profile.StoredMax);

        /// <summary>
        /// Serialise as a header plus little-endian <c>ushort</c> samples scaled to
        /// [<paramref name="minAltitude"/>, <paramref name="maxAltitude"/>].
        /// </summary>
        public byte[] ToBytes(float minAltitude, float maxAltitude)
        {
            using var stream = new MemoryStream(32 + Heights.Length * 2);
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Magic);
                writer.Write(FormatVersion);
                writer.Write(SizeX);
                writer.Write(SizeZ);
                writer.Write(Spacing);
                writer.Write(minAltitude);
                writer.Write(maxAltitude);
                writer.Write(GeneratorVersion);
                var scale = 65535f / (maxAltitude - minAltitude);
                foreach (var v in Heights)
                {
                    var q = math.clamp(math.round((v - minAltitude) * scale), 0f, 65535f);
                    writer.Write((ushort)q);
                }
            }

            return stream.ToArray();
        }

        public static HeightField FromBytes(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            using var reader = new BinaryReader(new MemoryStream(bytes));
            if (bytes.Length < 32 || reader.ReadUInt32() != Magic)
            {
                throw new InvalidDataException("Not a Mogul height field.");
            }

            var version = reader.ReadInt32();
            if (version != FormatVersion)
            {
                throw new InvalidDataException($"Unsupported height field format {version}.");
            }

            var sizeX = reader.ReadInt32();
            var sizeZ = reader.ReadInt32();
            var spacing = reader.ReadSingle();
            var min = reader.ReadSingle();
            var max = reader.ReadSingle();
            var generatorVersion = reader.ReadInt32();
            if (bytes.Length != 32 + sizeX * sizeZ * 2)
            {
                throw new InvalidDataException("Height field data is truncated.");
            }

            var field = new HeightField(sizeX, sizeZ, spacing) { GeneratorVersion = generatorVersion };
            var step = (max - min) / 65535f;
            for (var i = 0; i < field.Heights.Length; i++)
            {
                field.Heights[i] = min + reader.ReadUInt16() * step;
            }

            return field;
        }
    }
}
