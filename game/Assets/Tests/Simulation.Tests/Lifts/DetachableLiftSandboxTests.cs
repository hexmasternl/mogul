using System.Linq;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Tools.Dev;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The detachable sandbox lines (detachable task 6.1) on the committed base map: types, lengths, a compression
    /// tower on the covered Six, flat terminal sites, every chair seat outside the terminals at least 1 m above the
    /// terrain and no head-vs-bend flag.
    /// </summary>
    public sealed class DetachableLiftSandboxTests
    {
        private static DetachableLiftLineAsset Load(string name) => AssetDatabase.LoadAssetAtPath<DetachableLiftLineAsset>(DetachableLiftSandboxBuilder.LinePath(name));

        // The Eight asks for 3,000 m; the base map's longest valid site is 2,400 m (the builder tries down to that).
        [TestCase("QuadLine", DetachableLiftCatalogue.QuadId, 1000f, 100f, false)]
        [TestCase("SixLine", DetachableLiftCatalogue.SixId, 1500f, 100f, true)]
        [TestCase("EightLine", DetachableLiftCatalogue.EightId, 2700f, 300f, false)]
        public void SandboxLine_ClearsTheGround_AndSuitsEveryHead(string name, string typeId, float length, float tolerance, bool covered)
        {
            var asset = Load(name);
            Assert.IsNotNull(asset, DetachableLiftSandboxBuilder.LinePath(name));
            var line = asset.ToLine();
            Assert.AreEqual(typeId, line.TypeId);
            Assert.AreEqual(length, line.HorizontalLength, tolerance);
            Assert.AreEqual(covered, asset.Covered);
            Assert.IsTrue(line.IsWellFormed(out var error), error);
            Assert.IsTrue(line.Towers.All(t => t.Height >= DetachableLiftCatalogue.MinTowerHeight && t.Height <= DetachableLiftCatalogue.MaxTowerHeight));

            var field = MapTowTerrainTests.Map.LoadHeightField();
            Assert.IsTrue(DetachableLineDesigner.TerminalsFlat(line, field), "flat terminal sites");
            var path = DetachableCablePath.Build(line, field);
            CollectionAssert.IsEmpty(path.HeadMismatches, "no head-vs-bend flag");

            // Every point of both sides of the cable outside the terminals, i.e. every place a chair rides.
            var loop = path.Loop;
            var checkedPoints = 0;
            for (var i = 0; i < loop.SampleCount; i++)
            {
                var side = loop.SideAt(loop.ArcLengthAt(i));
                if (side != CableSide.Up && side != CableSide.Down)
                {
                    continue;
                }

                var p = loop.SampleAt(i);
                var along = line.Frame.ToLocal(p.xz).y;
                if (along < DetachableLineDesigner.TerminalZone || along > line.HorizontalLength - DetachableLineDesigner.TerminalZone)
                {
                    continue;
                }

                checkedPoints++;
                var seat = p.y - DetachableLiftCatalogue.GripToSeat;
                Assert.GreaterOrEqual(seat - field.AltitudeAt(p.x, p.z), DetachableLineDesigner.SeatClearance, $"{name}: seat at {along:0} m ({side})");
            }

            Assert.Greater(checkedPoints, line.HorizontalLength * 3f, "both sides sampled every 0.5 m");
            if (typeId == DetachableLiftCatalogue.SixId)
            {
                Assert.Greater(line.Towers.Count(t => t.Head == ChairTowerHead.Compression), 0, "the Six crosses a dip on a compression tower");
            }
        }

        [Test]
        public void SandboxScene_HasTheThreeLines_AndTheModelInfo()
        {
            var scene = EditorSceneManager.OpenScene(DetachableLiftSandboxBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var sandbox = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DetachableLiftSandbox>()).Single();
                Assert.AreEqual(3, sandbox.Lines.Length);
                Assert.IsTrue(sandbox.Lines.All(l => l != null));
                Assert.IsNotNull(sandbox.Info);
                Assert.IsTrue(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DevFreeCamera>()).Any(), "dev free camera");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
