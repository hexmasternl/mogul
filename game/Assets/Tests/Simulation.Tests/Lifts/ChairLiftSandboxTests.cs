using System.Linq;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Tools.Dev;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The chairlift sandbox lines (chair task 6.1) on the committed base map: lengths, a compression tower on the
    /// Triple, every chair seat outside the stations at least 1 m above the terrain and no head-vs-bend flag.
    /// </summary>
    public sealed class ChairLiftSandboxTests
    {
        private static ChairLiftLineAsset Load(string name) => AssetDatabase.LoadAssetAtPath<ChairLiftLineAsset>(ChairLiftSandboxBuilder.LinePath(name));

        [TestCase("DoubleLine", ChairLiftCatalogue.DoubleId, 600f)]
        [TestCase("TripleLine", ChairLiftCatalogue.TripleId, 1200f)]
        [TestCase("QuadLine", ChairLiftCatalogue.QuadId, 2000f)]
        public void SandboxLine_ClearsTheGround_AndSuitsEveryHead(string name, string typeId, float length)
        {
            var asset = Load(name);
            Assert.IsNotNull(asset, ChairLiftSandboxBuilder.LinePath(name));
            var line = asset.ToLine();
            Assert.AreEqual(typeId, line.TypeId);
            Assert.AreEqual(length, line.HorizontalLength, length * 0.1f);
            Assert.IsTrue(line.IsWellFormed(out var error), error);

            var field = MapTowTerrainTests.Map.LoadHeightField();
            var path = ChairCablePath.Build(line, field);
            CollectionAssert.IsEmpty(path.HeadMismatches, "no head-vs-bend flag");

            // Every point of both sides of the cable, i.e. every place a chair can be, outside the station zones.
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
                if (along < ChairLineDesigner.StationZone || along > line.HorizontalLength - ChairLineDesigner.StationZone)
                {
                    continue;
                }

                checkedPoints++;
                var seat = p.y - ChairLiftCatalogue.GripToSeat;
                Assert.GreaterOrEqual(seat - field.AltitudeAt(p.x, p.z), 1f, $"{name}: seat at {along:0} m ({side})");
            }

            Assert.Greater(checkedPoints, length * 3f, "both sides sampled every 0.5 m");
            if (typeId == ChairLiftCatalogue.TripleId)
            {
                Assert.Greater(line.Towers.Count(t => t.Head == ChairTowerHead.Compression), 0, "the Triple crosses a dip on a compression tower");
            }
        }

        [Test]
        public void SandboxScene_HasTheThreeLines_AndTheModelInfo()
        {
            var scene = EditorSceneManager.OpenScene(ChairLiftSandboxBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var sandbox = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ChairLiftSandbox>()).Single();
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
