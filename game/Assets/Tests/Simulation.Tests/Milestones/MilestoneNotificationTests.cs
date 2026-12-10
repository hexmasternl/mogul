using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Views;
using NUnit.Framework;

namespace Mogul.Tests.Milestones
{
    /// <summary>The completion notifications (game-play-milestones task 3.2).</summary>
    public sealed class MilestoneNotificationTests
    {
        private static MilestoneDefinition Lifts(string id, int target) =>
            new MilestoneDefinition(id, "Build " + target + " lifts", MilestoneMetric.Lifts, target, new TalerGrant(1000 * target));

        [Test]
        public void OneCompletion_RaisesMilestoneReached_WithClaim()
        {
            var system = new MilestoneSystem(MilestoneCatalogue.All, new MilestoneContext(() => 1, null, null, null, null), () => 3600L);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            system.Evaluate();

            Assert.AreEqual(1, raised.Count);
            var n = raised[0];
            Assert.AreEqual("Milestone reached: Open your first lift", n.Title);
            Assert.AreEqual(NotificationSeverity.Info, n.Severity);
            StringAssert.Contains("Tl 25,000", n.Message, "the message names the reward");
            Assert.AreEqual("Claim", n.ActionLabel);
            Assert.AreEqual(MilestoneCatalogue.FirstLiftId, NotificationActions.ClaimedMilestoneOf(n.ActionId));
            Assert.AreEqual(3600.0, n.RaisedAtGameTime);
            Assert.AreEqual(MilestoneSystem.FirstNotificationId, n.Id);
        }

        [Test]
        public void FiveCompletions_RaiseOneCombinedNotification_WithoutClaim()
        {
            var catalogue = Enumerable.Range(1, 5).Select(i => Lifts("l" + i, i)).ToList();
            var system = new MilestoneSystem(catalogue, new MilestoneContext(() => 5, null, null, null, null), () => 0L);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            system.Evaluate();

            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual("5 milestones reached", raised[0].Title);
            Assert.IsFalse(raised[0].HasAction);
            foreach (var m in catalogue)
            {
                StringAssert.Contains(m.Title, raised[0].Message);
            }

            StringAssert.Contains("Goals panel", raised[0].Message);
        }

        [Test]
        public void ThreeCompletions_RaiseThreeNotifications()
        {
            var catalogue = Enumerable.Range(1, 3).Select(i => Lifts("l" + i, i)).ToList();
            var system = new MilestoneSystem(catalogue, new MilestoneContext(() => 3, null, null, null, null), () => 0L);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            system.Evaluate();
            Assert.AreEqual(3, raised.Count);
            Assert.IsTrue(raised.All(n => n.HasAction));
            CollectionAssert.AllItemsAreUnique(raised.Select(n => n.Id));
        }
    }
}
