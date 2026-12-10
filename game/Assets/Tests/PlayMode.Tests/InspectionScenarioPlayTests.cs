using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The inspections integration check in the Game scene (game-play-lift-inspections task 7.2): a game on 20 September
    /// with two lifts (one Good, one Poor and never serviced) run to 2 November, with the yearly inspections, the fees,
    /// the failed lift's service, re-inspection and reopening, and the lift panel's Certificate section. The game is
    /// stepped through the session in whole fixed steps, which is what Hyper speed does with more steps per frame (the
    /// results do not depend on the speed: see InspectionTests). The mechanic is hired on 4 October, after both yearly
    /// inspections, so the Poor lift is still Poor when it is inspected. Saving and loading midway is checked through
    /// the session in InspectionScenarioTests.
    /// </summary>
    public sealed class InspectionScenarioPlayTests : HudFixture
    {
        private static long At(int year, int month, int day, int hour = 0, int minute = 0) =>
            InspectionSystem.ToGameSeconds(new DateTime(year, month, day, hour, minute, 0));

        private static int ChairAt(GameSession session, float2 offset)
        {
            var focus = CameraRig.Current.View.Focus + offset;
            var line = new ChairLiftLine(ChairLiftCatalogue.DoubleId, focus - new float2(0f, 150f), focus + new float2(0f, 150f),
                new[] { new ChairTower(100f, 10), new ChairTower(200f, 10) });
            return session.Lifts.AddChairLift(ChairCablePath.Build(line, session.Field)).Id;
        }

        [UnityTest, Timeout(900_000)]
        public IEnumerator TwentySeptemberToTwoNovember_TheYearlyRoundRunsAndFailedLiftsAreFixedOrClosed()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            session.Speed.Select(GameSpeed.Paused); // the test steps the game itself
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            session.Calendar.Set(At(2027, 9, 20, 10));

            var poor = ChairAt(session, new float2(-250f, 0f)); // id 1: yearly inspection on 2 October
            var good = ChairAt(session, new float2(250f, 0f)); // id 2: 3 October
            UnityEngine.Object.FindAnyObjectByType<LiftSelectionPresenter>().Refresh();
            session.Maintenance.SetCondition(poor, 40.0);
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(session, design, 0f, r => r.IsValid);
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(session).Building;
            session.Inspections.StreamState = InspectionScenarioSeeds.FailSeed;
            session.Inspections.Sync();

            var raised = new List<(long At, Notification N)>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, () => session.Calendar.GameSeconds, session);
            feed.Raised += n => raised.Add((session.Calendar.GameSeconds, n));
            var fees = new List<long>();
            session.Ledger.Booked += b => { if (-b.Amount == InspectionTable.Fee(LiftKind.FixedGripChair)) fees.Add(-b.Amount); };

            var until = At(2027, 11, 2, 9);
            var hired = false;
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                if (!hired && session.Calendar.GameSeconds >= At(2027, 10, 4, 8))
                {
                    hired = true;
                    new HireMechanicCommand(garage.Id).Execute(session);
                }

                if (++steps % 6000 == 0)
                {
                    yield return null; // let the scene breathe
                }
            }

            // the reminder came once, on 24 September
            var reminder = raised.Where(r => r.N.Title == MaintenanceNotificationFeed.ReminderTitle).ToList();
            Assert.AreEqual(1, reminder.Count, "the reminder");
            Assert.AreEqual(new DateTime(2027, 9, 24), GameCalendarDate(reminder[0].At));

            // both yearly inspections ran on their days at 07:00, with the fee
            var inspections = session.Inspections;
            foreach (var id in new[] { poor, good })
            {
                var yearly = inspections.CertificateOf(id).History.First(h => h.Kind == InspectionKind.Yearly);
                Assert.AreEqual(At(2027, 10, 1 + id % 20, 7), yearly.At, "lift " + id + " on its day");
                Assert.AreEqual(InspectionTable.Fee(LiftKind.FixedGripChair), yearly.FeeTaler);
            }

            Assert.GreaterOrEqual(fees.Count, 2, "the fees were taken");

            // the Poor lift failed, was serviced, re-inspected and reopened
            var cert = inspections.CertificateOf(poor);
            var history = cert.History;
            Assert.IsFalse(history.First(h => h.Kind == InspectionKind.Yearly).Passed, "the Poor lift failed its yearly inspection");
            Assert.IsTrue(raised.Any(r => r.N.Title.Contains("failed its inspection")), "failure notified");
            Assert.IsTrue(history.Any(h => h.Kind == InspectionKind.Reinspection), "re-inspected after the service");
            Assert.IsNotNull(session.Maintenance.ConditionOf(poor).LastServicedAt, "serviced by the mechanic");

            // every lift: running exactly when its certificate is Valid (a lift that was not renewed is closed)
            foreach (var id in new[] { poor, good })
            {
                var c = inspections.CertificateOf(id);
                Assert.AreEqual(c.State == CertificateState.Valid && !c.IncidentRaised, session.Maintenance.ConditionOf(id).Lift.IsDriveOn, "lift " + id + " " + c.State);
                if (c.State == CertificateState.Valid)
                {
                    Assert.AreEqual(At(2028, 11, 1), c.ExpiresAt, "renewed until the next 31 October");
                }
            }

            // the panel shows the certificate and follows it
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, poor)));
            yield return null;
            var panel = (LiftDetailsContent)GameUi.Details.Content;
            panel.Refresh();
            Assert.AreEqual(LiftCertificateBlock.StateText(cert), panel.Certificate.StateLabel.text);
            yield return null;
            GameUi.Details.Body.ScrollTo(panel.Certificate.HistoryButton); // the Certificate section sits at the panel's fold
            yield return Frames(2);
            Click(panel.Certificate.HistoryButton, touch: true);
            yield return null;
            Assert.IsTrue(panel.Certificate.IsHistoryOpen, "History opens by tap");
        }

        private static DateTime GameCalendarDate(long gameSeconds) => Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(gameSeconds).Date;
    }

    /// <summary>Seeds that make the first inspection draw fail any chance below 99 %.</summary>
    internal static class InspectionScenarioSeeds
    {
        public static readonly uint FailSeed = Find();

        private static uint Find()
        {
            for (uint seed = 1; seed < 1_000_000; seed++)
            {
                var r = new Unity.Mathematics.Random(seed);
                var state = r.state;
                if (r.NextFloat() * 100f >= 99f)
                {
                    return state;
                }
            }

            throw new InvalidOperationException("no seed");
        }
    }
}
