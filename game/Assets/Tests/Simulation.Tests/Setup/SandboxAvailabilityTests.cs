using System.Linq;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Research;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Tests.Progression;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// A Sandbox game opens everything (game-play-new-game-setup 5.2; spec sandbox-mode "Build menu", "Whole map open";
    /// feature-availability "Sandbox game"): every feature available, every project invented without notifications and
    /// every area unlocked, on a new game and again on load. A Career game keeps its locks.
    /// </summary>
    public sealed class SandboxAvailabilityTests
    {
        private static readonly GameSetup Sandbox = new GameSetup(GameMode.Sandbox, DifficultyValues.Normal);

        private static GameSession NewGame(GameSetup setup) => GameSession.FromMap(SaveTestWorld.BaseField(), SaveTestWorld.Cover(), setup: setup);

        private static void AssertEverythingOpen(GameSession session)
        {
            foreach (var feature in FeatureCatalogue.All)
            {
                Assert.IsTrue(session.Features.IsAvailable(feature.Id), feature.Id + " available");
            }

            foreach (var project in session.Research.Catalogue.Where(p => !p.Planned))
            {
                Assert.IsTrue(session.Research.IsInvented(project.Id), project.Id + " invented");
            }

            Assert.IsTrue(session.IsLiftUnlocked(GondolaLiftCatalogue.Gondola8Id), "the Gondola can be built");
            Assert.IsTrue(session.IsLiftUnlocked(CableCarCatalogue.CableCar80Id), "the Cable car can be built");
            Assert.IsEmpty(session.Research.SwitchedOn, "nothing left to research");
        }

        [Test]
        public void BuildMenu_ANewSandboxGame_HasNoResearchLock_AndRaisedNoNotifications()
        {
            var session = NewGame(Sandbox);
            AssertEverythingOpen(session);
            Assert.AreEqual(ResearchSystem.FirstNotificationId, session.Research.NextNotificationId, "no research notification");
        }

        [Test]
        public void ACareerGame_KeepsItsResearchLocks()
        {
            var session = NewGame(GameSetup.CareerNormal);
            Assert.IsFalse(session.Research.Catalogue.Where(p => !p.Planned).All(p => session.Research.IsInvented(p.Id)),
                "a Career game starts with research to do");
        }

        [Test]
        public void WholeMapOpen_EveryAreaIsUnlocked()
        {
            var session = NewGame(Sandbox);
            var area = session.UsePlayArea(ProgressionTestWorld.Map());
            CollectionAssert.AreEquivalent(area.Definition.Areas.Select(a => a.Id).ToArray(), area.Revealed.ToArray(), "no area locked or fogged");
            Assert.IsNull(session.Unlocks.Offer, "nothing left to buy");

            var career = NewGame(GameSetup.CareerNormal);
            var careerArea = career.UsePlayArea(ProgressionTestWorld.Map());
            Assert.Less(careerArea.Revealed.Count, careerArea.Definition.Areas.Count, "a Career game starts with the start area");
        }

        [Test]
        public void ALoadedSandboxGame_IsOpenAgain()
        {
            var session = NewGame(Sandbox);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture());
            var (_, snapshot) = SaveFormat.Decode(file);
            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.IsTrue(loaded.IsSandbox);
            Assert.IsTrue(loaded.Ledger.Unlimited, "unlimited money after a load");
            Assert.IsFalse(loaded.AchievementsEnabled);
            AssertEverythingOpen(loaded);
            var area = loaded.UsePlayArea(ProgressionTestWorld.Map());
            Assert.AreEqual(area.Definition.Areas.Count, area.Revealed.Count);
        }
    }
}
