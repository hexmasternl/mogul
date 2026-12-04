using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>lift-condition spec "Breakdown notification" and the other maintenance notifications (task 4.5).</summary>
    public sealed class MaintenanceNotificationFeedTests
    {
        [Test]
        public void Breakdown_RaisesAWarningNamingTheLift()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.WearScale = 0.0;
            session.Maintenance.BreakdownScale = 0.0;
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(1200f, 400f), 600f);

            var raised = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, () => 42.0);
            feed.Raised += raised.Add;

            session.Maintenance.BreakDown(lift.Id);

            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual("T-bar " + lift.Id + " has broken down", raised[0].Title);
            Assert.AreEqual("T-bar 3 has broken down", MaintenanceNotificationFeed.BrokeDownTitle("T-bar 3"));
            Assert.AreEqual(NotificationSeverity.Warning, raised[0].Severity);
        }

        [Test]
        public void NoMechanics_RaisesTheBuildAGarageWarning_Once()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            var lift = MaintenanceTestWorld.Chair(session, new float2(300f, 400f));
            session.Maintenance.SetCondition(lift.Id, 80.001);
            var raised = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance);
            feed.Raised += raised.Add;

            for (var i = 0; i < 120; i++)
            {
                session.Maintenance.Tick();
            }

            Assert.AreEqual(1, raised.FindAll(n => n.Title == MaintenanceNotificationFeed.NeedMechanicsTitle).Count);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Chair(session, new float2(300f, 400f));
            var raised = new List<Notification>();
            var feed = new MaintenanceNotificationFeed(session.Maintenance);
            feed.Raised += raised.Add;
            feed.Dispose();

            session.Maintenance.BreakDown(lift.Id);

            Assert.IsEmpty(raised);
        }
    }
}
