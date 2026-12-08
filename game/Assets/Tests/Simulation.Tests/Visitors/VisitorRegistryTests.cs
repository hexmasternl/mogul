using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Visitor records, groups and stable ids (game-play-visitor-spawning 2.1).</summary>
    public sealed class VisitorRegistryTests
    {
        private static VisitorGroup Group(VisitorRegistry registry, int members, int homeId = 3)
        {
            var group = registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.StayGuest, HomeKind = VisitorHomeKind.Hotel, HomeId = homeId, StayStartDay = 40, StayDays = 7,
            });
            for (var i = 0; i < members; i++)
            {
                registry.AddMember(group, new Visitor { Skill = VisitorSkill.Novice, AppearanceSeed = (ulong)(i + 1) });
            }

            return group;
        }

        [Test]
        public void Members_ShareTheGroupsHomeAndStay()
        {
            var registry = new VisitorRegistry();
            var group = Group(registry, 4);
            Assert.AreEqual(4, registry.Count);
            foreach (var v in group.Members.Select(registry.Find))
            {
                Assert.AreEqual(group.Id, v.GroupId);
                Assert.AreEqual(VisitorHomeKind.Hotel, v.HomeKind);
                Assert.AreEqual(3, v.HomeId);
                Assert.AreEqual(40, v.StayStartDay);
                Assert.AreEqual(7, v.StayDays);
            }
        }

        [Test]
        public void Ids_AreStableAfterRemoval_AndFreedIdsAreReused()
        {
            var registry = new VisitorRegistry();
            var a = Group(registry, 2);
            var b = Group(registry, 3);
            var bIds = b.Members.ToArray();
            CollectionAssert.AreEqual(new[] { 3, 4, 5 }, bIds);

            registry.RemoveGroup(a.Id);
            Assert.AreEqual(3, registry.Count);
            Assert.IsNull(registry.Find(1));
            foreach (var id in bIds)
            {
                Assert.AreEqual(id, registry.Find(id).Id, "the other group's ids did not move");
            }

            var c = Group(registry, 3);
            Assert.AreEqual(a.Id, c.Id, "the freed group id is reused");
            CollectionAssert.AreEqual(new[] { 1, 2, 6 }, c.Members, "freed visitor ids first, lowest first");
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, registry.All.Select(v => v.Id).ToArray(), "id order");
        }

        [Test]
        public void Appearance_IsMadeFromTheSeed()
        {
            var v = new Visitor { AppearanceSeed = 12345, Sex = Simulation.Visitors.Appearance.VisitorSex.Female };
            Assert.AreEqual(v.Appearance, new Visitor { AppearanceSeed = 12345, Sex = Simulation.Visitors.Appearance.VisitorSex.Female }.Appearance);
        }
    }
}
