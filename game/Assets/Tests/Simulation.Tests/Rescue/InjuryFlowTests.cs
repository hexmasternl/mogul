using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Rescue
{
    /// <summary>visitor-injuries "Minor injury", "Moderate injury" and "Injury statistics" (game-play-ski-patrol-rescue tasks 1.3–1.5).</summary>
    public sealed class InjuryFlowTests
    {
        private static long At(double hour) => InjuryRollTests.At(hour);

        /// <summary>Steps 6 s at a time from <paramref name="t"/> until <paramref name="until"/> holds or <paramref name="limit"/> passes.</summary>
        internal static long StepUntil(VisitorSystem system, IVisitorWorld world, long t, System.Func<bool> until, long limit)
        {
            while (!until() && t < limit)
            {
                system.Step(world, t, t + 6);
                t += 6;
            }

            return t;
        }

        /// <summary>A group of three intermediates skiing; the first is <paramref name="victim"/> with <paramref name="severity"/> 40 m further down its run.</summary>
        internal static (VisitorSystem, FixedVisitorWorld, List<Visitor>, long) SkiingGroup(InjurySeverity severity, bool clinic)
        {
            var (system, world) = InjuryRollTests.World();
            system.InjuryTuning.Scale = 0.0;
            if (clinic)
            {
                world.ClinicList.Add(new VisitorClinic(7, new float2(1060f, 200f)));
            }

            var group = InjuryRollTests.Group(system, world, 3, At(10.0), VisitorSkill.Intermediate);
            var v = group[0];
            var t = StepUntil(system, world, At(10.0), () => v.State == VisitorState.Skiing, At(12.0));
            Assert.AreEqual(VisitorState.Skiing, v.State, "on a run");
            v.PendingInjury = severity;
            v.InjuryAt = v.Along + 40f;
            return (system, world, group, t);
        }

        [Test]
        public void MinorInjury_WithAMedicalCentre_SlowsDown_WalksThere_AndGoesHomeAfterTreatment()
        {
            var (system, world, group, t) = SkiingGroup(InjurySeverity.Minor, true);
            var v = group[0];
            var before = v.Along;
            system.Step(world, t, t + 6);
            t += 6;
            var healthy = v.Along - before;
            t = StepUntil(system, world, t, () => v.Injury == InjurySeverity.Minor, t + 600);
            Assert.AreEqual(InjurySeverity.Minor, v.Injury);
            Assert.AreEqual(1, system.MinorInjuriesToday);
            before = v.Along;
            system.Step(world, t, t + 6);
            t += 6;
            Assert.AreEqual(healthy * 0.5f, v.Along - before, healthy * 0.05f, "the rest of the run at half speed");

            t = StepUntil(system, world, t, () => v.State != VisitorState.Skiing, t + 3600);
            Assert.AreEqual(VisitorState.Walking, v.State);
            Assert.AreEqual("Walking to the medical centre", system.ActivityText(v));
            t = StepUntil(system, world, t, () => v.State == VisitorState.InTreatment, t + 3600);
            Assert.AreEqual(VisitorState.InTreatment, v.State, "treated");
            var admitted = t;
            var received = world.Received;
            t = StepUntil(system, world, t, () => v.State != VisitorState.InTreatment, t + 7200);
            Assert.AreEqual(VisitorSystem.MinorTreatmentSeconds, t - admitted, 12, "30 minutes");
            Assert.AreEqual(received + VisitorSystem.MinorFeeTaler, world.Received, "the walk-in's fee");
            StepUntil(system, world, t, () => v.State == VisitorState.InAccommodation, t + 3600);
            Assert.AreEqual(VisitorState.InAccommodation, v.State, "home");
            Assert.IsTrue(group.Skip(1).All(m => m.DayEndedDay != VisitorSystem.DayOf(t)), "the rest of the group skis on");
        }

        [Test]
        public void MinorInjury_WithoutAMedicalCentre_GoesHomeAndSkisNoMoreToday()
        {
            var (system, world, group, t) = SkiingGroup(InjurySeverity.Minor, false);
            var v = group[0];
            t = StepUntil(system, world, t, () => v.Injury == InjurySeverity.Minor && v.State != VisitorState.Skiing, t + 3600);
            Assert.AreEqual(VisitorState.Walking, v.State);
            var skiedAgain = false;
            var others = false;
            VisitorSim.Run(system, world, t, At(16.0), 6, _ =>
            {
                skiedAgain |= v.State == VisitorState.Skiing || v.State == VisitorState.Queueing;
                others |= group[1].State == VisitorState.Skiing || group[2].State == VisitorState.Skiing;
            });
            Assert.IsFalse(skiedAgain, "no more skiing today");
            Assert.AreEqual(VisitorState.InAccommodation, v.State);
            Assert.IsTrue(others, "the others ski on");
        }

        [Test]
        public void ModerateInjury_LiesAtThePoint_RaisesTheAlarm_AndTheGroupStops()
        {
            var (system, world, group, t) = SkiingGroup(InjurySeverity.Moderate, false);
            var v = group[0];
            var alarms = new List<(int, int)>();
            system.ModerateInjury += (x, slope, _) => alarms.Add((x.Id, slope));
            t = StepUntil(system, world, t, () => v.State == VisitorState.Injured, t + 600);
            Assert.AreEqual(VisitorState.Injured, v.State);
            Assert.AreEqual(1, alarms.Count, "one alarm");
            Assert.AreEqual(v.Id, alarms[0].Item1);
            Assert.AreEqual(1, system.ModerateInjuriesToday);
            var point = v.Position;

            var queuedAgain = new HashSet<int>();
            var wasQueueing = group.ToDictionary(m => m.Id, m => m.State == VisitorState.Queueing);
            VisitorSim.Run(system, world, t, t + 2 * 3600, 6, _ =>
            {
                foreach (var m in group.Skip(1))
                {
                    if (m.State == VisitorState.Queueing && !wasQueueing[m.Id])
                    {
                        queuedAgain.Add(m.Id);
                    }

                    wasQueueing[m.Id] = m.State == VisitorState.Queueing;
                }
            });

            Assert.AreEqual(VisitorState.Injured, v.State, "still waiting");
            Assert.AreEqual(point, v.Position, "at the injury point");
            Assert.IsEmpty(queuedAgain, "the others join no lift queue");
            Assert.IsTrue(group.Skip(1).All(m => m.State == VisitorState.InAccommodation), "the others went home");
        }

        [Test]
        public void TodaysInjuryCounts_StartAgainAtLiftOpening()
        {
            var (system, world) = InjuryRollTests.World();
            system.MinorInjuriesToday = 2;
            system.ModerateInjuriesToday = 1;
            Assert.AreEqual(2, system.MinorInjuriesToday);
            Assert.AreEqual(1, system.ModerateInjuriesToday);
            VisitorSim.Run(system, world, At(12.0), At(12.0) + 24 * 3600, 600);
            Assert.AreEqual(0, system.MinorInjuriesToday);
            Assert.AreEqual(0, system.ModerateInjuriesToday);
        }

        [Test]
        public void MinorAndModerateInjuries_AreCounted()
        {
            var (system, world, group, t) = SkiingGroup(InjurySeverity.Minor, false);
            group[1].PendingInjury = InjurySeverity.None;
            StepUntil(system, world, t, () => group[0].Injury == InjurySeverity.Minor, t + 600);
            Assert.IsTrue(system.InjureNow(group.FirstOrDefault(m => m.State == VisitorState.Skiing && m != group[0])?.Id ?? -1, t)
                          || system.InjureRandomSkier(t), "a skier injured");
            Assert.AreEqual(1, system.MinorInjuriesToday);
            Assert.AreEqual(1, system.ModerateInjuriesToday);
        }
    }
}
