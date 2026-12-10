using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using Mogul.UI.Build.Gondola;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>A gondola test world: a synthetic terrain and the matching height field in one session.</summary>
    public static class GondolaTestWorld
    {
        public const string StepBarPath = "Assets/Mogul/UI/Build/BuildStepBar.uxml";
        public const string PickerPath = "Assets/Mogul/UI/Build/TowLift/TowLiftTypePicker.uxml";

        public static readonly float2 Base = new float2(1000f, 200f);

        /// <summary>A 10° slope rising north, with a 30° bank east of x = 3,000 m.</summary>
        public static float Altitude(float x, float z) =>
            1000f + z * math.tan(math.radians(10f)) + math.max(0f, x - 3000f) * math.tan(math.radians(30f));

        public static GameSession Session(Func<SyntheticTowTerrain, SyntheticTowTerrain> decorate = null)
        {
            var terrain = new SyntheticTowTerrain(Altitude, 6000f, 4f);
            if (decorate != null)
            {
                terrain = decorate(terrain);
            }

            var session = new GameSession(terrain, terrain.RemovedTrees, GondolaTestLines.Field(Altitude));
            session.InPlayArea = _ => true;
            session.DebugInvent(Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.ResearchId); // gondolas need research (game-play-tbar-start-lift)
            session.Ledger.Set(200_000_000);
            return session;
        }

        public static VisualTreeAsset StepBar => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(StepBarPath);

        public static GondolaBuildTool Tool(GameSession session, GondolaLiftType type = default) =>
            new GondolaBuildTool(session, new VisualElement(), StepBar, type.Id == null ? GondolaLiftCatalogue.Gondola8 : type, Base);

        public static float2 At(float along) => Base + new float2(0f, along);
    }

    /// <summary>The gondola build tool (gondola tasks 4.1 and 4.3, specs/gondola-build-tool) driven through its public methods.</summary>
    public sealed class GondolaBuildToolTests
    {
        private static GondolaBuildTool ToTowers(GameSession session)
        {
            var tool = GondolaTestWorld.Tool(session);
            Assert.AreEqual(0f, tool.FacingDegrees, 1f, "faces uphill");
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            tool.Confirm();
            Assert.AreEqual(GondolaToolState.PlaceTowers, tool.State);
            return tool;
        }

        private static void Tower(GondolaBuildTool tool, float along)
        {
            tool.PlaceTowerPreview(GondolaTestWorld.At(along));
            Assert.IsTrue(tool.ConfirmTowerButton.enabledSelf, $"tower at {along}: {tool.StepBar.Reason}");
            tool.ConfirmTower();
        }

        // ---- 4.1 type choice ----

        [Test]
        public void TypeChoice_FourTypes_ChoosingAGondolaStartsStep1_CancelEndsTheTool()
        {
            var go = new GameObject("lift tool");
            try
            {
                var tow = go.AddComponent<TowLiftBuildTool>();
                tow.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GondolaTestWorld.PickerPath);
                tow.StepBarAsset = GondolaTestWorld.StepBar;
                tow.SessionOverride = GondolaTestWorld.Session();
                var layer = new VisualElement();
                var ended = 0;
                tow.Ended += () => ended++;
                tow.Begin(layer);
                Assert.AreEqual(13, tow.Picker.Root.Q("tow-picker-cards").childCount, "tow lifts, six chairlifts, two gondolas, three cable cars");

                tow.ChooseGondola(GondolaLiftCatalogue.Gondola10);
                Assert.AreEqual(TowLiftToolState.Gondola, tow.State);
                Assert.IsNotNull(tow.Gondola);
                Assert.AreEqual(GondolaLiftCatalogue.Gondola10Id, tow.Gondola.Type.Id);
                Assert.AreEqual(GondolaToolState.PlaceBase, tow.Gondola.State);
                Assert.AreEqual(GondolaBuildTool.StepBaseTitle, tow.Gondola.StepBar.Title);
                Assert.IsNull(tow.Picker, "the type choice is closed");

                tow.Gondola.StepBar.CancelButton.SendEvent(new NavigationSubmitEvent());
                tow.CancelAction();
                Assert.IsFalse(tow.IsActive);
                Assert.AreEqual(1, ended);
                Assert.AreEqual(0, layer.childCount, "nothing left on screen");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ---- 4.3 steps ----

        [Test]
        public void Step1_InvalidBaseSpot_DisablesConfirm_RotateTurnsTheStation()
        {
            var session = GondolaTestWorld.Session();
            var tool = GondolaTestWorld.Tool(session);
            tool.PlaceBase(new float2(3500f, 1000f));
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf);
            StringAssert.StartsWith("Ground too steep", tool.StepBar.Reason); // levelled ground that is still too steep: "... to level for ..."
            StringAssert.EndsWith("for the base station.", tool.StepBar.Reason);
            Assert.AreEqual("!", tool.StepBar.Icon, "an icon as well as the colour");
            tool.Confirm();
            Assert.AreEqual(GondolaToolState.PlaceBase, tool.State);

            tool.PlaceBase(GondolaTestWorld.Base);
            var facing = tool.FacingDegrees;
            tool.Rotate(GondolaBuildTool.RotateStep);
            Assert.AreEqual(facing + 15f, tool.FacingDegrees, 1e-3f);
        }

        [Test]
        public void Step2_TowerPlaced_StaysOnTheLine_AndTheNextPreviewContinues()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            tool.PlaceTowerPreview(GondolaTestWorld.At(250f));
            Assert.That(tool.PreviewTowerHeight, Is.InRange(8, 40));
            tool.ConfirmTower();
            Assert.AreEqual(1, tool.Towers.Count);
            Assert.AreEqual(250f, tool.Towers[0], 0.01f);
            Assert.Greater(tool.PreviewAlong, 250f, "the next preview continues along the line");

            // Later points are projected onto the line fixed by the first tower.
            tool.PlaceTowerPreview(GondolaTestWorld.At(450f) + new float2(60f, 0f));
            Assert.AreEqual(450f, tool.PreviewAlong, 0.01f);
            Assert.AreEqual(GondolaTestWorld.At(450f).x, tool.PreviewPosition.x, 0.01f);
        }

        [Test]
        public void Step2_Span460m_IsInvalid_WithTheReason_AndConfirmTowerDisabled()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            Tower(tool, 80f);
            tool.PlaceTowerPreview(GondolaTestWorld.At(540f));
            Assert.IsFalse(tool.ConfirmTowerButton.enabledSelf);
            Assert.AreEqual("Gap 460 m, max 400 m.", tool.StepBar.Reason);
            Assert.AreEqual("!", tool.StepBar.Icon);
        }

        [Test]
        public void Step2_Undo_RemovesTheThirdTower()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            Tower(tool, 80f);
            Tower(tool, 380f);
            Tower(tool, 680f);
            tool.UndoTower();
            CollectionAssert.AreEqual(new[] { 80f, 380f }, tool.Towers.ToArray());
            Assert.Greater(tool.PreviewAlong, 380f);
        }

        [Test]
        public void Step2_MidStation_At1800_IsPlaced_ButtonDisabled_At200_TooClose()
        {
            var session = GondolaTestWorld.Session();
            var tool = ToTowers(session);
            tool.PlaceTowerPreview(GondolaTestWorld.At(200f));
            tool.MidStationHere();
            Assert.IsFalse(tool.HasMidStation);
            Assert.IsTrue(tool.PreviewIsMidStation);
            Assert.AreEqual("Too close to the base station: 203 m, min 300 m.", tool.StepBar.Reason, "200 m along a 10° slope");

            foreach (var along in new[] { 80f, 380f, 700f, 1000f, 1300f, 1600f })
            {
                Tower(tool, along);
            }

            tool.PlaceTowerPreview(GondolaTestWorld.At(1800f));
            var before = tool.Quote.TotalTaler;
            tool.MidStationHere();
            Assert.IsTrue(tool.HasMidStation, tool.StepBar.Reason);
            Assert.AreEqual(1800f, tool.MidAlong, 0.01f);
            Assert.IsFalse(tool.MidStationButton.enabledSelf, "at most one mid-station");
            tool.PlaceTowerPreview(GondolaTestWorld.At(1800f + GondolaBuildTool.FirstTowerDistance));
            Assert.Greater(tool.PreviewAlong, 1800f, "towers continue beyond it");
            Assert.Greater(before, 0);
        }

        [Test]
        public void PriceRises_ByOneStationPrice_WhenAMidStationIsAdded()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            foreach (var along in new[] { 80f, 380f, 700f, 1000f })
            {
                Tower(tool, along);
            }

            tool.PlaceTowerPreview(GondolaTestWorld.At(1350f));
            var before = tool.Quote.TotalTaler;
            tool.MidStationHere();
            Assert.IsTrue(tool.HasMidStation, tool.StepBar.Reason);
            // The price with the mid-station at the same point.
            tool.UndoTower();
            Assert.IsFalse(tool.HasMidStation);
            tool.PlaceTowerPreview(GondolaTestWorld.At(1350f));
            Assert.AreEqual(before, tool.Quote.TotalTaler);
            tool.MidStationHere();
            var station = DefaultPrices.List.Lift(GondolaLiftCatalogue.Gondola8Id).StationTaler;
            tool.PlaceTowerPreview(GondolaTestWorld.At(1350f + 0.01f));
            StringAssert.Contains("with mid-station", tool.StepBar.Figures);
            Assert.AreEqual(before + station, tool.Quote.TotalTaler, DefaultPrices.List.Lift(GondolaLiftCatalogue.Gondola8Id).PerMetreTaler * 2.0);
        }

        [Test]
        public void Step3_ShackOnTheLine_IsABuildingInTheWay_ConfirmDisabled()
        {
            var session = GondolaTestWorld.Session(t => t.WithShack(GondolaTestWorld.At(1500f)));
            var tool = ToTowers(session);
            foreach (var along in new[] { 80f, 380f, 700f, 1000f, 1300f })
            {
                Tower(tool, along);
            }

            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(1500f));
            Assert.AreEqual(GondolaToolState.PlaceEnd, tool.State);
            Assert.AreEqual(GondolaBuildTool.StepEndTitle, tool.StepBar.Title);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf);
            Assert.IsTrue(tool.Plan.Issues.Any(i => i.Kind == GondolaIssueKind.Building), string.Join(", ", tool.Plan.Issues));
            StringAssert.Contains(GondolaLineIssueText.Building, string.Join(" ", tool.Plan.Issues.Select(i => GondolaLineIssueText.Format(i, tool.Type))));
        }

        [Test]
        public void Step3_FillInTowers_Fixes620mLastSpan()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            foreach (var along in new[] { 80f, 400f, 700f, 880f })
            {
                Tower(tool, along);
            }

            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(1500f));
            Assert.IsTrue(tool.FillInButton.enabledSelf);
            tool.FillInTowers();
            Assert.AreEqual(5, tool.Towers.Count);
            Assert.IsTrue(tool.Plan.IsValid, string.Join(", ", tool.Plan.Issues));
        }

        [Test]
        public void Back_FromTheEndStation_KeepsFiveTowers_BackFromTowers_RemovesThem()
        {
            var tool = ToTowers(GondolaTestWorld.Session());
            foreach (var along in new[] { 80f, 380f, 680f, 980f, 1280f })
            {
                Tower(tool, along);
            }

            tool.NextToEnd();
            tool.CancelAction(); // keyboard cancel goes Back in step 3
            Assert.AreEqual(GondolaToolState.PlaceTowers, tool.State);
            Assert.AreEqual(5, tool.Towers.Count);
            tool.CancelAction(); // and in step 2
            Assert.AreEqual(GondolaToolState.PlaceBase, tool.State);
            Assert.AreEqual(0, tool.Towers.Count);
            Assert.AreEqual(GondolaTestWorld.Base, tool.BasePosition);
        }

        [Test]
        public void Confirm_BuildsARunningGondolaWithAMidStation_AndCharges()
        {
            var session = GondolaTestWorld.Session(t => t.WithTree(GondolaTestWorld.At(500f)));
            var balance = session.Ledger.BalanceTaler;
            var tool = ToTowers(session);
            var ended = 0;
            tool.Ended += () => ended++;
            foreach (var along in new[] { 80f, 380f, 700f, 1000f })
            {
                Tower(tool, along);
            }

            tool.PlaceTowerPreview(GondolaTestWorld.At(1300f));
            tool.MidStationHere();
            foreach (var along in new[] { 1550f, 1850f, 2150f })
            {
                Tower(tool, along);
            }

            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(2450f));
            if (!tool.Plan.IsValid)
            {
                tool.FillInTowers();
            }

            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            var quote = tool.Quote;
            tool.StepBar.Submit();
            Assert.IsTrue(tool.LastResult.HasValue && tool.LastResult.Value.Built, tool.LastResult?.Plan?.Issues.FirstOrDefault().ToString());
            Assert.AreEqual(1, session.Lifts.GondolaLifts.Count);
            var lift = session.Lifts.GondolaLifts[0];
            Assert.AreEqual(3, lift.StationCount);
            Assert.AreEqual(tool.Towers.Count, lift.Line.Towers.Count);
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(balance - quote.TotalTaler, session.Ledger.BalanceTaler);
            Assert.AreEqual(1, session.RemovedTrees.Count(), "the corridor tree is removed");
            Assert.AreEqual(1, ended);
            Assert.AreEqual(GondolaToolState.Idle, tool.State);
            Assert.AreEqual(1, session.Lifts.Count);
        }

        [Test]
        public void Cancel_AfterBaseTowersAndEnd_ThroughAForest_LeavesEveryTreeAndNoGondola()
        {
            var session = GondolaTestWorld.Session(t =>
            {
                for (var z = 300f; z < 1400f; z += 40f)
                {
                    t = t.WithTree(GondolaTestWorld.At(z) + new float2(1f, 0f));
                }

                return t;
            });
            var balance = session.Ledger.BalanceTaler;
            var tool = ToTowers(session);
            foreach (var along in new[] { 80f, 380f, 680f })
            {
                Tower(tool, along);
            }

            tool.NextToEnd();
            tool.PlaceEnd(GondolaTestWorld.At(1400f));
            Assert.Greater(tool.Plan.ClearedTrees.Length, 0, "the preview would clear trees");
            tool.StepBar.CancelButton.SendEvent(new NavigationSubmitEvent());
            tool.End();
            Assert.AreEqual(GondolaToolState.Idle, tool.State);
            Assert.IsEmpty(session.RemovedTrees, "every tree is still there");
            Assert.IsEmpty(session.Lifts.GondolaLifts);
            Assert.IsEmpty(session.Lifts.Occupied, "other lifts' checks do not see the preview");
            Assert.AreEqual(balance, session.Ledger.BalanceTaler);
        }

        [Test]
        public void EveryToolButton_IsAStepBarButton_AtLeast44ReferencePixels()
        {
            var tool = GondolaTestWorld.Tool(GondolaTestWorld.Session());
            var buttons = tool.StepBar.Root.Query<Button>().ToList();
            Assert.GreaterOrEqual(buttons.Count, 9);
            foreach (var b in buttons)
            {
                Assert.IsTrue(b.ClassListContains("step-bar__button"), b.name);
            }

            var uss = File.ReadAllText("Assets/Mogul/UI/Build/Build.uss");
            var rule = Regex.Match(uss, @"\.step-bar__button\s*\{([^}]*)\}").Groups[1].Value;
            StringAssert.Contains("min-height: var(--size-hit-target)", rule);
            var rotate = Regex.Match(uss, @"\.step-bar__button--rotate\s*\{([^}]*)\}").Groups[1].Value;
            StringAssert.Contains("min-width: var(--size-hit-target)", rotate);
            StringAssert.Contains("--size-hit-target: 44px", File.ReadAllText("Assets/Mogul/UI/Tokens/mogul-tokens.uss"));
            Assert.IsTrue(Regex.IsMatch(rule, @"min-width:\s*1[2-9]\dpx"), "wide buttons");
        }
    }
}
