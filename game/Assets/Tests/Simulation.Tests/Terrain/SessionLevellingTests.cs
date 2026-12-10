using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Station levelling through the session: preview, build and save (game-play-lift-station-levelling tasks 4.2, 5.1, 5.2).</summary>
    public sealed class SessionLevellingTests
    {
        internal static readonly float2 Base = new float2(400f, 200f);

        internal static float2 Top => Base + new float2(0f, 300f * math.cos(math.radians(15f)));

        /// <summary>800 m square: 20° up to 25 m past the base, 15° beyond; tree 0 in the base footprint, tree 1 far away.</summary>
        internal static GameSession Session(out HeightField original) => Session(out original, out _);

        internal static GameSession Session(out HeightField original, out MapCover cover)
        {
            var t20 = math.tan(math.radians(20f));
            var t15 = math.tan(math.radians(15f));
            var bend = Base.y + 25f;
            var field = TerrainFlattenTests.Field((x, z) => 1500f + math.min(z, bend) * t20 + math.max(z - bend, 0f) * t15, 401, 2f);
            original = field.Clone();
            cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = Base + new float2(1f, -3f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(700f, 700f), Scale = 1f });
            var session = GameSession.FromMap(field, cover);
            session.InPlayArea = _ => true;
            session.Ledger.Set(100_000_000);
            return session;
        }

        [Test]
        public void PlanningALevelledLine_ChangesNothingInTheWorld()
        {
            var session = Session(out var original);
            var edits = 0;
            session.TerrainEdited += _ => edits++;
            session.TreesCleared += _ => edits++;
            var plan = session.PlanTowLine(TowLiftCatalogue.Button, Base, Top);
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(1, plan.Levellings.Count);
            CollectionAssert.Contains(plan.Levellings[0].Trees, 0, "the tree in the levelled area is marked");
            Assert.Greater(session.QuoteTowLine(plan).PartTaler(Mogul.Simulation.Economy.QuotePartKind.TerrainWork), 0);
            CollectionAssert.AreEqual(original.Heights, session.Field.Heights, "the ground is unchanged before Confirm");
            Assert.IsFalse(session.RemovedTrees.Contains(0));
            Assert.AreEqual(0, edits);
        }

        [Test]
        public void Confirm_AppliesTheLevelling_ClearsItsTrees_AndBuildsARunningLift()
        {
            var session = Session(out var original);
            SampleRect? edited = null;
            int[] trees = null;
            session.TerrainEdited += r => edited = r;
            session.TreesCleared += t => trees = trees == null ? t : trees.Concat(t).ToArray();
            var plan = session.PlanTowLine(TowLiftCatalogue.Button, Base, Top);
            var quote = session.QuoteTowLine(plan);
            var balance = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, Top, quote).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            Assert.AreEqual(balance - quote.TotalTaler, session.BalanceTaler, "charged once, the shown total");
            Assert.IsNotNull(edited);
            var level = plan.Levellings[0];
            Assert.AreEqual(level.FlatHeight, session.Field.AltitudeAt(Base.x, Base.y), 0.02f, "flat under the base station");
            Assert.AreEqual(level.FlatHeight, session.Field.AltitudeAt(Base.x, Base.y - 10f), 0.02f, "and its apron");
            Assert.Less(session.Field.SteepnessAt(Base.x, Base.y - 4f, 2f), 1f);
            Assert.IsTrue(session.RemovedTrees.Contains(0));
            CollectionAssert.Contains(trees, 0);
            Assert.IsFalse(session.RemovedTrees.Contains(1));
            Assert.AreEqual(original.Heights[0], session.Field.Heights[0], "far ground untouched");
            Assert.AreEqual(1, session.Lifts.TowLifts.Count);
        }

        [Test]
        public void AnUnaffordableLevelledLift_ChangesNothing()
        {
            var session = Session(out var original);
            session.Ledger.Set(10);
            var result = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, Top).Execute(session);
            Assert.IsFalse(result.Built);
            CollectionAssert.AreEqual(original.Heights, session.Field.Heights);
            Assert.IsFalse(session.RemovedTrees.Contains(0));
        }

        [Test]
        public void ALevelledLift_IsSavedAsTerrainEdits_AndRestoredExactly()
        {
            var session = Session(out var original, out var cover);
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, Top).Execute(session).Built);
            var snapshot = session.Capture();
            Assert.IsNotEmpty(snapshot.Terrain.Blocks, "the levelled ground is stored as height differences");
            Assert.IsEmpty(snapshot.Terrain.Flattens, "not as a manual flatten");
            var json = SaveFormat.ToJson(snapshot);
            var restored = GameSession.Restore(SaveFormat.FromJson(json), original.Clone(), cover);
            CollectionAssert.AreEqual(session.Field.Heights, restored.Field.Heights, "the levelled ground is restored exactly");
            Assert.IsTrue(restored.RemovedTrees.Contains(0), "and its cleared tree stays gone");
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "and saves the same again");
            Assert.Less(System.Text.Encoding.UTF8.GetByteCount(json), 100 * 1024, "within the save-size budget");
        }
    }
}
