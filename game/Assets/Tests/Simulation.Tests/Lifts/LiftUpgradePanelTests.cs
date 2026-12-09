using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The lift panel's Upgrades section, Buy confirmation, works status and Replace flow (game-play-lift-upgrades tasks
    /// 6.1–6.4; lift-upgrades, lift-works and lift-replacement specs), driven through the panel's controls.
    /// </summary>
    public sealed class LiftUpgradePanelTests
    {
        private sealed class LocksGondolas : ILiftUnlocks
        {
            public bool IsUnlocked(string liftTypeId) => !GondolaLiftCatalogue.TryGet(liftTypeId, out _);
        }

        private static GameSession QuietWorld()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.Ledger.Receive(50_000_000, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
            return session;
        }

        private static TowLift TBar(GameSession session) =>
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);

        private static LiftDetailsContent Panel(GameSession session, int liftId)
        {
            var panel = new LiftDetailsContent(() => session, liftId);
            panel.Refresh();
            return panel;
        }

        private static void RunGameSeconds(GameSession session, long seconds)
        {
            var until = session.Calendar.GameSeconds + seconds;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        private static void AssertHitTarget(Button button)
        {
            Assert.GreaterOrEqual(button.style.minWidth.value.value, 44f, button.name);
            Assert.GreaterOrEqual(button.style.minHeight.value.value, 44f, button.name);
        }

        // --- 6.1 Upgrades section ------------------------------------------------------------------------------------

        [Test]
        public void TBar_ListsItsThreeUpgrades()
        {
            var session = QuietWorld();
            var panel = Panel(session, TBar(session).Id);

            Assert.IsNotNull(panel.Upgrades);
            Assert.That(panel.Upgrades.Rows.Select(r => r.Upgrade.Id), Is.EqualTo(new[]
            {
                LiftUpgradeCatalogue.ExtraCarriersId, LiftUpgradeCatalogue.StrongerDriveId, LiftUpgradeCatalogue.HeavyDutySheavesId,
            }));
            var row = panel.Upgrades.RowOf(LiftUpgradeCatalogue.HeavyDutySheavesId);
            Assert.AreEqual("Heavy-duty sheaves", row.Name.text);
            Assert.AreEqual(LiftUpgradeCatalogue.HeavyDutySheaves.Effect, row.Effect.text);
            StringAssert.Contains("1 day", row.Figures.text);
            AssertHitTarget(row.BuyButton);
            AssertHitTarget(row.OpenResearchButton);
        }

        [Test]
        public void LockedUpgrade_ShowsRequiresResearchAndOpenResearch()
        {
            var session = QuietWorld();
            var panel = Panel(session, TBar(session).Id);
            var row = panel.Upgrades.RowOf(LiftUpgradeCatalogue.ExtraCarriersId);

            Assert.AreEqual(LiftUpgradeOffer.Locked, row.Offer);
            Assert.AreEqual("Requires research: Extra carriers", row.State.text);
            Assert.IsTrue(row.ShowsOpenResearch);
            Assert.IsFalse(row.ShowsBuy);
        }

        [Test]
        public void HeatedSeats_NeedWeatherCovers()
        {
            var session = QuietWorld();
            session.DebugInvent(LiftUpgradeCatalogue.WeatherCoversNode);
            session.DebugInvent(LiftUpgradeCatalogue.HeatedSeatsNode);
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            Assert.IsFalse(quad.HasCovers);
            var panel = Panel(session, quad.Id);

            Assert.AreEqual(5, panel.Upgrades.Rows.Count, "every upgrade fits a detachable");
            Assert.AreEqual("Needs Weather covers", panel.Upgrades.RowOf(LiftUpgradeCatalogue.HeatedSeatsId).State.text);
            Assert.IsFalse(panel.Upgrades.RowOf(LiftUpgradeCatalogue.HeatedSeatsId).ShowsBuy);
            Assert.IsTrue(panel.Upgrades.RowOf(LiftUpgradeCatalogue.WeatherCoversId).ShowsBuy);
            Assert.IsNotNull(panel.ComfortLabel, "a detachable shows its comfort");
        }

        [Test]
        public void UnlockedWhileThePanelIsOpen_TurnsLockedIntoBuy()
        {
            var session = QuietWorld();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            var panel = Panel(session, gondola.Id);
            var row = panel.Upgrades.RowOf(LiftUpgradeCatalogue.StrongerDriveId);
            Assert.AreEqual(LiftUpgradeOffer.Locked, row.Offer);

            session.DebugInvent(LiftUpgradeCatalogue.StrongerDriveNode);
            panel.Refresh();

            Assert.AreEqual(LiftUpgradeOffer.Buy, row.Offer);
            Assert.IsTrue(row.ShowsBuy);
            Assert.IsFalse(row.ShowsOpenResearch);
        }

        [Test]
        public void BrokenDownLift_OffersNoBuyAndSaysRepairFirst()
        {
            var session = QuietWorld();
            session.DebugInvent(LiftUpgradeCatalogue.HeavyDutySheavesNode);
            var tbar = TBar(session);
            Assert.IsTrue(session.Maintenance.BreakDown(tbar.Id));
            var panel = Panel(session, tbar.Id);

            Assert.IsTrue(panel.Upgrades.Rows.All(r => !r.ShowsBuy), "no row shows Buy");
            Assert.AreEqual(GameSession.RepairFirstText, panel.Upgrades.Note.text);
        }

        [Test]
        public void NotEnoughMoney_IsShownInsteadOfBuy()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.DebugInvent(LiftUpgradeCatalogue.HeavyDutySheavesNode);
            var tbar = TBar(session);
            session.BalanceTaler = 1;
            var row = Panel(session, tbar.Id).Upgrades.RowOf(LiftUpgradeCatalogue.HeavyDutySheavesId);

            Assert.AreEqual(LiftUpgradesBlock.NotEnoughMoneyText, row.State.text);
            Assert.IsFalse(row.ShowsBuy);
        }

        // --- 6.2 Buy confirmation ------------------------------------------------------------------------------------

        [Test]
        public void ConfirmAPurchase_ChargesAndStartsOneDayOfWorks()
        {
            var session = QuietWorld();
            session.DebugInvent(LiftUpgradeCatalogue.HeavyDutySheavesNode);
            var tbar = TBar(session);
            var panel = Panel(session, tbar.Id);
            var price = session.UpgradePrice(tbar.Id, LiftUpgradeCatalogue.HeavyDutySheavesId);
            var before = session.BalanceTaler;

            panel.Upgrades.Buy(LiftUpgradeCatalogue.HeavyDutySheavesId);
            Assert.IsTrue(panel.Upgrades.IsAsking);
            StringAssert.Contains("Heavy-duty sheaves", panel.Upgrades.ConfirmMessage.text);
            StringAssert.Contains(Mogul.UI.Hud.HudFormat.Taler(price), panel.Upgrades.ConfirmMessage.text);
            StringAssert.Contains("1 day", panel.Upgrades.ConfirmMessage.text);
            AssertHitTarget(panel.Upgrades.ConfirmButton);
            AssertHitTarget(panel.Upgrades.CancelButton);
            Assert.AreEqual(before, session.BalanceTaler, "nothing is charged before Confirm");

            panel.Upgrades.ConfirmPurchase();

            Assert.AreEqual(before - price, session.BalanceTaler);
            var job = session.LiftWorks.Find(tbar.Id);
            Assert.IsNotNull(job);
            Assert.AreEqual(LiftWorksKind.Upgrade, job.Kind);
            Assert.AreEqual(LiftUpgradeCatalogue.HeavyDutySheavesId, job.UpgradeId);
            Assert.AreEqual(LiftWorksJob.SecondsPerDay, job.TotalSeconds);
            Assert.IsFalse(panel.Upgrades.IsAsking);
            Assert.AreEqual(GameSession.WorksInProgressText, panel.Upgrades.Note.text);
            Assert.IsTrue(panel.Upgrades.Rows.All(r => !r.ShowsBuy), "no Buy while under works");
        }

        [Test]
        public void CancelAPurchase_ChangesNothing()
        {
            var session = QuietWorld();
            session.DebugInvent(LiftUpgradeCatalogue.HeavyDutySheavesNode);
            var tbar = TBar(session);
            var panel = Panel(session, tbar.Id);
            var before = session.BalanceTaler;

            panel.Upgrades.Buy(LiftUpgradeCatalogue.HeavyDutySheavesId);
            panel.Upgrades.CancelPurchase();

            Assert.IsFalse(panel.Upgrades.IsAsking);
            Assert.AreEqual(before, session.BalanceTaler);
            Assert.IsFalse(session.LiftWorks.HasWorks(tbar.Id));
            Assert.IsFalse(session.LiftUpgrades.IsFitted(tbar.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
        }

        // --- 6.3 Works status and upgraded figures ---------------------------------------------------------------------

        [Test]
        public void DaysLeft_RoundUpAndUpdateWhileOpen()
        {
            var session = QuietWorld();
            var tbar = TBar(session);
            Assert.IsTrue(session.StartUpgradeWorks(tbar.Id, LiftUpgradeCatalogue.StrongerDriveId));
            Assert.AreEqual(LiftWorksPhase.Working, session.LiftWorks.Find(tbar.Id).Phase, "no riders: the work starts at once");
            var panel = Panel(session, tbar.Id);
            Assert.AreEqual("Upgrade works – 3 days left", panel.StatusLabel.text);

            RunGameSeconds(session, LiftWorksJob.SecondsPerDay * 3 / 2);
            panel.Refresh();

            Assert.AreEqual("Upgrade works – 2 days left", panel.StatusLabel.text);
            Assert.AreEqual(GameSession.WorksInProgressText, panel.Replace.ReplaceButton.text);
            Assert.IsFalse(panel.Replace.ReplaceButton.enabledSelf, "Replace is disabled under works");
        }

        [Test]
        public void UpgradedFigures_AreShown()
        {
            var session = QuietWorld();
            var tbar = TBar(session);
            var panel = Panel(session, tbar.Id);
            Assert.AreEqual("3.0 m/s", panel.MaxSpeedLabel.text);
            var capacity = panel.CapacityLabel.text;

            Assert.IsTrue(session.DebugFitUpgrade(tbar.Id, LiftUpgradeCatalogue.StrongerDriveId));
            Assert.IsTrue(session.DebugFitUpgrade(tbar.Id, LiftUpgradeCatalogue.ExtraCarriersId));
            panel.Refresh();

            Assert.AreEqual("3.5 m/s", panel.MaxSpeedLabel.text);
            Assert.AreNotEqual(capacity, panel.CapacityLabel.text, "the capacity grows with extra carriers");
            Assert.AreEqual(LiftUpgradesBlock.FittedText, panel.Upgrades.RowOf(LiftUpgradeCatalogue.StrongerDriveId).State.text);
        }

        [Test]
        public void ReplacementWorks_ReadBeingReplaced()
        {
            Assert.AreEqual("Being replaced – 14 days left",
                LiftDetailsContent.WorksText(new LiftWorksJob(1, LiftWorksKind.Replacement, null, 14 * LiftWorksJob.SecondsPerDay)));
            Assert.AreEqual("Upgrade works – 1 day left",
                LiftDetailsContent.WorksText(new LiftWorksJob(1, LiftWorksKind.Upgrade, LiftUpgradeCatalogue.HeavyDutySheavesId, 3600)));
            Assert.IsNull(LiftDetailsContent.WorksText(null));
        }

        // --- 6.4 Replace -----------------------------------------------------------------------------------------------

        [Test]
        public void ReplaceAWornLift_TheButtonCanBeChosen()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            session.Maintenance.SetCondition(button.Id, 5.0);
            for (var i = 0; i < 20000 && session.Maintenance.ConditionOf(button.Id).Status != LiftStatus.ClosedForSafety; i++)
            {
                session.Step();
            }

            Assert.AreEqual(LiftStatus.ClosedForSafety, session.Maintenance.ConditionOf(button.Id).Status);
            var panel = Panel(session, button.Id);

            Assert.IsTrue(panel.Replace.ReplaceButton.enabledSelf);
            Assert.AreEqual(LiftReplaceBlock.ReplaceText, panel.Replace.ReplaceButton.text);
            AssertHitTarget(panel.Replace.ReplaceButton);
        }

        [Test]
        public void Replace_ChooseTBar_PreviewThenConfirm()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var panel = Panel(session, button.Id);
            LiftReplacePreview drawn = null;
            var before = LiftReplaceLinks.ShowPreview;
            LiftReplaceLinks.ShowPreview = p => drawn = p;
            try
            {
                panel.Replace.Open();
                Assert.IsTrue(panel.Replace.IsChoosing);
                Assert.That(panel.Replace.CardList.Select(c => c.TypeId), Is.EqualTo(LiftReplacement.Targets(TowLiftCatalogue.ButtonId)));
                var tbarCard = panel.Replace.CardOf(TowLiftCatalogue.TBarId);
                Assert.IsFalse(tbarCard.IsLocked);
                Assert.AreEqual("T-bar", tbarCard.Name.text);
                StringAssert.Contains("3 days", tbarCard.Figures.text);
                AssertHitTarget(panel.Replace.ChoiceCancelButton);

                panel.Replace.Choose(TowLiftCatalogue.TBarId);
                Assert.IsTrue(panel.Replace.IsPreviewing);
                Assert.IsNotNull(drawn, "the preview is drawn in the world");
                Assert.IsNotNull(drawn.TowPlan);
                Assert.IsTrue(panel.Replace.ConfirmButton.enabledSelf, panel.Replace.PreviewReasons.text);
                StringAssert.Contains(Mogul.UI.Hud.HudFormat.Taler(drawn.Price), panel.Replace.PreviewFigures.text);
                AssertHitTarget(panel.Replace.ConfirmButton);
                AssertHitTarget(panel.Replace.BackButton);
                AssertHitTarget(panel.Replace.CancelButton);

                panel.Replace.Back();
                Assert.IsTrue(panel.Replace.IsChoosing);
                Assert.IsNull(drawn, "Back hides the world preview");

                panel.Replace.Choose(TowLiftCatalogue.TBarId);
                var balance = session.BalanceTaler;
                var price = panel.Replace.ShownPreview.Price;
                panel.Replace.Confirm();

                Assert.AreEqual(balance - price, session.BalanceTaler);
                Assert.AreEqual(LiftWorksKind.Replacement, session.LiftWorks.Find(button.Id).Kind);
                Assert.IsFalse(panel.Replace.IsPreviewing);
                Assert.IsNull(drawn);
                panel.Refresh();
                StringAssert.StartsWith("Being replaced – 3 days left", panel.StatusLabel.text);
                Assert.IsFalse(panel.Replace.ReplaceButton.enabledSelf);
            }
            finally
            {
                LiftReplaceLinks.ShowPreview = before;
            }
        }

        [Test]
        public void Replace_TooShortLine_DisablesConfirmWithTheReason()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 200f);
            var panel = Panel(session, button.Id);

            panel.Replace.Open();
            panel.Replace.Choose(TowLiftCatalogue.TBarId);

            Assert.IsFalse(panel.Replace.ConfirmButton.enabledSelf);
            Assert.IsNotEmpty(panel.Replace.PreviewReasons.text);
            var before = session.BalanceTaler;
            panel.Replace.Confirm();
            Assert.AreEqual(before, session.BalanceTaler);
            Assert.IsFalse(session.LiftWorks.HasWorks(button.Id));

            panel.Replace.Cancel();
            Assert.IsFalse(panel.Replace.IsPreviewing);
            Assert.IsFalse(panel.Replace.IsChoosing);
        }

        [Test]
        public void LockedTarget_GondolaCardsShowALockAndOpenResearch()
        {
            var session = QuietWorld();
            session.LiftUnlocks = new LocksGondolas(); // the gondola node not invented
            var panel = Panel(session, TBar(session).Id);

            panel.Replace.Open();
            var card = panel.Replace.CardOf(GondolaLiftCatalogue.Gondola8Id);

            Assert.IsTrue(card.IsLocked);
            StringAssert.Contains(LiftReplaceBlock.LockIcon, card.LockRow.text);
            StringAssert.Contains("Requires research:", card.LockRow.text);
            Assert.IsFalse(card.ChooseButton.enabledSelf);
            Assert.AreNotEqual(DisplayStyle.None, card.OpenResearchButton.style.display.value);

            panel.Replace.Choose(GondolaLiftCatalogue.Gondola8Id);
            Assert.IsFalse(panel.Replace.IsPreviewing, "a locked type can't be chosen");
        }

        [Test]
        public void WholeFlow_UsesOnlyTappableButtons()
        {
            // Touch-only run: every step is an on-screen button of at least 44×44 px, nothing needs hover or right-click.
            var session = QuietWorld();
            session.DebugInvent(LiftUpgradeCatalogue.HeavyDutySheavesNode);
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var panel = Panel(session, button.Id);

            var buttons = panel.Root.Query<Button>().ToList()
                .Where(b => b.name.StartsWith("lift-replace") || b.name == "buy" || b.name == "open-research"
                    || b.name.StartsWith("lift-upgrade") || b.name == "choose").ToList();
            panel.Replace.Open();
            buttons.AddRange(panel.Replace.Root.Query<Button>().ToList());
            Assert.IsNotEmpty(buttons);
            foreach (var b in buttons.Distinct())
            {
                AssertHitTarget(b);
            }
        }
    }
}
