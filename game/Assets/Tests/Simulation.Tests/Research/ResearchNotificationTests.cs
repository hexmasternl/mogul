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
            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual(NotificationSeverity.Info, raised[0].Severity);
            Assert.AreEqual("Triple chairlift invented", raised[0].Title);
            Assert.AreEqual("Show in build menu", raised[0].ActionLabel);
            Assert.AreEqual(NotificationActions.ShowInBuildMenu, raised[0].ActionId);
            StringAssert.Contains("Triple chairlift", raised[0].Message);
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
