using System;
using Mogul.Simulation.Research;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// The T-bar research scenario through the session (game-play-research-panel task 7.1): Medium from 1 November 2026,
    /// one instalment per day change, the invention at the end of 7 December, and the same result with a save and
    /// load in between.
    /// </summary>
    public sealed class ResearchScenarioTests
    {
        /// <summary>Moves the clock to just before the next local midnight and steps across it (a day change).</summary>
        internal static void CrossMidnight(GameSession session)
        {
            var day = GameCalendar.DayIndexAt(session.Calendar.GameSeconds);
            var midnight = (day + 1) * GameCalendar.SecondsPerDay - (GameCalendar.IsSummerTimeAt(session.Calendar.GameSeconds) ? 3600L : 0L);
            session.Calendar.Set(midnight - 1);
            for (var guard = 0; GameCalendar.DayIndexAt(session.Calendar.GameSeconds) == day; guard++)
            {
                Assert.Less(guard, 100);
                session.Step();
            }
        }

        private static (DateTime Invented, long Balance, double Unassigned) Run(bool saveOnTwentiethNovember)
        {
            var baseField = SaveTestWorld.BaseField();
            var cover = SaveTestWorld.Cover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            Assert.IsFalse(session.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId), "locked in a new game");
            session.SetResearchBudget(ResearchBudget.Medium);
            session.SetResearchOn(ResearchCatalogue.TripleChairLiftId, true);
            DateTime? invented = null;
            while (session.Today < new DateTime(2026, 12, 8))
            {
                if (saveOnTwentiethNovember && session.Today == new DateTime(2026, 11, 20))
                {
                    session = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
                    saveOnTwentiethNovember = false;
                }

                var ending = session.Today;
                var before = session.BalanceTaler;
                var due = ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, ending);
                CrossMidnight(session);
                Assert.AreEqual(before - due, session.BalanceTaler, "the instalment for " + ending.ToShortDateString());
                if (invented == null && session.Research.IsInvented(ResearchCatalogue.TripleChairLiftId))
                {
                    invented = ending;
                }
            }

            Assert.IsTrue(session.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId), "the Triple chairlift can now be built");
            return (invented ?? DateTime.MinValue, session.BalanceTaler, session.Research.UnassignedPoints);
        }

        [Test]
        public void MediumFromFirstNovember_InventsTheTripleAtTheEndOfSevenDecember_WithOrWithoutASaveInBetween()
        {
            var straight = Run(false);
            Assert.AreEqual(new DateTime(2026, 12, 7), straight.Invented);
            Assert.AreEqual(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler - 50_000 - 7 * 1612, straight.Balance);
            Assert.AreEqual(1.284, straight.Unassigned, 1e-9, "the extra points are held");
            var saved = Run(true);
            Assert.AreEqual(straight, saved, "a save and load on 20 November changes nothing");
        }
    }
}
