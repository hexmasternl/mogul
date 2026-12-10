using System.IO;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// Saving lift upgrades, works and replacements (game-play-lift-upgrades task 7.1, format 22): lift-upgrades "Round
    /// trip" and "Older save", lift-works "Round trip" and lift-replacement "Save during replacement".
    /// </summary>
    public sealed class LiftUpgradeSaveTests
    {
        private static GameSession QuietWorld()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.Ledger.Receive(50_000_000, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
            return session;
        }

        private static GameSession SaveAndLoad(GameSession session)
        {
            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            var restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            restored.InPlayArea = _ => true;
            restored.Maintenance.BreakdownScale = 0.0;
            return restored;
        }

        private static void RunGameSeconds(GameSession session, long seconds)
        {
            var until = session.Calendar.GameSeconds + seconds;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        private static void RunWorksOut(GameSession session, int liftId)
        {
            var until = session.Calendar.GameSeconds + 40 * LiftWorksJob.SecondsPerDay;
            while (session.LiftWorks.HasWorks(liftId) && session.Calendar.GameSeconds < until)
            {
                session.Step();
            }

            Assert.IsFalse(session.LiftWorks.HasWorks(liftId), "the works finish");
        }

        [Test]
        public void FittedUpgrades_RoundTrip_WithTheirEffects()
        {
            var session = QuietWorld();
            session.DebugInvent("research.lifts.gondola"); // a loaded save grants it for the built gondola anyway (game-play-tbar-start-lift design §4)
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            Assert.IsTrue(session.DebugFitUpgrade(gondola.Id, LiftUpgradeCatalogue.ExtraCarriersId));
            Assert.IsTrue(session.DebugFitUpgrade(gondola.Id, LiftUpgradeCatalogue.StrongerDriveId));

            var restored = SaveAndLoad(session);
            var back = restored.Lifts.FindGondolaLift(gondola.Id);

            Assert.That(restored.LiftUpgrades.FittedOn(gondola.Id), Is.EqualTo(new[]
            {
                LiftUpgradeCatalogue.ExtraCarriersId, LiftUpgradeCatalogue.StrongerDriveId,
            }));
            Assert.AreEqual(gondola.MaxSpeed, back.MaxSpeed, 1e-6f, "the upgraded maximum speed");
            Assert.AreEqual(gondola.CabinCount, back.CabinCount, "the upgraded spacing gives the same cabins");
            Assert.AreEqual(SaveFormat.ToJson(session.Capture()), SaveFormat.ToJson(restored.Capture()), "the save is stable");
        }

        [Test]
        public void OlderSave_HasNoUpgrades_ExceptCoversOnCoveredDetachables()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v21.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.AreEqual(21, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());

            Assert.AreEqual(0, session.LiftWorks.Count, "no works");
            foreach (var tow in session.Lifts.TowLifts)
            {
                Assert.IsEmpty(session.LiftUpgrades.FittedOn(tow.Id));
            }

            var covered = session.Lifts.DetachableLifts.Where(d => d.HasCovers).ToList();
            Assert.IsNotEmpty(covered, "the fixture has a covered detachable");
            foreach (var d in session.Lifts.DetachableLifts)
            {
                Assert.AreEqual(d.HasCovers ? new[] { LiftUpgradeCatalogue.WeatherCoversId } : new string[0],
                    session.LiftUpgrades.FittedOn(d.Id).ToArray());
            }
        }

        [Test]
        public void Works_RoundTrip_WithTheSameTimeLeft()
        {
            var session = QuietWorld();
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            Assert.IsTrue(session.StartUpgradeWorks(tbar.Id, LiftUpgradeCatalogue.StrongerDriveId));
            RunGameSeconds(session, LiftWorksJob.SecondsPerDay);
            var job = session.LiftWorks.Find(tbar.Id);

            var restored = SaveAndLoad(session);
            var back = restored.LiftWorks.Find(tbar.Id);

            Assert.IsNotNull(back);
            Assert.AreEqual(LiftWorksKind.Upgrade, back.Kind);
            Assert.AreEqual(job.UpgradeId, back.UpgradeId);
            Assert.AreEqual(job.Phase, back.Phase);
            Assert.AreEqual(job.SecondsLeft, back.SecondsLeft);
            Assert.AreEqual(2, back.DaysLeft);
            RunWorksOut(restored, tbar.Id);
            Assert.IsTrue(restored.LiftUpgrades.IsFitted(tbar.Id, LiftUpgradeCatalogue.StrongerDriveId));
        }

        [Test]
        public void SaveDuringReplacement_KeepsTheDaysLeft_AndBuildsTheSameLift()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            Assert.IsTrue(session.ConfirmReplacement(button.Id, TowLiftCatalogue.TBarId, out var paid), paid.Kind.ToString());
            RunGameSeconds(session, LiftWorksJob.SecondsPerDay);
            var job = session.LiftWorks.Find(button.Id);
            var name = session.Facts.For(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, button.Id)).Name;

            var restored = SaveAndLoad(session);
            var back = restored.LiftWorks.Find(button.Id);

            Assert.AreEqual(LiftWorksKind.Replacement, back.Kind);
            Assert.AreEqual(job.DaysLeft, back.DaysLeft);
            Assert.AreEqual(TowLiftCatalogue.TBarId, back.Replacement.TargetTypeId);
            Assert.AreEqual(job.Replacement.Price, back.Replacement.Price);
            RunWorksOut(restored, button.Id);
            RunWorksOut(session, button.Id);
            Assert.AreEqual(TowLiftCatalogue.TBarId, restored.Lifts.TypeIdOf(button.Id));
            Assert.AreEqual(session.Lifts.Find(button.Id).Plan.Length, restored.Lifts.Find(button.Id).Plan.Length, 1e-3f, "the same T-bar");
            Assert.AreEqual(name, restored.Lifts.NameOf(button.Id), "the name is kept");
        }
    }
}
