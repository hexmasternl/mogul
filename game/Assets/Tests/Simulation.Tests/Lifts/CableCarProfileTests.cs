using Mogul.Simulation.Lifts.CableCar;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The cable car trip profile and line figures (cable car task 1.2, specs/cable-car-catalogue).</summary>
    public sealed class CableCarProfileTests
    {
        [Test]
        public void LongLineAtFullSpeed_Travels232_3s()
        {
            var p = new CableCarProfile(2500.0, 12.0);
            Assert.IsFalse(p.Triangular);
            Assert.AreEqual(24.0, p.AccelerationTime, 1e-9);
            Assert.AreEqual(144.0, p.AccelerationDistance, 1e-9);
            Assert.AreEqual(184.33, p.CruiseTime, 0.01);
            Assert.AreEqual(232.3, p.TravelTime, 0.05);
        }

        [Test]
        public void CableCar100_OnALongLine_Trip352_3s_About1022PerHour()
        {
            Assert.AreEqual(352.3, CableCarProfile.TripTime(2500.0, 12.0), 0.05);
            Assert.AreEqual(1022.0, CableCarProfile.Capacity(100, 2500.0, 12.0), 1.0);
        }

        [Test]
        public void SlowerLine_Travels428_7s_About656PerHour()
        {
            Assert.AreEqual(428.7, CableCarProfile.TravelTimeOf(2500.0, 6.0), 0.05);
            Assert.AreEqual(656.0, CableCarProfile.Capacity(100, 2500.0, 6.0), 1.0);
        }

        [Test]
        public void CableCar150_OnAShortLine_About2375PerHour()
        {
            Assert.AreEqual(227.3, CableCarProfile.TripTime(1000.0, 12.0), 0.05);
            Assert.AreEqual(2375.0, CableCarProfile.Capacity(150, 1000.0, 12.0), 1.0);
        }

        [Test]
        public void CableCar80_OnTheLongestLine_About661PerHour()
        {
            Assert.AreEqual(435.7, CableCarProfile.TripTime(3500.0, 12.0), 0.05);
            Assert.AreEqual(661.0, CableCarProfile.Capacity(80, 3500.0, 12.0), 1.0);
        }

        [Test]
        public void ShortPath_UsesTheTriangularProfile()
        {
            var p = new CableCarProfile(200.0, 12.0);
            Assert.IsTrue(p.Triangular);
            Assert.AreEqual(10.0, p.PeakSpeed, 1e-9, "sqrt(0.5 × 200)");
            Assert.AreEqual(40.0, p.TravelTime, 1e-9);
            Assert.AreEqual(100.0, p.Position(20.0), 1e-9, "halfway at half time");
            Assert.AreEqual(200.0, p.Position(40.0), 1e-9);
        }

        [TestCase(2500.0, 12.0)]
        [TestCase(200.0, 12.0)]
        [TestCase(1800.0, 6.0)]
        public void Position_AndSpeed_AreContinuous(double length, double speed)
        {
            var p = new CableCarProfile(length, speed);
            const double dt = 1e-4;
            Assert.AreEqual(0.0, p.Position(0.0));
            Assert.AreEqual(length, p.Position(p.TravelTime), 1e-9);
            Assert.AreEqual(0.0, p.Speed(p.TravelTime));
            foreach (var t in new[] { p.AccelerationTime, p.AccelerationTime + p.CruiseTime })
            {
                Assert.AreEqual(p.Position(t - dt), p.Position(t + dt), speed * 2.0 * dt + 1e-6, "no jump in position at " + t);
                Assert.AreEqual(p.Speed(t - dt), p.Speed(t + dt), 0.5 * 2.0 * dt + 1e-6, "no jump in speed at " + t);
            }

            // The speed is the derivative of the position everywhere.
            for (var t = 0.5; t < p.TravelTime; t += p.TravelTime / 37.0)
            {
                var numeric = (p.Position(t + dt) - p.Position(t - dt)) / (2.0 * dt);
                Assert.AreEqual(p.Speed(t), numeric, 1e-3, "at " + t);
            }
        }

        [Test]
        public void Figures_OfOneLine_AreEqualTwice()
        {
            CableCarFigures Make() => new CableCarFigures(CableCarCatalogue.CableCar100, 2500f, 2300f, 950f, 38f, 1, 1600f, 2780f, 12f);
            var a = Make();
            var b = Make();
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreEqual(232.3f, a.TravelTime, 0.05f);
            Assert.AreEqual(a.TravelTime, a.RideTime);
            Assert.AreEqual(352.3f, a.TripTime, 0.05f);
            Assert.AreEqual(1022f, a.Capacity, 1f);
            Assert.IsTrue(a.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base), "2,780 m is in the summit band");
            Assert.IsFalse(new CableCarFigures(CableCarCatalogue.CableCar100, 2500f, 2300f, 950f, 38f, 1, 1600f, 2450f, 12f).IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base));
            Assert.AreNotEqual(a, new CableCarFigures(CableCarCatalogue.CableCar100, 2500f, 2300f, 950f, 38f, 1, 1600f, 2780f, 6f));
        }
    }
}
