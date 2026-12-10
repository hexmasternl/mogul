using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Groomer kinds" and "Groomers come with maintenance garages" (task 2.1).</summary>
    public sealed class GroomerFleetTests
    {
        [Test]
        public void TwoGarages_GiveFourStandardGroomers()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
            var b = MaintenanceTestWorld.Garage(session, new float2(1300f, 150f));

            var fleet = session.Grooming.Fleet();

            Assert.That(fleet.Count, Is.EqualTo(4));
            Assert.That(fleet.All(g => g.Kind == GroomerKind.Standard), Is.True);
            CollectionAssert.AreEqual(new[] { a.Id, a.Id, b.Id, b.Id }, fleet.Select(g => g.GarageId));
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 1 }, fleet.Select(g => g.Index));
            Assert.That(a.Footprint.Contains(fleet[0].Home) || math.distance(a.Centre, fleet[0].Home) < 20f, Is.True, "home on the forecourt");
        }

        [Test]
        public void NoGarage_NoGroomers() => Assert.That(MaintenanceTestWorld.Session().Grooming.Fleet(), Is.Empty);

        [Test]
        public void StandardGroomer_GroomsARedSlopeWithMoguls_ButNotABlackSlope()
        {
            Assert.That(GroomerKinds.CanGroom(GroomerKind.Standard, PisteColour.Red), Is.True, "red at mogul level 1 is currently black, but its groomed colour is red");
            Assert.That(GroomerKinds.CanGroom(GroomerKind.Standard, PisteColour.Black), Is.False);
            Assert.That(GroomerKinds.CanGroom(GroomerKind.Winch, PisteColour.Black), Is.True);
        }

        [Test]
        public void Speeds_Are3And1Point5HectaresPerHour()
        {
            Assert.That(GroomerKinds.HectaresPerHour(GroomerKind.Standard), Is.EqualTo(3.0));
            Assert.That(GroomerKinds.HectaresPerHour(GroomerKind.Winch), Is.EqualTo(1.5));
        }
    }
}
