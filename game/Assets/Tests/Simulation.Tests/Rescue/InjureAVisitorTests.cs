using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Rescue
{
    /// <summary>visitor-injuries "Injure a visitor for development" (game-play-ski-patrol-rescue task 5.2).</summary>
    public sealed class InjureAVisitorTests
    {
        [Test]
        public void InjuresOneSkiingVisitorWhereTheyAre_AndRaisesTheAlarm()
        {
            var (system, world, group, t) = InjuryFlowTests.SkiingGroup(InjurySeverity.None, false);
            var skiers = group.Where(v => v.State == VisitorState.Skiing).ToList();
            var at = skiers.ToDictionary(v => v.Id, v => v.Position);
            var alarms = new List<int>();
            system.ModerateInjury += (v, _, _) => alarms.Add(v.Id);
            Assert.IsTrue(system.InjureRandomSkier(t));
            Assert.AreEqual(1, alarms.Count, "one alarm");
            var injured = system.Registry.Find(alarms[0]);
            Assert.AreEqual(VisitorState.Injured, injured.State);
            Assert.AreEqual(InjurySeverity.Moderate, injured.Injury);
            Assert.AreEqual(at[injured.Id], injured.Position, "where they were");
            Assert.AreEqual(1, group.Count(v => v.State == VisitorState.Injured), "only one");
        }

        [Test]
        public void DoesNothing_WithNobodySkiing()
        {
            var s = RescueTestWorld.Session();
            Assert.IsFalse(s.InjureRandomSkier());
            Assert.AreEqual(0, s.Rescue.Rescues.Count);
            Assert.AreEqual(0, s.Visitors.ModerateInjuriesToday);
        }
    }
}
