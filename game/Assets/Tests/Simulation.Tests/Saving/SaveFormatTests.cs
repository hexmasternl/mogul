using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Mogul.Simulation.Saving;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>The save file layout (game-save-game task 2.1, design §3).</summary>
    public sealed class SaveFormatTests
    {
        private static byte[] RichFile(out SaveHeader header)
        {
            var session = SaveTestWorld.Rich(out _, out _, 20);
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            header = SaveTestWorld.Header(session);
            return SaveFormat.Encode(header, snapshot, SaveFormat.Deflate);
        }

        /// <summary>Where the body starts: magic 4, version 2, header length 4, header, body length 4, CRC 4.</summary>
        private static int BodyOffset(byte[] file) => 4 + 2 + 4 + BitConverter.ToInt32(file, 6) + 4 + 4;

        [Test]
        public void EncodeDecodeEncode_IsByteIdentical()
        {
            var file = RichFile(out _);
            var (header, snapshot) = SaveFormat.Decode(file);
            CollectionAssert.AreEqual(file, SaveFormat.Encode(header, snapshot, header.Codec));
        }

        [Test]
        public void TheFile_StartsWithTheMagicAndTheVersion()
        {
            var file = RichFile(out _);
            Assert.AreEqual("MOGL", Encoding.ASCII.GetString(file, 0, 4));
            Assert.AreEqual(SaveFormat.Current, BitConverter.ToUInt16(file, 4));
        }

        [Test]
        public void TheHeader_RoundTrips_AndCarriesTheFormatVersion()
        {
            var file = RichFile(out var written);
            var read = SaveFormat.ReadHeader(file);
            Assert.AreEqual(written.Name, read.Name);
            Assert.AreEqual(written.Slug, read.Slug);
            Assert.AreEqual(written.GameVersion, read.GameVersion);
            Assert.AreEqual(written.GameTime, read.GameTime);
            Assert.AreEqual(written.MapId, read.MapId);
            Assert.AreEqual(SaveFormat.Deflate, read.Codec);
            Assert.AreEqual(SaveFormat.Current, read.FormatVersion);
            Assert.AreEqual(new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), read.SavedAt);
        }

        [Test]
        public void TheHeader_CanBeReadAlone_FromTheStartOfTheFile()
        {
            var file = RichFile(out _);
            var headerOnly = new byte[BodyOffset(file) - 8]; // up to the end of the header JSON: no body at all
            Array.Copy(file, headerOnly, headerOnly.Length);
            Assert.AreEqual("Alpenrose", SaveFormat.ReadHeader(new MemoryStream(headerOnly)).Name);
            Assert.Less(headerOnly.Length, 1024, "a catalog reads a few hundred bytes per save");
        }

        [Test]
        public void AFlippedBodyByte_FailsTheChecksum()
        {
            var file = RichFile(out _);
            var at = BodyOffset(file) + (file.Length - BodyOffset(file)) / 2;
            file[at] ^= 0x10;
            var e = Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(file));
            Assert.AreEqual(SaveReadIssue.Damaged, e.Issue);
            StringAssert.Contains("checksum", e.Message);
        }

        [Test]
        public void ABadMagic_IsRejected()
        {
            var file = RichFile(out _);
            file[0] = (byte)'X';
            var e = Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(file));
            Assert.AreEqual(SaveReadIssue.Damaged, e.Issue);
            Assert.Throws<SaveFormatException>(() => SaveFormat.ReadHeader(file));
        }

        [Test]
        public void ATruncatedFile_IsDamaged_NotACrash([Values(0, 3, 9, 40)] int keep)
        {
            var file = RichFile(out _);
            var cut = new byte[Math.Min(keep, file.Length)];
            Array.Copy(file, cut, cut.Length);
            Assert.AreEqual(SaveReadIssue.Damaged, Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(cut)).Issue);
        }

        [Test]
        public void ACutBody_IsDamaged()
        {
            var file = RichFile(out _);
            var cut = new byte[file.Length - 10];
            Array.Copy(file, cut, cut.Length);
            Assert.AreEqual(SaveReadIssue.Damaged, Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(cut)).Issue);
        }

        [Test]
        public void TheBytes_DoNotDependOnTheCulture()
        {
            var invariant = RichFile(out _);
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // decimal comma
                CollectionAssert.AreEqual(invariant, RichFile(out _));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void Floats_RoundTripExactly_IncludingTheAwkwardOnes()
        {
            var values = new[] { 0.1f, 1f / 3f, float.Epsilon, float.MaxValue, -0f, 1411.96326f, float.NaN, float.PositiveInfinity };
            foreach (var v in values)
            {
                var json = JsonConvert.SerializeObject(new FloatBox { F = v, D = v / 7.0 }, SaveFormat.Settings);
                var back = JsonConvert.DeserializeObject<FloatBox>(json, SaveFormat.Settings);
                Assert.AreEqual(BitConverter.SingleToInt32Bits(v), BitConverter.SingleToInt32Bits(back.F), json);
                Assert.AreEqual(v / 7.0, back.D, json);
            }
        }

        [Test]
        public void PackedArrays_RoundTrip_AndSortedIndicesStaySmall()
        {
            var sorted = new int[1000];
            for (var i = 0; i < sorted.Length; i++)
            {
                sorted[i] = 5000 + i * 3;
            }

            var box = new ArrayBox
            {
                Ints = sorted,
                Mixed = new[] { 0, -1, int.MaxValue, int.MinValue, 7, -300000 },
                Shorts = new short[] { 0, 1, -1, short.MaxValue, short.MinValue, 1234 },
            };
            var json = JsonConvert.SerializeObject(box, SaveFormat.Settings);
            var back = JsonConvert.DeserializeObject<ArrayBox>(json, SaveFormat.Settings);
            CollectionAssert.AreEqual(box.Ints, back.Ints);
            CollectionAssert.AreEqual(box.Mixed, back.Mixed);
            CollectionAssert.AreEqual(box.Shorts, back.Shorts);
            Assert.Less(json.Length, 1000 * 2, "1000 sorted indices take under two characters each");
        }

        [Test]
        public void Crc32_MatchesTheStandardCheckValue()
        {
            Assert.AreEqual(0xCBF43926u, Crc32.Compute(Encoding.ASCII.GetBytes("123456789")));
        }

        private sealed class FloatBox
        {
            public float F;
            public double D;
        }

        private sealed class ArrayBox
        {
            public int[] Ints;
            public int[] Mixed;
            public short[] Shorts;
        }
    }
}
