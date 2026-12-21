using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The cable car cards in the lift type choice (task 7.1) and the cable car build tool's steps 1 and 2 and Towers
    /// step (tasks 7.2, 7.3, specs/cable-car-build-tool), driven through their public methods.
    /// </summary>
    public sealed class CableCarBuildToolTests
    {
        private sealed class LocksCableCars : ILiftUnlocks
        {
            public bool IsUnlocked(string liftTypeId) => !CableCarCatalogue.IsCableCar(liftTypeId);
        }

        private static TowLiftTypePicker NewPicker() =>
            new TowLiftTypePicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GondolaTestWorld.PickerPath), TowLiftCatalogue.All,
                GondolaLiftCatalogue.All, CableCarCatalogue.All);

        public static CableCarBuildTool Tool(GameSession session, CableCarType type = default, VisualElement layer = null) =>
            new CableCarBuildTool(session, layer ?? new VisualElement(), GondolaTestWorld.StepBar, type.Id == null ? Car100 : type, Base);

        /// <summary>A tool in step 2 with the top station of the 1,800 m summit run placed.</summary>
        private static CableCarBuildTool ToTop(GameSession session, float length = CableCarBuildTests.Length)
        {
            var tool = Tool(session);
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            tool.Confirm();
            Assert.AreEqual(CableCarToolState.PlaceTop, tool.State);
            tool.PlaceTop(TopAt(length));
            Assert.IsTrue(tool.Plan.IsValid, string.Join(", ", tool.Plan.Issues));
            return tool;
        }

        private static bool Shown(VisualElement e) => e.style.display != DisplayStyle.None;

        // ---- 7.1 type choice ----

        [Test]
        public void Picker_ShowsSevenCardsInOrder_CableCarCapacityAt2Km()
        {
            var picker = NewPicker();
            var cards = picker.Root.Q("tow-picker-cards").Children().Select(c => c.Q<Label>("tow-card-name").text).ToList();
            CollectionAssert.AreEqual(new[] { "Button lift", "T-bar", "Gondola 8", "Gondola 10", "Cable car 80", "Cable car 100", "Cable car 150" }, cards);

            foreach (var car in CableCarCatalogue.All)
            {
                var texts = picker.CardOf(car).Query<Label>().ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(texts, TowLiftTypePicker.RidersText(car));
                CollectionAssert.Contains(texts, TowLiftTypePicker.CapacityText(car));
                CollectionAssert.Contains(texts, TowLiftTypePicker.LengthText(car));
                Assert.IsNotNull(picker.CardOf(car).Q("tow-card-picture"), "a picture");
            }

            var expected = CableCarProfile.Capacity(100, 2000.0, 12.0).ToString("N0", CultureInfo.GetCultureInfo("en-GB"));
            Assert.AreEqual(expected + " skiers per hour at 2 km", TowLiftTypePicker.CapacityText(CableCarCatalogue.CableCar100));
            Assert.AreEqual("100 riders per cabin", TowLiftTypePicker.RidersText(CableCarCatalogue.CableCar100));
            Assert.AreEqual("1,000–3,500 m long", TowLiftTypePicker.LengthText(CableCarCatalogue.CableCar150));
        }

        [Test]
        public void LockedCableCar_ShowsRequiresResearch_AndChoosingItDoesNothing()
        {
            var picker = NewPicker();
            picker.ApplyUnlocks(new LocksCableCars());
            var chosen = 0;
            picker.CableCarChosen += _ => chosen++;

            var card = picker.CardOf(CableCarCatalogue.CableCar150);
            Assert.IsTrue(picker.IsLocked(CableCarCatalogue.CableCar150));
            Assert.IsNotNull(card.Q("tow-card-lock"), "a lock icon");
            CollectionAssert.Contains(card.Query<Label>().ToList().Select(l => l.text).ToList(), "Requires research: Cable car");
            Assert.IsFalse(picker.IsLocked(GondolaLiftCatalogue.Gondola8));

            picker.ChooseCableCar(CableCarCatalogue.CableCar150);
            Assert.AreEqual(0, chosen, "a locked type does nothing");

            picker.ApplyUnlocks(AllLiftsUnlocked.Instance);
            Assert.IsFalse(picker.IsLocked(CableCarCatalogue.CableCar150));
            Assert.IsNull(card.Q("tow-card-lock-row"));
            picker.ChooseCableCar(CableCarCatalogue.CableCar150);
            Assert.AreEqual(1, chosen);
        }

        [Test]
        public void TowTool_CableCar100StartsTheCableCarTool_LockedTypeKeepsTheChoiceOpen()
        {
            var go = new GameObject("lift tool");
            try
            {
                var tow = go.AddComponent<TowLiftBuildTool>();
                tow.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GondolaTestWorld.PickerPath);
                tow.StepBarAsset = GondolaTestWorld.StepBar;
                var session = CableCarBuildTests.Session();
                session.LiftUnlocks = new LocksCableCars();
                tow.SessionOverride = session;
                var layer = new VisualElement();
                var ended = 0;
                tow.Ended += () => ended++;
                tow.Begin(layer);

                var locked = tow.Picker.CardOf(CableCarCatalogue.CableCar150);
                CollectionAssert.Contains(locked.Query<Label>().ToList().Select(l => l.text).ToList(), "Requires research: Cable car",
                    "the research tree's name");
                tow.ChooseCableCar(CableCarCatalogue.CableCar150);
                Assert.AreEqual(TowLiftToolState.ChooseType, tow.State, "no tool starts");
                Assert.IsNotNull(tow.Picker, "the type choice stays open");
                tow.End();

                session.LiftUnlocks = AllLiftsUnlocked.Instance;
                tow.Begin(layer);
                tow.ChooseCableCar(CableCarCatalogue.CableCar100);
                Assert.AreEqual(TowLiftToolState.CableCar, tow.State);
                Assert.IsNull(tow.Picker, "the type choice is closed");
                Assert.AreEqual(CableCarCatalogue.CableCar100Id, tow.CableCarTool.Type.Id);
                Assert.AreEqual(CableCarToolState.PlaceBase, tow.CableCarTool.State);
                Assert.AreEqual(CableCarBuildTool.StepBaseTitle, tow.CableCarTool.StepBar.Title);

                tow.CancelAction();
                Assert.IsFalse(tow.IsActive);
                Assert.AreEqual(2, ended);
                Assert.AreEqual(0, layer.childCount, "nothing left on screen");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ---- 7.2 steps 1 and 2 ----

        [Test]
        public void Step1_ValidAndInvalidBaseSpot_ConfirmFollows_WithIconAndText()
        {
            var session = CableCarBuildTests.Session();
            var tool = Tool(session);
            Assert.AreEqual(CableCarBuildTool.StepBaseTitle, tool.StepBar.Title);
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            Assert.IsTrue(tool.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual(CableCarBuildTool.BaseValidText, tool.StepBar.Reason);

            tool.PlaceBase(TopAt(CableCarBuildTests.Length - 80f)); // on the 50° face
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual("!", tool.StepBar.Icon, "an icon as well as the colour");
            Assert.IsNotEmpty(tool.StepBar.Reason);
            tool.Confirm();
            Assert.AreEqual(CableCarToolState.PlaceBase, tool.State);
        }

        [Test]
        public void Step1_Cancel_EndsTheTool_NothingBuilt()
        {
            var session = CableCarBuildTests.Session();
            var layer = new VisualElement();
            var tool = Tool(session, layer: layer);
            var ended = 0;
            tool.Ended += () => ended++;
            tool.StepBar.CancelButton.SendEvent(new NavigationSubmitEvent());
            tool.CancelAction();
            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(1, ended);
            Assert.AreEqual(0, layer.childCount);
            Assert.AreEqual(0, session.Lifts.CableCars.Count);
        }

        [Test]
        public void Step2_PlaceTop_ShowsLiveLine_FiguresPriceAndEditTowers()
        {
            var session = CableCarBuildTests.Session();
            var tool = Tool(session);
            tool.Confirm();
            Assert.AreEqual(CableCarBuildTool.StepTopTitle, tool.StepBar.Title);
            Assert.IsFalse(tool.HasTop);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf, "no line yet");
            Assert.IsFalse(Shown(tool.EditTowersButton), "Edit towers once a top station preview is placed");
            Assert.IsTrue(Shown(tool.StepBar.BackButton));

            tool.PlaceTop(TopAt(CableCarBuildTests.Length));
            Assert.IsTrue(tool.Plan.IsValid, string.Join(", ", tool.Plan.Issues));
            Assert.IsTrue(tool.StepBar.IsValid, tool.StepBar.Reason);
            Assert.IsTrue(Shown(tool.EditTowersButton));
            var figures = tool.Figures;
            var text = tool.StepBar.Figures;
            StringAssert.Contains("m long", text);
            StringAssert.Contains("rises", text);
            StringAssert.Contains("steepest", text);
            StringAssert.Contains(tool.Towers.Count == 1 ? "1 tower" : $"{tool.Towers.Count} towers", text);
            StringAssert.Contains("longest span", text);
            StringAssert.Contains("trip", text);
            StringAssert.Contains(figures.Capacity.ToString("N0", CultureInfo.GetCultureInfo("en-GB")) + " skiers per hour", text);
            CollectionAssert.AreEqual(tool.SuggestedTowers, tool.Towers, "the game's suggestion");
            Assert.IsNotNull(tool.Quote);
            StringAssert.StartsWith("Price: ", tool.StepBar.PriceText);
            Assert.AreEqual(session.QuoteCableCarLine(tool.Plan).TotalTaler, tool.Quote.TotalTaler);
        }

        [Test]
        public void Step2_MovingTheTopFurther_RaisesTripTimeAndLowersCapacity()
        {
            var session = CableCarBuildTests.Session();
            var tool = Tool(session);
            tool.Confirm();
            tool.PlaceTop(TopAt(1400f));
            var near = tool.Figures;
            tool.PlaceTop(TopAt(CableCarBuildTests.Length));
            var far = tool.Figures;
            Assert.Greater(far.TripTime, near.TripTime);
            Assert.Less(far.Capacity, near.Capacity);
            Assert.AreEqual(0, session.Lifts.CableCars.Count, "nothing confirmed");
        }

        [Test]
        public void Step2_TopExitInTheSummitBand_ShowsSummitStation()
        {
            var session = CableCarBuildTests.Session(rise: 1250f);
            var tool = Tool(session);
            tool.Confirm();
            tool.PlaceTop(TopAt(CableCarBuildTests.Length));
            Assert.IsTrue(tool.Plan.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base));
            StringAssert.Contains(CableCarBuildTool.SummitText, tool.StepBar.Figures);

            var low = CableCarBuildTests.Session();
            var lowTool = Tool(low);
            lowTool.Confirm();
            lowTool.PlaceTop(TopAt(CableCarBuildTests.Length));
            Assert.IsFalse(lowTool.Plan.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base));
            StringAssert.DoesNotContain(CableCarBuildTool.SummitText, lowTool.StepBar.Figures);
        }

        [Test]
        public void Step2_Back_ReturnsToStep1WithTheBaseWhereItWas()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            tool.StepBar.BackButton.SendEvent(new NavigationSubmitEvent());
            tool.Back();
            Assert.AreEqual(CableCarToolState.PlaceBase, tool.State);
            Assert.AreEqual(Base, tool.BasePosition);
            Assert.IsFalse(tool.HasTop);
            Assert.IsNull(tool.Plan);
            Assert.AreEqual(0, tool.Towers.Count);
            Assert.AreEqual(CableCarBuildTool.StepBaseTitle, tool.StepBar.Title);
        }

        [Test]
        public void Confirm_BuildsWhatIsShown_AndChargesTheShownPrice()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            var shownTowers = tool.Towers.ToList();
            var price = tool.Quote.TotalTaler;
            var before = session.Ledger.BalanceTaler;
            var ended = 0;
            tool.Ended += () => ended++;
            tool.Confirm();
            Assert.IsNotNull(tool.Built, tool.LastResult?.Plan?.Issues.Count > 0 ? string.Join(", ", tool.LastResult.Value.Plan.Issues) : "not built");
            Assert.AreEqual(1, session.Lifts.CableCars.Count);
            CollectionAssert.AreEqual(shownTowers, tool.Built.Line.Towers);
            Assert.AreEqual(before - price, session.Ledger.BalanceTaler);
            Assert.AreEqual(1, ended);
            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(CableCarPhase.Dwell, tool.Built.State.Phase, "both cabins at the platforms");
        }

        [Test]
        public void Step2_NotEnoughMoney_DisablesConfirm_WithTheNeededPrice()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            session.Ledger.Set(1_000);
            tool.PlaceTop(TopAt(CableCarBuildTests.Length));
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf);
            StringAssert.StartsWith("Not enough money", tool.StepBar.Reason);
            tool.Confirm();
            Assert.AreEqual(0, session.Lifts.CableCars.Count);
            Assert.AreEqual(1_000, session.Ledger.BalanceTaler);
        }

        [Test]
        public void SeveralReasons_TappingTheReasonListsThemAll_WithTheirPlaces()
        {
            var session = CableCarBuildTests.Session();
            var tool = Tool(session);
            tool.Confirm();
            tool.PlaceTop(Base + new float2(500f, 0f)); // across the flat valley: not uphill and too short
            Assert.IsFalse(tool.Plan.IsValid);
            Assert.GreaterOrEqual(tool.Plan.Issues.Count, 2, string.Join(", ", tool.Plan.Issues));
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.AreEqual("!", tool.StepBar.Icon);
            Assert.IsTrue(Shown(tool.ReasonsButton));
            Assert.IsFalse(tool.ReasonsOpen);

            tool.ToggleReasons();
            Assert.IsTrue(tool.ReasonsOpen);
            Assert.AreEqual(tool.Plan.Issues.Count, tool.ReasonTexts.Count);
            foreach (var reason in tool.ReasonTexts)
            {
                StringAssert.Contains("m along the line", reason);
                StringAssert.Contains(reason, tool.ReasonsLabel.text);
            }
        }

        [Test]
        public void Cancel_AfterBothStationsAndThreeTowers_LeavesTheWorldAsItWas()
        {
            var session = CableCarBuildTests.Session(t => t.WithTree(TopAt(20f)).WithTree(TopAt(1810f)).WithRock(TopAt(1805f), 2f));
            var tool = ToTop(session);
            Assert.Greater(tool.Plan.ClearedTrees.Length, 0, "the preview marks trees to clear");
            tool.EditTowers();
            while (tool.Towers.Count < 3)
            {
                tool.AddTower();
            }

            tool.CancelAction(); // leaves the Towers step
            tool.CancelAction(); // Back
            tool.CancelAction(); // Cancel
            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(0, session.RemovedTrees.Count());
            Assert.AreEqual(0, session.RemovedRocks.Count());
            Assert.AreEqual(0, session.Lifts.CableCars.Count);
            Assert.AreEqual(0, session.Lifts.Occupied.Count());
        }

        // ---- 7.3 Towers step ----

        [Test]
        public void TowersStep_AddPutsATowerMidLongestSpan_UpToThree()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            tool.EditTowers();
            Assert.AreEqual(CableCarToolState.Towers, tool.State);
            Assert.AreEqual(CableCarBuildTool.StepTowersTitle, tool.StepBar.Title);
            Assert.IsTrue(Shown(tool.AddTowerButton) && Shown(tool.RemoveTowerButton) && Shown(tool.ResetButton) && Shown(tool.DoneButton));
            Assert.IsFalse(Shown(tool.StepBar.ConfirmButton), "Done returns to step 2, which confirms");

            var supports = new List<float> { 0f };
            supports.AddRange(tool.Towers.Select(t => t.Along));
            supports.Add(math.distance(Base, TopAt(CableCarBuildTests.Length)));
            var longest = 0;
            for (var i = 1; i < supports.Count - 1; i++)
            {
                if (supports[i + 1] - supports[i] > supports[longest + 1] - supports[longest])
                {
                    longest = i;
                }
            }

            var mid = (supports[longest] + supports[longest + 1]) * 0.5f;
            var before = tool.Towers.Count;
            tool.AddTower();
            Assert.AreEqual(before + 1, tool.Towers.Count);
            Assert.IsTrue(tool.Towers.Any(t => math.abs(t.Along - mid) < 0.01f), "a tower in the middle of the longest span");
            Assert.IsTrue(tool.TowersAdjusted);
            Assert.AreEqual(tool.Towers.Count, tool.Plan.Towers.Count, "the checks ran again");
            Assert.IsTrue(tool.Towers.All(t => t.Height >= CableCarCatalogue.MinTowerHeight && t.Height <= CableCarCatalogue.MaxTowerHeight),
                "heights chosen");
            StringAssert.Contains($"Towers: {tool.Towers.Count} of 3", tool.TowerCountLabel.text);

            while (tool.Towers.Count < 3)
            {
                tool.AddTower();
            }

            Assert.IsFalse(tool.AddTowerButton.enabledSelf, "no fourth tower");
            tool.AddTower();
            Assert.AreEqual(3, tool.Towers.Count);
        }

        [Test]
        public void TowersStep_RemoveJoinsSpans_ResetRestoresTheSuggestion()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            var suggested = tool.SuggestedTowers.ToList();
            tool.EditTowers();
            while (tool.Towers.Count < 3)
            {
                tool.AddTower();
            }

            tool.SelectTower(-1);
            Assert.IsFalse(tool.RemoveTowerButton.enabledSelf);
            var second = tool.Towers[1].Along;
            tool.MoveActive(tool.TowerPosition(1)); // tap tower 2
            Assert.AreEqual(1, tool.SelectedTower);
            Assert.IsTrue(tool.RemoveTowerButton.enabledSelf);
            tool.RemoveTower();
            Assert.AreEqual(2, tool.Towers.Count);
            Assert.IsFalse(tool.Towers.Any(t => math.abs(t.Along - second) < 0.01f), "tower 2 is gone");
            Assert.AreEqual(2, tool.Plan.Towers.Count, "the checks ran again");

            // Move both towers, then Reset.
            tool.SelectTower(0);
            tool.MoveSelectedTower(Base + new float2(0f, tool.Towers[0].Along + 50f));
            tool.SelectTower(1);
            tool.MoveSelectedTower(Base + new float2(30f, tool.Towers[1].Along - 50f));
            Assert.IsTrue(tool.ResetButton.enabledSelf);
            tool.ResetTowers();
            CollectionAssert.AreEqual(suggested, tool.Towers);
            Assert.IsFalse(tool.TowersAdjusted);
        }

        [Test]
        public void TowersStep_DragMovesATowerOnlyAlongTheLine_BetweenItsNeighbours()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            tool.EditTowers();
            while (tool.Towers.Count < 2)
            {
                tool.AddTower();
            }

            Assert.IsTrue(tool.Grab(tool.TowerPosition(0)), "a press on the tower grabs it");
            Assert.AreEqual(0, tool.SelectedTower);
            var along = tool.Towers[0].Along;
            tool.DragActive(Base + new float2(200f, along + 40f)); // well off the line
            Assert.AreEqual(along + 40f, tool.Towers[0].Along, 0.01f);
            Assert.AreEqual(Base.x, tool.TowerPosition(0).x, 0.01f, "stays on the line");
            tool.DragActive(Base + new float2(0f, tool.Towers[1].Along + 500f));
            Assert.Less(tool.Towers[0].Along, tool.Towers[1].Along, "kept below its neighbour");
            Assert.IsFalse(tool.Grab(Base + new float2(300f, along)), "a press away from the towers does not grab");
        }

        [Test]
        public void Keyboard_CancelLeavesTowersStepThenBackThenCancel_SubmitConfirms()
        {
            var session = CableCarBuildTests.Session();
            var tool = ToTop(session);
            tool.EditTowers();
            tool.AddTower();
            tool.CancelAction();
            Assert.AreEqual(CableCarToolState.PlaceTop, tool.State, "Escape leaves the Towers step");
            Assert.IsTrue(tool.TowersAdjusted, "keeping the adjusted towers");
            tool.CancelAction();
            Assert.AreEqual(CableCarToolState.PlaceBase, tool.State, "then Back");
            tool.CancelAction();
            Assert.IsFalse(tool.IsActive, "then Cancel");

            var other = ToTop(CableCarBuildTests.Session());
            other.EditTowers();
            other.Submit();
            Assert.AreEqual(CableCarToolState.PlaceTop, other.State, "submit in the Towers step is Done");
            other.Submit();
            Assert.IsNotNull(other.Built, "submit confirms when Confirm is enabled");
        }

        [Test]
        public void Buttons_UseTheStepBarButtonClass_ForTheirHitTarget()
        {
            var tool = Tool(CableCarBuildTests.Session());
            foreach (var b in new[] { tool.EditTowersButton, tool.AddTowerButton, tool.RemoveTowerButton, tool.ResetButton, tool.DoneButton, tool.ReasonsButton })
            {
                Assert.IsTrue(b.ClassListContains("step-bar__button"), b.name);
            }
        }
    }
}
