using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Research;
using Mogul.Simulation.Views;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The invention and short-of-money notifications (game-play-research-panel task 3.1).</summary>
    public sealed class ResearchNotificationTests
    {
        [Test]
        public void Invention_RaisesOneInfo_WithShowInBuildMenu()
        {
            var r = new ResearchSystem();
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.Distribute(60);
            Assert.AreEqual(2, raised.Count, "the invention, then the new research");
            Assert.AreEqual(NotificationSeverity.Info, raised[0].Severity);
            Assert.AreEqual("Triple chairlift invented", raised[0].Title);
            Assert.AreEqual("Show in build menu", raised[0].ActionLabel);
            Assert.AreEqual(NotificationActions.ShowInBuildMenu, raised[0].ActionId);
            StringAssert.Contains("Triple chairlift", raised[0].Message);
        }

        [Test]
        public void QuadChairlift_BecomesAvailable()
        {
            // research-projects "Quad chairlift becomes available" (game-play-research-parallel-projects task 1.4).
            var r = new ResearchSystem();
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.SetOn("research.hospitality.hotels", true);
            r.Distribute(1000);
            Assert.AreEqual(3, raised.Count);
            Assert.AreEqual("Triple chairlift invented", raised[0].Title);
            Assert.AreEqual("Hotels invented", raised[1].Title);
            var news = raised[2];
            Assert.AreEqual(NotificationSeverity.Info, news.Severity);
            Assert.AreEqual("New research available: Quad chairlift", news.Title);
            Assert.AreEqual(ResearchSystem.OpenResearchLabel, news.ActionLabel);
            Assert.AreEqual(NotificationActions.OpenResearch, news.ActionId);
        }

        [Test]
        public void DebugInvent_AnnouncesToo()
        {
            var r = new ResearchSystem();
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            r.Invent(ResearchCatalogue.TripleChairLiftId);
            Assert.AreEqual("New research available: Quad chairlift", raised[raised.Count - 1].Title);
        }

        [Test]
        public void NothingNew_NoAnnouncement()
        {
            // research-projects "Nothing new": Mountain restaurants makes nothing else available.
            var r = new ResearchSystem();
            r.Invent("research.hospitality.mountain-huts");
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            r.SetOn("research.hospitality.mountain-restaurants", true);
            r.Distribute(1000);
            Assert.IsTrue(r.IsInvented("research.hospitality.mountain-restaurants"));
            Assert.AreEqual(1, raised.Count);
            StringAssert.DoesNotStartWith("New research available", raised[0].Title);
        }

        [Test]
        public void LoadingAndGrantBuilt_RaiseNothing()
        {
            var r = new ResearchSystem();
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            r.Restore(new Mogul.Simulation.Saving.ResearchSnapshot { Invented = new List<string> { ResearchCatalogue.TripleChairLiftId } });
            r.GrantBuilt(new[] { "lift.chair.quad" });
            Assert.IsTrue(r.IsInvented("research.lifts.quad-chair"));
            Assert.AreEqual(0, raised.Count);
        }

        [Test]
        public void ShortOfMoney_RaisesOneWarning_WithOpenResearch()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            var raised = new List<Notification>();
            r.Raised += raised.Add;
            var ledger = new Ledger(900);
            for (var d = 1; d <= 3; d++)
            {
                r.OnDayEnded(new DateTime(2026, 11, d), ledger);
            }

            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual(NotificationSeverity.Warning, raised[0].Severity);
            Assert.AreEqual(ResearchSystem.ShortOfMoneyTitle, raised[0].Title);
            Assert.AreEqual("Open Research", raised[0].ActionLabel);
            Assert.AreEqual(NotificationActions.OpenResearch, raised[0].ActionId);
        }

        [Test]
        public void ANotificationWithoutAction_HasNone()
        {
            var n = new Notification(1, NotificationSeverity.Info, "t", "m", 0);
            Assert.IsFalse(n.HasAction);
            Assert.IsNull(n.ActionLabel);
            Assert.IsNull(n.ActionId);
        }
    }
}
