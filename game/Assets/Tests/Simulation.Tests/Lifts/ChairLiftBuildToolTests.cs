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
            var preview = new ChairLiftBuildPreview(null, null, null, session.TowTerrain, session.Profile);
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

        // ---- 4.4 ----

        private static void Build(GameSession session, IChairLineSpec spec, float[] towers, float end)
        {
            var tool = Tool(session, spec);
            Assert.AreEqual(ChairToolState.PlaceBase, tool.State);
            Assert.AreEqual(ChairLiftBuildTool.StepBaseTitle, tool.StepBar.Title);
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            tool.Confirm();
            Assert.AreEqual(ChairToolState.PlaceTowers, tool.State);
            foreach (var t in towers)
            {
                Tower(tool, t);
            }

            tool.NextToEnd();
            Assert.AreEqual(ChairToolState.PlaceEnd, tool.State);
            tool.PlaceEnd(GondolaTestWorld.At(end));
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            var balance = session.BalanceTaler;
            var price = tool.Quote.TotalTaler;
            StringAssert.Contains("chairs", tool.StepBar.Figures);
            tool.Confirm();
            Assert.IsFalse(tool.IsActive, "the tool ends");
            Assert.IsTrue(tool.LastResult.HasValue && tool.LastResult.Value.Built);
            Assert.AreEqual(balance - price, session.BalanceTaler, "the shown price is charged");
        }

        [Test]
        public void FullBuild_OfADoubleChairlift()
        {
            var session = GondolaTestWorld.Session();
            Build(session, Double, new[] { 40f, 250f, 450f, 650f, 860f }, 900f);
            Assert.AreEqual(1, session.Lifts.ChairLifts.Count);
            Assert.AreEqual(5, session.Lifts.ChairLifts[0].Line.Towers.Count);
            Assert.IsTrue(session.Lifts.ChairLifts[0].State.Running);
        }

        [Test]
        public void FullBuild_OfADetachableQuad()
        {
            var session = GondolaTestWorld.Session();
            session.DebugInvent("research.lifts.detachable-quad");
            Build(session, DQuad, new[] { 40f, 300f, 580f, 860f }, 1100f);
            Assert.AreEqual(1, session.Lifts.DetachableLifts.Count);
        }

        [Test]
        public void SpanLimit_PerFamily()
        {
            // chair-lift-build-tool "Span too long" and "Detachable span".
            var session = GondolaTestWorld.Session();
            var triple = Tool(session, ChairLineSpec.From(ChairLiftCatalogue.Triple));
            triple.Confirm();
            Tower(triple, 40f);
            triple.PlaceTowerPreview(GondolaTestWorld.At(320f));
            Assert.IsFalse(triple.ConfirmTowerButton.enabledSelf);
            Assert.AreEqual("Gap 280 m, max 250 m.", triple.StepBar.Reason);
            triple.End();

            var detachable = Tool(session, DQuad);
            detachable.Confirm();
            Tower(detachable, 40f);
            detachable.PlaceTowerPreview(GondolaTestWorld.At(320f));
            Assert.IsTrue(detachable.ConfirmTowerButton.enabledSelf, detachable.StepBar.Reason);
            detachable.End();
        }

        [Test]
        public void LengthLimit_PerFamily()
        {
            var session = GondolaTestWorld.Session();
            var six = Tool(session, ChairLineSpec.From(DetachableLiftCatalogue.Six));
            six.Confirm();
            Tower(six, 40f);
            Tower(six, 250f);
            Tower(six, 500f);
            six.NextToEnd();
            six.PlaceEnd(GondolaTestWorld.At(600f));
            Assert.IsFalse(six.StepBar.IsValid);
            StringAssert.StartsWith("Too short: ", six.StepBar.Reason);
            StringAssert.EndsWith("min 800 m.", six.StepBar.Reason);
            Assert.IsFalse(six.StepBar.ConfirmButton.enabledSelf);
            six.End();

            var quad = Tool(session, ChairLineSpec.From(ChairLiftCatalogue.Quad));
            quad.Confirm();
            Tower(quad, 40f);
            quad.NextToEnd();
            quad.PlaceEnd(GondolaTestWorld.At(2100f));
            Assert.IsTrue(quad.Plan.Issues.Any(i => i.Kind == Mogul.Simulation.Lifts.Gondola.GondolaIssueKind.TooLong));
            quad.End();
        }

        [Test]
        public void BackFromTheEndStation_KeepsTheTowers_BackFromTowersClearsThem()
        {
            var session = GondolaTestWorld.Session();
            var tool = Tool(session, Double);
            tool.Confirm();
            foreach (var t in new[] { 40f, 200f, 360f, 520f })
            {
                Tower(tool, t);
            }

            tool.NextToEnd();
            tool.Back();
            Assert.AreEqual(ChairToolState.PlaceTowers, tool.State);
            Assert.AreEqual(4, tool.Towers.Count, "the four towers are still placed");
            tool.UndoTower();
            Assert.AreEqual(3, tool.Towers.Count);
            tool.Back();
            Assert.AreEqual(ChairToolState.PlaceBase, tool.State);
            Assert.AreEqual(0, tool.Towers.Count);
            tool.End();
        }

        [Test]
        public void FillInTowers_FixesALongLastSpan()
        {
            var session = GondolaTestWorld.Session();
            var tool = Tool(session, Double);
            tool.Confirm();
            Tower(tool, 40f);
            Tower(tool, 250f);
            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(650f));
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsTrue(tool.FillInButton.enabledSelf);
            tool.FillInTowers();
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            Assert.Greater(tool.Towers.Count, 2);
            tool.End();
        }

        [Test]
        public void Cancel_ThroughAForest_LeavesNoTrace()
        {
            var session = GondolaTestWorld.Session(t =>
            {
                for (var i = 0; i < 40; i++)
                {
                    t = t.WithTree(GondolaTestWorld.At(100f + i * 20f));
                }

                return t;
            });
            var balance = session.BalanceTaler;
            var tool = Tool(session, Double);
            tool.Confirm();
            Tower(tool, 40f);
            Tower(tool, 250f);
            Tower(tool, 450f);
            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(800f));
            Assert.Greater(tool.Plan.ClearedTrees.Length, 0, "the line would clear trees");
            tool.StepBar.CancelButton.SendEvent(new NavigationSubmitEvent());
            tool.End();
            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.AreEqual(0, session.Lifts.ChairLifts.Count);
            Assert.AreEqual(0, session.RemovedTrees.Count(), "every tree is still there");
        }

        [Test]
        public void TypeChoice_TheDoubleStartsTheChairliftTool_ALockedTripleDoesNothing()
        {
            var go = new UnityEngine.GameObject("lift tool");
            try
            {
                var tow = go.AddComponent<TowLiftBuildTool>();
                tow.PickerAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GondolaTestWorld.PickerPath);
                tow.StepBarAsset = GondolaTestWorld.StepBar;
                tow.SessionOverride = GondolaTestWorld.Session();
                var layer = new VisualElement();
                tow.Begin(layer);
                Assert.IsTrue(tow.Picker.IsLocked(ChairLiftCatalogue.Triple));
                tow.Picker.ChooseChair(ChairLiftCatalogue.Triple);
                Assert.AreEqual(TowLiftToolState.ChooseType, tow.State, "a locked type does nothing");

                tow.Picker.ChooseChair(ChairLiftCatalogue.Double);
                Assert.AreEqual(TowLiftToolState.Chair, tow.State);
                Assert.AreEqual(ChairLiftCatalogue.DoubleId, tow.ChairTool.Spec.TypeId);
                Assert.AreEqual(ChairToolState.PlaceBase, tow.ChairTool.State);
                Assert.IsNull(tow.Picker, "the type choice is closed");
                tow.CancelAction();
                Assert.IsFalse(tow.IsActive);
                Assert.AreEqual(0, layer.childCount, "nothing left on screen");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
