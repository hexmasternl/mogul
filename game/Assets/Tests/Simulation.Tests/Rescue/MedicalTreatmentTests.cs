using System.Linq;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Rescue
{
    /// <summary>medical-treatment spec (game-play-ski-patrol-rescue tasks 3.1, 3.2).</summary>
    public sealed class MedicalTreatmentTests
    {
        private static readonly float2 StationAt = new float2(1200f, 150f);
        private static readonly float2 ClinicAt = new float2(1100f, 120f);

        private static long At(double hour, long day = -1) => InjuryRollTests.At(hour, day);

        private static Visitor Patient(VisitorSystem system, FixedVisitorWorld world, InjurySeverity severity, long now, VisitorKind kind = VisitorKind.StayGuest, int nights = 4)
        {
            var home = kind == VisitorKind.StayGuest ? world.AccommodationList[0] : world.ParkingLotList[0];
            var g = system.Spawn(world, kind, home, 2, nights, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Injury = severity;
            v.State = VisitorState.Walking;
            system.Admit(v, 7, ClinicAt, now);
            return v;
        }

        [Test]
        public void AHandOverAt1120_EndsAt1320()
        {
            var s = RescueTestWorld.Session();
            RescueTestWorld.Clinic(s, ClinicAt);
            var p = s.Rescue.Hire(RescueTestWorld.Station(s, StationAt).Id);
            var v = RescueTestWorld.Injured(s, StationAt + new float2(0f, 200f), RescueTestWorld.At(11.0));
            var admitted = RescueTestWorld.RunUntil(s, RescueTestWorld.At(11.0), () => v.State == VisitorState.InTreatment, RescueTestWorld.At(12.0), 1, true);
            Assert.AreEqual(s.ServiceBuildings.All.First(b => b.Design.Kind == Mogul.Simulation.Services.ServiceBuildingKind.MedicalCentre).Id, v.ClinicId);
            var clinicId = v.ClinicId;
            Assert.AreEqual(1, s.Rescue.PatientsAt(clinicId), "in treatment, not drawn");
            var done = RescueTestWorld.RunUntil(s, admitted, () => v.State != VisitorState.InTreatment, admitted + 3 * 3600, 6, true);
            Assert.AreEqual(VisitorSystem.ModerateTreatmentSeconds, done - admitted, 6, "2 game hours");
            Assert.AreEqual((1, VisitorSystem.ModerateFeeTaler), s.Rescue.ClinicToday(clinicId));
        }

        [Test]
        public void OneModerateAndTwoMinorPatients_BookTl560()
        {
            var (system, world) = InjuryRollTests.World();

            Patient(system, world, InjurySeverity.Moderate, At(11.0));
            Patient(system, world, InjurySeverity.Minor, At(11.0));
            Patient(system, world, InjurySeverity.Minor, At(11.0));
            var received = world.Received; // after the stays were paid
            VisitorSim.Run(system, world, At(11.0), At(13.5), 6);
            Assert.AreEqual(560, world.Received - received);
        }

        [Test]
        public void MedicalCentreStatistics_CountPatientsAndFees()
        {
            var s = RescueTestWorld.Session();
            var clinic = RescueTestWorld.Clinic(s, ClinicAt);
            var a = RescueTestWorld.Injured(s, ClinicAt, RescueTestWorld.At(11.0));
            var b = RescueTestWorld.Injured(s, ClinicAt, RescueTestWorld.At(11.0));
            b.Injury = InjurySeverity.Minor;
            s.Visitors.Admit(a, clinic.Id, ClinicAt, RescueTestWorld.At(11.0));
            s.Visitors.Admit(b, clinic.Id, ClinicAt, RescueTestWorld.At(11.0));
            Assert.AreEqual(2, s.Rescue.PatientsAt(clinic.Id));
            for (var t = RescueTestWorld.At(11.0); t < RescueTestWorld.At(13.5); t += 6)
            {
                s.Visitors.Step(s.VisitorWorld, t, t + 6);
            }

            Assert.AreEqual((2, 480L), s.Rescue.ClinicToday(clinic.Id));
            Assert.AreEqual(0, s.Rescue.PatientsAt(clinic.Id));
        }

        [Test]
        public void AStayGuestWithThreeMoreNights_LeavesWithTheGroupTheNextMorning()
        {
            var (system, world) = InjuryRollTests.World();
            var v = Patient(system, world, InjurySeverity.Moderate, At(11.0), VisitorKind.StayGuest, 4);
            var group = system.Registry.FindGroup(v.GroupId);
            var day = VisitorSystem.DayOf(At(11.0));
            group.HasArrived = true;
            Assert.AreEqual(2, system.GuestsOn(VisitorHomeKind.Hotel, 1, day + 2), "booked for more nights");
            VisitorSim.Run(system, world, At(11.0), At(14.0), 6);
            Assert.That(v.State, Is.EqualTo(VisitorState.Walking).Or.EqualTo(VisitorState.InAccommodation), "home after treatment");
            Assert.IsTrue(group.EndsStayEarly);
            Assert.AreEqual(day + 1, group.DepartureDay, "leaves the next morning");
            Assert.Less(group.StayStartDay + group.StayDays, day + 2, "the beds are free from the next night");
            VisitorSim.Run(system, world, At(14.0), At(8.0, day + 1), 60);
            Assert.IsNull(system.Registry.FindGroup(group.Id), "gone with the group");
        }

        [Test]
        public void AMinorWalkIn_SkisAgainTheNextDay()
        {
            var (system, world) = InjuryRollTests.World();
            var v = Patient(system, world, InjurySeverity.Minor, At(11.0));
            var day = VisitorSystem.DayOf(At(11.0));
            VisitorSim.Run(system, world, At(11.0), At(12.0), 6);
            Assert.AreEqual(day, v.DayEndedDay, "no more skiing today");
            VisitorSim.Run(system, world, At(12.0), At(8.0, day + 1), 60);
            Assert.AreEqual(InjurySeverity.None, v.Injury, "healed");
            Assert.AreNotEqual(day + 1, v.DayEndedDay);
            Assert.IsNotNull(system.Registry.FindGroup(v.GroupId), "the stay goes on");
        }

        [Test]
        public void ADayVisitorsGroup_LeavesTheSameDay()
        {
            var (system, world) = InjuryRollTests.World();
            var v = Patient(system, world, InjurySeverity.Moderate, At(11.0), VisitorKind.DayVisitor, 1);
            var group = system.Registry.FindGroup(v.GroupId);
            var day = VisitorSystem.DayOf(At(11.0));
            VisitorSim.Run(system, world, At(11.0), At(13.5), 6);
            Assert.IsTrue(group.Members.All(id => system.Registry.Find(id).DayEndedDay == day), "the whole group's day ended");
            Assert.LessOrEqual(group.LeaveAt, At(13.5), "leaving today");
            VisitorSim.Run(system, world, At(13.5), At(22.0), 60);
            Assert.IsNull(system.Registry.FindGroup(group.Id), "gone today");
        }
    }
}
