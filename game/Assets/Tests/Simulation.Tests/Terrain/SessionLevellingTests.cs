using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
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
        internal static GameSession Session(out HeightField original)
        {
            var t20 = math.tan(math.radians(20f));
            var t15 = math.tan(math.radians(15f));
            var bend = Base.y + 25f;
            var field = TerrainFlattenTests.Field((x, z) => 1500f + math.min(z, bend) * t20 + math.max(z - bend, 0f) * t15, 401, 2f);
            original = field.Clone();
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = Base + new float2(1f, -3f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(700f, 700f), Scale = 1f });
            var session = GameSession.FromMap(field, cover);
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
    }
}
