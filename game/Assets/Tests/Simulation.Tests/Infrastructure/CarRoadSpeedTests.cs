using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// Cars drive at real road speed at Play (game-play-car-road-speed 1.1, 2.1; motion-time "Cars drive at real road
    /// speed at Play" and "Car drive times follow the car speed"). Cars advance by calendar time, so one real second at a
    /// speed factor is factor × the daytime rate game seconds by day.
    /// </summary>
    public sealed class CarRoadSpeedTests
    {
        private const long Day = 10;
        private const float RoadKmh = 80f;
        private const float LotKmh = 10f;

        /// <summary>
        /// A test resort whose main road zig-zags 12.9 km from (300, 0) to (1200, 0), longer than the shipped one, with a
        /// connected lot at (200, 200) next to its first end, so a car from the far end drives for over two game hours.
        /// </summary>
        private static (GameSession Session, BuiltParkingLot Lot) LongRoadLot()
        {
            var session = Mogul.Tests.Services.BuildServiceBuildingCommandTests.Session();
            session.LayValleyRoad(new[]
            {
                new float2(300f, 0f), new float2(300f, 3000f), new float2(600f, 3000f), new float2(600f, 0f),
                new float2(900f, 0f), new float2(900f, 3000f), new float2(1200f, 3000f), new float2(1200f, 0f),
            });
            var lot = new BuildParkingLotCommand(new float2(200f, 200f), 0f).Execute(session).Lot;
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 216f), new float2(200f, 216f) }).Execute(session).Built);
            Assert.IsTrue(session.IsLotConnected(lot));
            return (session, lot);
        }

        /// <summary>The main road end farthest from <paramref name="lot"/> by road.</summary>
        private static int FarEnd(GameSession session, BuiltParkingLot lot)
        {
            CarSystem.RouteIn(session.Roads, session.Roads.MapEdgePointOf(0), lot, 0, out var road0);
            CarSystem.RouteIn(session.Roads, session.Roads.MapEdgePointOf(1), lot, 0, out var road1);
            return road0 >= road1 ? 0 : 1;
        }

        /// <summary>A day group of the test resort's lot whose car enters at the main road end farthest from the lot by road.</summary>
        private static VisitorGroup FarEndGroup(GameSession session, BuiltParkingLot lot, double arriveHour)
        {
            var others = new System.Collections.Generic.List<int>();
            VisitorGroup found = null;
            for (var i = 0; i < 64 && found == null; i++)
            {
                var group = CarTests.DayGroup(session, lot, arriveHour);
                if (new CarDraw(group.Id, group.Members.Count).EntryEnd == FarEnd(session, lot))
                {
                    found = group;
                }
                else
                {
                    others.Add(group.Id); // removed afterwards: a removed group's id may be handed out again
                }
            }

            foreach (var id in others)
            {
                session.Visitors.Registry.RemoveGroup(id);
            }

            Assert.IsNotNull(found, "no group enters at the far end");
            return found;
        }

        private static void StepCars(GameSession session, long from, long to, long step = 5)
        {
            for (var t = from; t < to; t += step)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, System.Math.Min(t + step, to));
            }
        }

        /// <summary>Calendar seconds that pass by day in <paramref name="realSeconds"/> at <paramref name="factor"/>.</summary>
        private static long ByDay(float realSeconds, float factor) => (long)System.Math.Round(realSeconds * factor * GameClockSettings.DayRate);

        /// <summary>A car on the road by day, far enough from its lot for the longest measurement.</summary>
        private static (GameSession Session, Car Car, long Now) CarOnTheRoadByDay()
        {
            var (session, lot) = LongRoadLot();
            var group = FarEndGroup(session, lot, 11.0);
            var now = VisitorSystem.At(Day, 8.0);
            var end = VisitorSystem.At(Day, 11.0);
            Car car = null;
            while (now < end && car == null)
            {
                StepCars(session, now, now + 5);
                now += 5;
                car = session.Cars.OfGroup(group.Id);
            }

            Assert.IsNotNull(car, "the car is on its way by day");
            Assert.AreEqual(CarState.DrivingIn, car.State);
            Assert.Greater(car.RoadLength - car.Along, 1000f, "far enough from its lot to measure");
            return (session, car, now);
        }

        [Test]
        public void ACarOnTheRoad_DrivesAbout80KmhOnScreen_AtPlay()
        {
            var (session, car, now) = CarOnTheRoadByDay();
            var before = car.Along;
            StepCars(session, now, now + ByDay(10f, session.Speed.FactorOf(GameSpeed.Play)));
            Assert.AreEqual(RoadKmh / 3.6f * 10f, car.Along - before, RoadKmh / 3.6f, "about 222 m in 10 real seconds (±10 %)");
        }

        [Test]
        public void ACarOnTheRoad_ThroughTheFixedStepLoop_DrivesAbout80KmhOnScreen_AtPlay()
        {
            var (session, car, now) = CarOnTheRoadByDay();
            session.Calendar.Set(now);
            var before = car.Along;
            session.Advance(10f * session.Speed.FactorOf(GameSpeed.Play)); // 10 real seconds at Play, in simulation seconds
            Assert.AreEqual(RoadKmh / 3.6f * 10f, car.Along - before, RoadKmh / 3.6f, "about 222 m in 10 real seconds (±10 %)");
        }

        [Test]
        public void ACarInALot_DrivesAbout10KmhOnScreen_AtPlay()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var group = CarTests.DayGroup(session, lot, 9.0);
            var t = VisitorSystem.At(Day, 6.0);
            var end = VisitorSystem.At(Day, 9.0);
            Car car = null;
            while (t < end && (car == null || car.Along < car.RoadLength + 0.1f))
            {
                StepCars(session, t, t + 1, 1);
                t++;
                car = session.Cars.OfGroup(group.Id);
            }

            Assert.IsNotNull(car);
            Assert.AreEqual(CarState.DrivingIn, car.State, "driving inside the lot");
            Assert.Greater(car.RouteLength - car.Along, LotKmh / 3.6f * 1.1f, "room left to measure");
            var before = car.Along;
            StepCars(session, t, t + ByDay(1f, session.Speed.FactorOf(GameSpeed.Play)), 1);
            Assert.AreEqual(LotKmh / 3.6f, car.Along - before, LotKmh / 3.6f * 0.1f, "about 2.8 m per real second (±10 %)");
        }

        [Test]
        public void FasterSpeeds_ScaleTheOnScreenDistance([Values(GameSpeed.Fast, GameSpeed.Faster, GameSpeed.Fastest)] GameSpeed speed)
        {
            var (session, car, now) = CarOnTheRoadByDay();
            var play = session.Speed.FactorOf(GameSpeed.Play);
            var factor = session.Speed.FactorOf(speed);
            var before = car.Along;
            StepCars(session, now, now + ByDay(1f, factor));
            var expected = RoadKmh / 3.6f * factor / play;
            Assert.AreEqual(expected, car.Along - before, expected * 0.1f, $"{factor / play}× the Play distance in one real second");
        }

        [Test]
        public void ATunedClockRate_KeepsTheOnScreenSpeed()
        {
            foreach (var dayRate in new[] { 10, 15, 20, 30 })
            {
                var perGameSecond = InfrastructureTuning.GameTimeSpeed(InfrastructureTuning.CarRoadSpeedReal, dayRate);
                Assert.AreEqual(22.2f, perGameSecond * dayRate, 2.2f, $"about 22 m per real second at day rate {dayRate}");
            }

            Assert.AreEqual(InfrastructureTuning.CarRoadSpeedReal / GameClockSettings.DayRate, InfrastructureTuning.CarRoadSpeed, 1e-5f);
            Assert.AreEqual(InfrastructureTuning.CarLotSpeedReal / GameClockSettings.DayRate, InfrastructureTuning.CarLotSpeed, 1e-5f);
        }

        [Test]
        public void DriveSeconds_UseTheSameGameTimeSpeeds()
        {
            Assert.AreEqual(1000.0 / InfrastructureTuning.CarRoadSpeed + 50.0 / InfrastructureTuning.CarLotSpeed,
                CarSystem.DriveSeconds(1050f, 1000f), 0.5);
        }

        [Test]
        public void ACarDuringTheNightFastForward_MovesItsGameTimeSpeed()
        {
            var (session, lot) = LongRoadLot();
            var group = FarEndGroup(session, lot, 8.0);
            var start = VisitorSystem.At(Day, 6.0);
            var at0630 = VisitorSystem.At(Day, 6.5);
            var at0800 = VisitorSystem.At(Day, 8.0);
            StepCars(session, start, at0630, 60); // the night runs in big calendar steps
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car, "on the road at 06:30");
            Assert.AreEqual(CarState.DrivingIn, car.State);
            var before = car.Along;
            var expected = (at0800 - at0630) * InfrastructureTuning.CarRoadSpeed;
            Assert.Greater(car.RoadLength - before, expected, "the far end is farther than 90 minutes of driving");
            StepCars(session, at0630, at0800, 60);
            Assert.AreEqual(expected, car.Along - before, expected * 0.01f, "90 game minutes of driving");
        }

        [Test]
        public void AGroupArrivingAt0830_FromTheFarEnd_StepsOutAtItsLotInTime()
        {
            var (session, lot) = LongRoadLot();
            var group = FarEndGroup(session, lot, 8.5); // the whole main road is about 2.1 game hours; cars leave from 06:00
            StepCars(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 8.5), 5);
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car);
            Assert.AreEqual(CarState.Parked, car.State, "parked by the group's arrival time");
        }
    }
}
