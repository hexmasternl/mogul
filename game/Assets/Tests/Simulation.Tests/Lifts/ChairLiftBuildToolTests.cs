using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>The chairlift build tool and its preview (game-play-chairlift-build-and-lift-picker 4.2 and 4.4), driven through its public methods.</summary>
    public sealed class ChairLiftBuildToolTests
    {
        private static ChairLineSpec Double => ChairLineSpec.From(ChairLiftCatalogue.Double);

        private static ChairLineSpec DQuad => ChairLineSpec.From(DetachableLiftCatalogue.Quad);

        private static ChairLiftBuildTool Tool(GameSession session, IChairLineSpec spec, ChairLiftBuildPreview preview = null) =>
            new ChairLiftBuildTool(session, new VisualElement(), GondolaTestWorld.StepBar, spec, GondolaTestWorld.Base, preview == null ? null : _ => preview);

        private static void Tower(ChairLiftBuildTool tool, float along)
        {
            tool.PlaceTowerPreview(GondolaTestWorld.At(along));
            Assert.IsTrue(tool.ConfirmTowerButton.enabledSelf, $"tower at {along}: {tool.StepBar.Reason}");
            tool.ConfirmTower();
        }

        [Test]
        public void Preview_ShowsTheTowersAndMarksProblems_AndNeverTouchesTheSession()
        {
            var session = GondolaTestWorld.Session();
            var preview = new ChairLiftBuildPreview(null, null, null, session.TowTerrain);
            var tool = Tool(session, Double, preview);
            Assert.IsNotNull(preview.Root, "the base station shows in step 1");
            Assert.IsFalse(preview.ShownInvalid);
            tool.Confirm();
            Tower(tool, 40f);
            Tower(tool, 250f);
            Assert.AreEqual(3, preview.TowerCount, "two towers and the preview tower");
            tool.PlaceTowerPreview(GondolaTestWorld.At(560f));
            Assert.IsTrue(preview.ShownInvalid, "a 310 m gap is invalid");
            Assert.Greater(preview.Markers, 0, "with a warning sign");
            Assert.IsFalse(tool.ConfirmTowerButton.enabledSelf);
            tool.End();
            Assert.IsNull(preview.Root, "the preview is gone when the tool ends");
            Assert.AreEqual(0, session.Lifts.ChairLifts.Count);
        }
    }
}
