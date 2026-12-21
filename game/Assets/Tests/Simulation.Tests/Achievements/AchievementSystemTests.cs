using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>Evaluation and unlocking on a game session (game-play-achievements task 3.1; achievements "Evaluation timing", "Unlocks are permanent").</summary>
    public sealed class AchievementSystemTests
    {
        internal static AchievementProfile MemoryProfile() => new AchievementProfile(null, log: _ => { });

        [Test]
        public void BuildingADetachable_WhilePaused_UnlocksAtOnce()
        {
            var session = Mogul.Tests.Lifts.GondolaTestWorld.Session();
            session.DebugInvent("research.lifts.detachable-quad");
            var profile = MemoryProfile();
            session.Achievements.Attach(profile);
            var calendar = session.Calendar.GameSeconds;
            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstDetachableId));

            var result = new Mogul.Simulation.Lifts.Detachable.BuildDetachableLiftCommand(Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.QuadId,
                Mogul.Tests.Lifts.GondolaTestWorld.Base, Mogul.Tests.Lifts.GondolaTestWorld.At(1100f), new[] { 40f, 300f, 550f, 800f, 1060f }).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));

            Assert.AreEqual(calendar, session.Calendar.GameSeconds, "no game time passed");
            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstDetachableId));
            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstChairliftId));
        }

        [Test]
        public void NothingIsEvaluated_WhileSuspended()
        {
            var session = MaintenanceTestWorld.Session();
            var profile = MemoryProfile();
            session.Achievements.Attach(profile);
            var evaluations = session.Achievements.Evaluations;
            session.Achievements.Suspended = true;

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            Assert.AreEqual(evaluations, session.Achievements.Evaluations);
            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void ARestoredGame_IsNotEvaluatedDuringTheRestore_AndOnceAfterwards()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());

            Assert.IsFalse(loaded.Achievements.Suspended, "restore is over");
            Assert.AreEqual(0, loaded.Achievements.Evaluations, "the lift came back through the build path without an evaluation");
            var profile = MemoryProfile();
            loaded.Achievements.Attach(profile);
            Assert.AreEqual(1, loaded.Achievements.Evaluations, "one evaluation once the profile is there");
            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void OneEvaluation_UnlocksInCatalogueOrder_AndTheSameStateGivesTheSameResult()
        {
            IReadOnlyList<string> Run()
            {
                var session = MaintenanceTestWorld.Session();
                MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
                MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
                IReadOnlyList<AchievementDefinition> unlocked = null;
                session.Achievements.Unlocked += list => unlocked = list;
                session.Achievements.Attach(MemoryProfile());
                return unlocked.Select(a => a.Id).ToList();
            }

            var first = Run();
            CollectionAssert.AreEqual(new[] { AchievementCatalogue.FirstLiftId, AchievementCatalogue.FirstDetachableId }, first);
            CollectionAssert.AreEqual(first, Run());
        }

        [Test]
        public void AnUnlock_IsNotRepeated_InANewGame_AndSurvivesADemolition()
        {
            var profile = MemoryProfile();
            var first = MaintenanceTestWorld.Session();
            first.Achievements.Attach(profile);
            MaintenanceTestWorld.Tow(first, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var date = profile.UnlockedUtc(AchievementCatalogue.FirstLiftId);
            Assert.IsNotNull(date);
            var demolished = new AchievementSystem(AchievementCatalogue.All, new AchievementContext()); // no lift stands any more
            demolished.Attach(profile);
            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId), "unlocks are permanent");

            var second = MaintenanceTestWorld.Session();
            second.Achievements.Attach(profile);
            var announced = new List<AchievementDefinition>();
            second.Achievements.Unlocked += announced.AddRange;
            MaintenanceTestWorld.Tow(second, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            CollectionAssert.DoesNotContain(announced.Select(a => a.Id).ToList(), AchievementCatalogue.FirstLiftId);
            Assert.AreEqual(date, profile.UnlockedUtc(AchievementCatalogue.FirstLiftId), "the first date is kept");
        }

        [Test]
        public void CountedValues_AreOfferedAsProgress()
        {
            var session = MaintenanceTestWorld.Session();
            var profile = MemoryProfile();
            session.Achievements.Attach(profile);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(800f, 400f), 400f);

            Assert.AreEqual(2, profile.BestProgress(AchievementCatalogue.Lifts10Id));
        }

        [Test]
        public void TheSeasonEnd_UnlocksNoBreakdowns_WhenThreeLiftsRanAndNoneBrokeDown()
        {
            var session = MaintenanceTestWorld.Session();
            session.Calendar.Set(InspectionSystem.ToGameSeconds(new DateTime(2027, 10, 31, 23, 0, 0)));
            var profile = MemoryProfile();
            session.Achievements.Attach(profile);
            for (var i = 0; i < 3; i++)
            {
                var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f + 400f * i, 400f), 400f);
                session.Statistics.CountLiftMinutes(lift.Id, 60, true);
            }

            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.NoBreakdownsId), "only at the season end");
            AchievementMetricTests.RunUntil(session, new DateTime(2027, 11, 1, 0, 10, 0));

            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.NoBreakdownsId));
        }

        [Test]
        public void TheNightlyEvaluation_RunsAtTheDayChange()
        {
            var session = AchievementMetricTests.SessionAt(new DateTime(2027, 1, 10, 23, 0, 0));
            session.Achievements.Attach(MemoryProfile());
            var evaluations = session.Achievements.Evaluations;

            AchievementMetricTests.RunUntil(session, new DateTime(2027, 1, 11, 0, 10, 0));

            Assert.AreEqual(evaluations + 1, session.Achievements.Evaluations);
        }
    }
}
