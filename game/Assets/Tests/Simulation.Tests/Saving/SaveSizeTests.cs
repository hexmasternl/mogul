using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Compression and file size (game-save-game task 2.2, design §4).</summary>
    public sealed class SaveSizeTests
    {
        /// <summary>The reference save: three tow lifts and a 40 m flatten on the 601² test slope.</summary>
        private static (SaveHeader Header, SaveSnapshot Snapshot) Reference()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            session.BalanceTaler = 100_000_000; // three T-bars cost more than the starting balance (game-play-economy)
            foreach (var x in new[] { 1500f, 1700f, 1900f })
            {
                session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
                var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(x, 300f), new float2(x, 700f)).Execute(session);
                Assert.IsTrue(tow.Built, string.Join(", ", tow.Plan.Issues));
            }

            Assert.IsTrue(session.Flatten(session.PlanFlatten(new float2(512f, 1024f), 40f)).Applied);
            session.Advance(60.0);
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            return (SaveTestWorld.Header(session), snapshot);
        }

        [Test]
        public void TheReferenceSave_IsUnder100KB_WithEitherCodec()
        {
            var (header, snapshot) = Reference();
            var json = System.Text.Encoding.UTF8.GetByteCount(SaveFormat.ToJson(snapshot));
            var deflate = SaveFormat.Encode(header, snapshot, SaveFormat.Deflate).Length;
            TestContext.WriteLine($"reference save: JSON {json} B, deflate {deflate} B");
            Assert.Less(deflate, 100 * 1024);
            if (SaveFormat.IsBrotliAvailable)
            {
                var brotli = SaveFormat.Encode(header, snapshot, SaveFormat.Brotli).Length;
                TestContext.WriteLine($"reference save: brotli {brotli} B");
                Assert.Less(brotli, 100 * 1024);
            }
            else
            {
                TestContext.WriteLine("reference save: brotli not available in this runtime");
            }
        }

        [Test]
        public void FilesWrittenWithEitherCodec_Decode([Values(SaveFormat.Deflate, SaveFormat.Brotli)] string codec)
        {
            if (codec == SaveFormat.Brotli && !SaveFormat.IsBrotliAvailable)
            {
                Assert.Ignore("BrotliStream is not in this runtime's class library");
            }

            var (header, snapshot) = Reference();
            var file = SaveFormat.Encode(header, snapshot, codec);
            var (read, decoded) = SaveFormat.Decode(file);
            Assert.AreEqual(codec, read.Codec);
            Assert.AreEqual(SaveFormat.ToJson(snapshot), SaveFormat.ToJson(decoded));
        }

        [Test]
        public void NewSaves_UseThePreferredCodec_WhichThisRuntimeCanRead()
        {
            var (header, snapshot) = Reference();
            header.Codec = null;
            var file = SaveFormat.Encode(header, snapshot);
            Assert.AreEqual(SaveFormat.PreferredCodec, SaveFormat.ReadHeader(file).Codec);
            Assert.DoesNotThrow(() => SaveFormat.Decode(file));
        }

        [Test]
        public void AnUnknownCodec_IsDamaged_NotACrash()
        {
            var (header, snapshot) = Reference();
            var file = SaveFormat.Encode(header, snapshot, SaveFormat.Deflate);
            var from = System.Text.Encoding.ASCII.GetBytes("\"Codec\":\"deflate\"");
            var to = System.Text.Encoding.ASCII.GetBytes("\"Codec\":\"zstd!!!\"");
            var at = -1;
            for (var i = 0; i + from.Length <= file.Length && at < 0; i++)
            {
                if (System.Linq.Enumerable.SequenceEqual(new System.ArraySegment<byte>(file, i, from.Length), from))
                {
                    at = i;
                }
            }

            Assert.GreaterOrEqual(at, 0, "the header names its codec");
            System.Array.Copy(to, 0, file, at, to.Length); // same length: every offset stays valid
            Assert.AreEqual(SaveReadIssue.Damaged, Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(file)).Issue);
        }
    }
}
