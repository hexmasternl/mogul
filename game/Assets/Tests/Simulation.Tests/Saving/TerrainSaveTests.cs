using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// The ground is saved as differences from the base map (game-save-game task 1.4, design §4): only the 64 × 64
    /// sample blocks an edit changed, as whole centimetres, restored exactly.
    /// </summary>
    public sealed class TerrainSaveTests
    {
        private static GameSession NewSession(out HeightField baseField)
        {
            baseField = SaveTestWorld.BaseField();
            var session = GameSession.FromMap(baseField.Clone(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            return session;
        }

        private static (int, int)[] BlocksOf(SampleRect r)
        {
            const int size = TerrainSnapshot.BlockSize;
            return (from row in Enumerable.Range(r.YMin / size, (r.YMax - 1) / size - r.YMin / size + 1)
                    from bx in Enumerable.Range(r.XMin / size, (r.XMax - 1) / size - r.XMin / size + 1)
                    select (bx, row)).ToArray();
        }

        private static (int, int)[] Saved(TerrainSnapshot t) => t.Blocks.Select(b => (b.BX, b.BY)).ToArray();

        [Test]
        public void AnUneditedField_StoresNoBlocks()
        {
            var session = NewSession(out _);
            Assert.IsEmpty(session.Capture().Terrain.Blocks);
            Assert.IsEmpty(session.Capture().Terrain.Flattens);
        }

        [Test]
        public void A40mFlatten_StoresOnlyTheBlocksItTouched()
        {
            var session = NewSession(out _);
            var result = session.Flatten(session.PlanFlatten(new float2(400f, 1600f), 40f));
            Assert.IsTrue(result.Applied, string.Join(", ", result.Issues));

            var terrain = session.Capture().Terrain;
            CollectionAssert.AreEquivalent(BlocksOf(result.Plan.Region), Saved(terrain));
            Assert.AreEqual(1, terrain.Blocks.Count, "this flatten lies inside one 256 m block");
            Assert.AreEqual(TerrainSnapshot.BlockSize * TerrainSnapshot.BlockSize, terrain.Blocks[0].DeltaCm.Length);
            Assert.AreEqual(1, terrain.Flattens.Count);
            Assert.AreEqual(40f, terrain.Flattens[0].Side);
        }

        [Test]
        public void AFlattenAcrossABlockCorner_StoresTheFourBlocks()
        {
            var session = NewSession(out _);
            var result = session.Flatten(session.PlanFlatten(new float2(512f, 1024f), 40f)); // samples (128, 256): a corner
            Assert.IsTrue(result.Applied, string.Join(", ", result.Issues));
            var saved = Saved(session.Capture().Terrain);
            CollectionAssert.AreEquivalent(new[] { (1, 3), (2, 3), (1, 4), (2, 4) }, saved);
        }

        [Test]
        public void EditedGround_IsWholeCentimetresFromTheBaseMap()
        {
            var session = NewSession(out var baseField);
            var result = session.Flatten(session.PlanFlatten(new float2(512f, 1024f), 40f));
            var r = result.Plan.Region;
            var changed = 0;
            for (var z = r.YMin; z < r.YMax; z++)
            {
                for (var x = r.XMin; x < r.XMax; x++)
                {
                    var cm = (session.Field[x, z] - baseField[x, z]) * 100.0;
                    Assert.AreEqual(math.round(cm), cm, 0.02, $"sample {x}, {z}");
                    changed += math.abs(cm) >= 0.5 ? 1 : 0;
                }
            }

            Assert.Greater(changed, 50, "the flatten moved the ground");
        }

        [Test]
        public void Restore_ReproducesTheEditedFieldExactly()
        {
            var session = NewSession(out var baseField);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(new float2(512f, 1024f), 40f)).Applied);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(new float2(530f, 1040f), 24f)).Applied, "an overlapping second flatten");
            var json = SaveFormat.ToJson(session.Capture());

            var restored = GameSession.Restore(SaveFormat.FromJson(json), baseField, SaveTestWorld.Cover());
            CollectionAssert.AreEqual(session.Field.Heights, restored.Field.Heights);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "and saves the same again");
        }

        [Test]
        public void EditingBackToTheBaseHeights_StoresNoBlock()
        {
            var session = NewSession(out var baseField);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(new float2(400f, 1600f), 40f)).Applied);
            System.Array.Copy(baseField.Heights, session.Field.Heights, baseField.Heights.Length);
            Assert.IsEmpty(session.Capture().Terrain.Blocks, "a block with no difference left is not written");
        }
    }
}
