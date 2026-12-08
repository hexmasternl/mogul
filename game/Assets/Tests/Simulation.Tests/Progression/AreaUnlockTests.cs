using System;
using System.Linq;
using Mogul.Presentation.Progression;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using Mogul.Tests.Maintenance;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests.Progression
{
    /// <summary>The game-play-area-unlocks simulation scenarios (tasks 1.1–5.1).</summary>
    public sealed class AreaUnlockTests
    {
        // ---- 1.1 the session owns the play area ----

        [Test]
        public void TwoSessionsInARow_DoNotShareRevealedAreas()
        {
            var first = ProgressionTestWorld.Session();
            first.PlayArea.Reveal("lower-slopes");
            var second = ProgressionTestWorld.Session();
            Assert.AreEqual(2, first.PlayArea.Revealed.Count);
            Assert.AreEqual(new[] { "foot" }, second.PlayArea.Revealed.ToArray());
            Assert.AreNotSame(first.PlayArea, second.PlayArea);
        }

        [Test]
        public void InPlayArea_FollowsTheSessionsPlayArea()
        {
            var session = ProgressionTestWorld.Session();
            Assert.IsTrue(session.InPlayArea(new float2(500f, 500f)));
            Assert.IsFalse(session.InPlayArea(new float2(500f, 900f)));
            session.PlayArea.Reveal("lower-slopes");
            Assert.IsTrue(session.InPlayArea(new float2(500f, 900f)), "a revealed area is accepted at once");
        }

        // ---- 1.2 saving the revealed areas ----

        [Test]
        public void RoundTrip_WithLowerSlopesRevealed_LoadsWithLowerSlopes_AndAFocusThereIsNotClamped()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            session.PlayArea.Reveal("lower-slopes");
            var loaded = ProgressionTestWorld.RoundTrip(session, field);
            Assert.IsTrue(loaded.PlayArea.IsRevealed("lower-slopes"));
            var focus = new float2(500f, 900f);
            Assert.AreEqual(focus, loaded.PlayArea.ClosestPointInside(focus));
        }

        [Test]
        public void RoundTrip_IntoASessionThatAlreadyHasItsPlayArea_RestoresTheRevealedAreas()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            session.PlayArea.Reveal("east-flank");
            var loaded = GameSession.FromMap(field.Clone(), new Mogul.Simulation.Terrain.Generation.MapCover());
            loaded.UsePlayArea(ProgressionTestWorld.Map());
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            Assert.AreEqual(new[] { "foot", "east-flank" }, loaded.PlayArea.Revealed.ToArray());
        }

        [Test]
        public void PreviousFormatSave_LoadsWithOnlyTheStartArea()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            session.PlayArea.Reveal("lower-slopes");
            session.DailySkiers.RaiseBestTo(99);
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Progression");
            body = Migrations.Run(body, 15);
            var snapshot = body.ToObject<SaveSnapshot>(JsonSerializer.Create(SaveFormat.Settings));
            var loaded = GameSession.Restore(snapshot, field, new Mogul.Simulation.Terrain.Generation.MapCover());
            loaded.UsePlayArea(ProgressionTestWorld.Map());
            Assert.AreEqual(new[] { "foot" }, loaded.PlayArea.Revealed.ToArray());
            Assert.AreEqual(0, loaded.DailySkiers.Best);
            Assert.AreEqual(1, loaded.Level.Value);
        }

        [Test]
        public void UnknownSavedArea_IsSkippedAndLogged()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            var snapshot = session.Capture();
            snapshot.Progression.RevealedAreas = new System.Collections.Generic.List<string> { "foot", "moon-base", "lower-slopes" };
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("moon-base"));
            var loaded = GameSession.Restore(snapshot, field, new Mogul.Simulation.Terrain.Generation.MapCover());
            loaded.UsePlayArea(ProgressionTestWorld.Map());
            Assert.AreEqual(new[] { "foot", "lower-slopes" }, loaded.PlayArea.Revealed.ToArray());
        }

        // ---- 2.1 build tools respect the play area ----

        [Test]
        public void EndStationInLowerSlopes_IsRefusedUntilLowerSlopesIsRevealed()
        {
            var session = ProgressionTestWorld.Session();
            var plan = session.PlanTowLine(TowLiftCatalogue.Get(TowLiftCatalogue.ButtonId), new float2(800f, 400f), new float2(800f, 900f));
            Assert.IsTrue(plan.Issues.Any(i => i.Kind == TowLineIssueKind.OutsidePlayArea), string.Join(", ", plan.Issues));
            session.PlayArea.Reveal("lower-slopes");
            plan = session.PlanTowLine(TowLiftCatalogue.Get(TowLiftCatalogue.ButtonId), new float2(800f, 400f), new float2(800f, 900f));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind == TowLineIssueKind.OutsidePlayArea), string.Join(", ", plan.Issues));
        }

        [Test]
        public void ParkingLotWithOneCornerOutside_IsRefused_AndAcrossTwoRevealedAreas_IsAccepted()
        {
            var session = ProgressionTestWorld.Session();
            var centre = new float2(1000f - 10f, 150f); // 40 m wide: 10 m into the East flank
            Assert.AreEqual(ServicePlacementIssue.OutsidePlayArea, session.CheckParkingLot(centre, 0f).Issue);
            session.PlayArea.Reveal("east-flank");
            Assert.AreEqual(ServicePlacementIssue.None, session.CheckParkingLot(centre, 0f).Issue);
        }

        // ---- 3.1 unlock settings ----

        [Test]
        public void DefaultAsset_LoadsAndMatchesTheSpec()
        {
            var asset = AssetDatabase.LoadAssetAtPath<AreaUnlockSettingsAsset>(AreaUnlockSettingsAsset.AssetPath);
            Assert.IsNotNull(asset, AreaUnlockSettingsAsset.AssetPath);
            var settings = asset.ToSettings();
            var placeholder = ScriptableObject.CreateInstance<Mogul.Presentation.Viewing.PlayAreaSettingsAsset>();
            placeholder.ResetToPlaceholder();
            settings.Validate(placeholder.ToDefinition());
            UnityEngine.Object.DestroyImmediate(placeholder);

            var defaults = AreaUnlockSettings.Default;
            Assert.AreEqual(defaults.LevelTitles, settings.LevelTitles);
            Assert.AreEqual(5, settings.Offers.Count);
            foreach (var expected in defaults.Offers)
            {
                var offer = settings.OfferFor(expected.AreaId);
                Assert.AreEqual(expected.PriceTaler, offer.PriceTaler, expected.AreaId);
                Assert.AreEqual(expected.Requirements.Select(r => r.ToString()), offer.Requirements.Select(r => r.ToString()), expected.AreaId);
            }
        }

        [TestCase("lower-slopes", 750_000L, "Lifts 2", "Slopes 3", "DailySkiers 150", "Reputation 40")]
        [TestCase("west-flank", 1_500_000L, "Lifts 4", "Slopes 6", "DailySkiers 300", "Reputation 50")]
        [TestCase("east-flank", 2_500_000L, "Lifts 5", "Lifts 1 (chair)", "DailySkiers 500", "Reputation 60")]
        [TestCase("upper-mountain", 4_000_000L, "DailySkiers 800", "Buildings 1 (service.maintenance-garage)", "Buildings 1 (service.rescue-station)", "Reputation 65")]
        [TestCase("summit", 6_000_000L, "DailySkiers 1000", "Lifts 1 (detachable)", "Reputation 70")]
        public void DefaultOffer_MatchesTheSpec(string areaId, long price, params string[] requirements)
        {
            var offer = AreaUnlockSettings.Default.OfferFor(areaId);
            Assert.AreEqual(price, offer.PriceTaler);
            CollectionAssert.AreEquivalent(requirements, offer.Requirements.Select(r => r.ToString()));
        }

        [Test]
        public void SettingsWithoutAnOfferForARevealOrderArea_FailNamingIt()
        {
            var d = AreaUnlockSettings.Default;
            var settings = new AreaUnlockSettings(d.Offers.Where(o => o.AreaId != "east-flank"), d.LevelTitles);
            var e = Assert.Throws<InvalidOperationException>(() => settings.Validate(ProgressionTestWorld.Map()));
            StringAssert.Contains("east-flank", e.Message);
        }

        [Test]
        public void NoDefaultRequirement_IsResearch()
        {
            Assert.IsFalse(AreaUnlockSettings.Default.Offers.SelectMany(o => o.Requirements).Any(r => r.Kind == RequirementKind.Research));
            Assert.AreEqual("Lower mountain", AreaUnlockSettings.Default.TitleOf(2));
        }

        // ---- 3.2 requirement evaluation and the offered area ----

        [Test]
        public void ChairLiftRequirement_CountsOnlyChairLifts()
        {
            var session = ProgressionTestWorld.Session();
            ProgressionTestWorld.Button(session, 300f);
            var progress = RequirementEvaluator.Evaluate(session, new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.ChairFamily));
            Assert.AreEqual(0, progress.Current);
            Assert.AreEqual(1, progress.Target);
            Assert.IsFalse(progress.IsMet);
            MaintenanceTestWorld.Chair(session, new float2(1200f, 100f));
            Assert.AreEqual(1, RequirementEvaluator.Evaluate(session, new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.ChairFamily)).Current);
            Assert.AreEqual(2, RequirementEvaluator.Evaluate(session, new AreaRequirement(RequirementKind.Lifts, 2)).Current);
        }

        [Test]
        public void Reputation40_MeetsATargetOf40()
        {
            var session = ProgressionTestWorld.Session();
            session.ResortValue.Reputation.Restore(40, null);
            Assert.IsTrue(RequirementEvaluator.Evaluate(session, new AreaRequirement(RequirementKind.Reputation, 40)).IsMet);
        }

        [Test]
        public void ResearchRequirement_NotDone_ReportsZeroAndNotMet()
        {
            var session = ProgressionTestWorld.Session();
            var progress = RequirementEvaluator.Evaluate(session, new AreaRequirement(RequirementKind.Research, 1, "research.not-a-node"));
            Assert.AreEqual(0, progress.Current);
            Assert.IsFalse(progress.IsMet);
        }

        [Test]
        public void OfferedArea_IsTheFirstUnrevealedInTheRevealOrder()
        {
            var session = ProgressionTestWorld.Session();
            Assert.AreEqual("lower-slopes", session.Unlocks.OfferedAreaId);
            session.PlayArea.Reveal("lower-slopes");
            session.PlayArea.Reveal("east-flank");
            Assert.AreEqual("west-flank", session.Unlocks.OfferedAreaId);
            foreach (var id in session.PlayArea.Definition.RevealOrder)
            {
                session.PlayArea.Reveal(id);
            }

            Assert.IsNull(session.Unlocks.OfferedAreaId);
            Assert.IsNull(session.Unlocks.Offer);
            Assert.IsFalse(session.Unlocks.IsReady);
        }

        // ---- 3.3 daily skier record ----

        [Test]
        public void OneVisitorRidingThreeTimes_CountsOnce()
        {
            var record = new DailySkierRecord();
            record.Record(7);
            record.Record(7);
            record.Record(7);
            Assert.AreEqual(1, record.TodayCount);
            record.CloseDay();
            Assert.AreEqual(1, record.Best);
            Assert.AreEqual(0, record.TodayCount);
        }

        [Test]
        public void ABadDay_KeepsTheRecord()
        {
            var record = new DailySkierRecord();
            record.RaiseBestTo(180);
            for (var i = 0; i < 40; i++)
            {
                record.Record(i);
            }

            Assert.IsFalse(record.CloseDay());
            Assert.AreEqual(180, record.Best);
        }

        [Test]
        public void ADayChange_InTheSession_ClosesTheDay()
        {
            var session = ProgressionTestWorld.Session();
            session.DailySkiers.Record(1);
            session.DailySkiers.Record(2);
            session.Calendar.Set((session.Calendar.GameSeconds / 86_400 + 1) * 86_400 - 1);
            session.Step();
            Assert.AreEqual(2, session.DailySkiers.Best);
            Assert.AreEqual(0, session.DailySkiers.TodayCount);
        }

        [Test]
        public void SaveInTheMiddleOfADay_ContinuesTodaysCountExactly()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            session.DailySkiers.RaiseBestTo(220);
            session.DailySkiers.Record(3);
            session.DailySkiers.Record(5);
            var loaded = ProgressionTestWorld.RoundTrip(session, field);
            Assert.AreEqual(220, loaded.DailySkiers.Best);
            Assert.AreEqual(2, loaded.DailySkiers.TodayCount);
            Assert.IsFalse(loaded.DailySkiers.Record(5), "visitor 5 already rode today");
            Assert.IsTrue(loaded.DailySkiers.Record(6));
        }

        // ---- 4.1 progress and the ready notification ----

        [Test]
        public void BuildingTheSecondLift_Reports2Of2_AndTellsListeners()
        {
            var session = ProgressionTestWorld.Session();
            ProgressionTestWorld.Button(session, 300f);
            session.Unlocks.Refresh();
            var told = 0;
            session.Unlocks.ProgressChanged += () => told++;
            ProgressionTestWorld.Button(session, 500f);
            session.Unlocks.Refresh();
            var lifts = session.Unlocks.Progress().First(p => p.Requirement.Kind == RequirementKind.Lifts);
            Assert.AreEqual("2 / 2", lifts.Text);
            Assert.IsTrue(lifts.IsMet);
            Assert.AreEqual(1, told);
        }

        [Test]
        public void MeetingEveryRequirement_RaisesOneNotification_AndDemolishRebuildRaisesNone()
        {
            var session = ProgressionTestWorld.Session();
            var raised = new System.Collections.Generic.List<Notification>();
            session.Unlocks.Raised += raised.Add;
            ProgressionTestWorld.MeetLowerSlopes(session);
            session.Step();
            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual("Lower slopes is ready to buy", raised[0].Title);
            Assert.AreEqual(NotificationSeverity.Info, raised[0].Severity);

            session.ResortValue.Reputation.Restore(30, null); // the offer is no longer ready
            session.Unlocks.Refresh();
            Assert.IsFalse(session.Unlocks.IsReady);
            session.ResortValue.Reputation.Restore(45, null);
            session.Unlocks.Refresh();
            Assert.IsTrue(session.Unlocks.IsReady);
            Assert.AreEqual(1, raised.Count, "no second notification");
        }

        [Test]
        public void AfterSaveAndLoad_MeetingTheRequirementsAgain_RaisesNone()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            ProgressionTestWorld.MeetLowerSlopes(session);
            Assert.AreEqual(new[] { "lower-slopes" }, session.Unlocks.NotifiedAreas.ToArray());
            session.ResortValue.Reputation.Restore(30, null);

            var loaded = ProgressionTestWorld.RoundTrip(session, field);
            var raised = 0;
            loaded.Unlocks.Raised += _ => raised++;
            loaded.ResortValue.Reputation.Restore(45, null);
            loaded.Unlocks.Refresh();
            Assert.IsTrue(loaded.Unlocks.IsReady);
            Assert.AreEqual(0, raised);
        }

        // ---- 4.2 buying ----

        [Test]
        public void SuccessfulPurchase_ChargesOnce_RevealsLowerSlopes_AndOffersWestFlank()
        {
            var session = ProgressionTestWorld.Session();
            ProgressionTestWorld.MeetLowerSlopes(session);
            session.Ledger.Set(900_000);
            Assert.AreEqual(AreaPurchaseResult.Ok, session.BuyNextArea("lower-slopes"));
            Assert.AreEqual(150_000, session.BalanceTaler);
            Assert.IsTrue(session.PlayArea.IsRevealed("lower-slopes"));
            Assert.AreEqual("west-flank", session.Unlocks.OfferedAreaId);

            Assert.AreEqual(AreaPurchaseResult.NotOnOffer, session.BuyNextArea("lower-slopes"), "a second confirm for the same area");
            Assert.AreEqual(150_000, session.BalanceTaler);
            Assert.IsFalse(session.PlayArea.IsRevealed("west-flank"));
        }

        [Test]
        public void RequirementsNotMet_ChargesAndRevealsNothing()
        {
            var session = ProgressionTestWorld.Session(easySettings: false);
            ProgressionTestWorld.Button(session, 300f);
            ProgressionTestWorld.Button(session, 500f);
            session.DailySkiers.RaiseBestTo(150);
            session.ResortValue.Reputation.Restore(40, null);
            session.Ledger.Set(5_000_000); // but no slopes
            Assert.AreEqual(AreaPurchaseResult.RequirementsNotMet, session.BuyNextArea("lower-slopes"));
            Assert.AreEqual(5_000_000, session.BalanceTaler);
            Assert.IsFalse(session.PlayArea.IsRevealed("lower-slopes"));
        }

        [TestCase(700_000L)]
        [TestCase(-10L)]
        public void TooLittleMoney_ChargesAndRevealsNothing(long balance)
        {
            var session = ProgressionTestWorld.Session();
            ProgressionTestWorld.MeetLowerSlopes(session);
            session.Ledger.Set(balance);
            Assert.AreEqual(AreaPurchaseResult.TooExpensive, session.BuyNextArea("lower-slopes"));
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.IsFalse(session.PlayArea.IsRevealed("lower-slopes"));
        }

        [Test]
        public void NothingLeftToBuy_IsNotOnOffer()
        {
            var session = ProgressionTestWorld.Session();
            foreach (var id in session.PlayArea.Definition.RevealOrder)
            {
                session.PlayArea.Reveal(id);
            }

            var balance = session.BalanceTaler;
            Assert.AreEqual(AreaPurchaseResult.NotOnOffer, session.BuyNextArea("summit"));
            Assert.AreEqual(AreaPurchaseResult.NotOnOffer, session.BuyNextArea(null));
            Assert.AreEqual(balance, session.BalanceTaler);
        }

        // ---- 5.1 resort level ----

        [Test]
        public void NewGame_IsLevel1BunnyHill_AndBuyingLowerSlopesGivesLevel2WithOneEvent()
        {
            var session = ProgressionTestWorld.Session();
            Assert.AreEqual(1, session.Level.Value);
            Assert.AreEqual("Bunny hill", session.Level.Title);
            var levels = new System.Collections.Generic.List<int>();
            session.Level.Changed += levels.Add;
            ProgressionTestWorld.MeetLowerSlopes(session);
            session.Ledger.Set(900_000);
            Assert.AreEqual(AreaPurchaseResult.Ok, session.BuyNextArea("lower-slopes"));
            Assert.AreEqual(2, session.Level.Value);
            Assert.AreEqual("Lower mountain", session.Level.Title);
            Assert.AreEqual("Level 2 · Lower mountain", session.Level.Text);
            Assert.AreEqual(new[] { 2 }, levels.ToArray());
        }

        [Test]
        public void LoadingALevel3Save_RaisesNoLevelChange()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = ProgressionTestWorld.Session(field.Clone());
            session.PlayArea.Reveal("lower-slopes");
            session.PlayArea.Reveal("west-flank");
            var loaded = GameSession.FromMap(field.Clone(), new Mogul.Simulation.Terrain.Generation.MapCover());
            loaded.UsePlayArea(ProgressionTestWorld.Map());
            var told = 0;
            loaded.Level.Changed += _ => told++;
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            Assert.AreEqual(3, loaded.Level.Value);
            Assert.AreEqual(0, told);
        }
    }
}
