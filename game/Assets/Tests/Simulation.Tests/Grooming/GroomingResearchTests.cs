using Mogul.Simulation.Grooming;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Grooming
{
    /// <summary>research-tree "Groomer speed", "Winch groomer is reachable", "Planned nodes" (task 2.4).</summary>
    public sealed class GroomingResearchTests
    {
        private const string Basics = GroomingRules.GroomingBasicsResearchId;
        private const string Winch = GroomingRules.WinchResearchId;

        [Test]
        public void GroomingBasics_MakesAStandardGroomerGroom3Point75HectaresPerHour()
        {
            var session = GroomingTestWorld.Session(GroomingTestWorld.At(12, 3, 11));
            Assert.That(session.Grooming.SpeedMultiplier, Is.EqualTo(1.0));
            Assert.That(session.Research.Invent(Basics), Is.True);
            Assert.That(session.Research.Effects.GroomerSpeed, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(session.Grooming.SpeedMultiplier, Is.EqualTo(1.25).Within(1e-9));
            Assert.That(GroomerKinds.HectaresPerHour(GroomerKind.Standard) * session.Grooming.SpeedMultiplier, Is.EqualTo(3.75).Within(1e-9));
        }

        [Test]
        public void GroomingBasics_IsAvailableInANewGame_AndWinchFollowsIt()
        {
            var r = new ResearchSystem();
            Assert.That(r.StateOf(Basics), Is.EqualTo(ResearchNodeState.Off));
            Assert.That(r.StateOf(Winch), Is.EqualTo(ResearchNodeState.Locked));
            r.Invent(Basics);
            Assert.That(r.IsAvailable(Winch), Is.True);
            Assert.That(r.StateOf(Winch), Is.EqualTo(ResearchNodeState.Off), "Available: switched off until the player starts it");
            Assert.That(r.Invent(Winch), Is.True);
            Assert.That(r.IsUnlocked(GroomingRules.WinchConversionItemId), Is.True);
        }

        [Test]
        public void GroomingBasics_IsSmall_AndWinchGroomerMedium()
        {
            // game-research-cost-tiers D3: Grooming basics is Small (25 points), the Winch groomer Medium (50 points);
            // both may cost less than the Triple chairlift, which stays the cheapest Major node.
            var tree = ResearchCatalogue.Tree;
            Assert.That(tree.Find(Basics).Size, Is.EqualTo(ResearchNodeSize.Small));
            Assert.That(tree.Find(Basics).Points, Is.EqualTo(25.0).Within(1e-9));
            Assert.That(tree.Find(Winch).Size, Is.EqualTo(ResearchNodeSize.Medium));
            Assert.That(tree.Find(Winch).Points, Is.EqualTo(50.0).Within(1e-9));
            Assert.That(tree.Find(Basics).Planned, Is.False);
            Assert.That(tree.Find(Winch).Planned, Is.False);
            Assert.That(tree.Find("research.snow.snowmaking").Planned, Is.True);
        }
    }
}
