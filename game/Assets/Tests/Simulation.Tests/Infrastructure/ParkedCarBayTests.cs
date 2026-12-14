using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Parked cars square in their bays (game-play-parked-car-bays).</summary>
    public sealed class ParkedCarBayTests
    {
        /// <summary>The bay centre as worked out before the shared layout (the old BayPosition maths).</summary>
        private static float2 OldBayPosition(BuiltParkingLot lot, int index)
        {
            var perRow = math.max(1, (int)math.floor(lot.SizeM.x / 2.5f));
            var rows = math.max(1, (lot.Spaces + perRow - 1) / perRow);
            var row = index / perRow;
            var col = index % perRow;
            var x = -lot.SizeM.x * 0.5f + (col + 0.5f) * lot.SizeM.x / perRow;
            var y = lot.SizeM.y * 0.5f - (row + 0.5f) * lot.SizeM.y / rows;
            return ServiceBuildingPlacement.ToWorld(lot.Centre, lot.YawDegrees, new float2(x, y));
        }

        [Test]
        public void BayPositions_AreUnchanged_ForTheDefaultLots([Values("parking-lot", "parking-lot-large")] string typeId)
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), 15f, null, typeId);
            Assert.Greater(lot.Spaces, 0);
            for (var i = 0; i < lot.Spaces; i++)
            {
                Assert.That(math.distance(lot.BayPosition(i), OldBayPosition(lot, i)), Is.LessThan(1e-3f), $"bay {i}");
            }
        }

        [Test]
        public void BayFacing_IsTheLotsMinusZ([Values(0f, 15f, 45f, 90f)] float yaw)
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), yaw);
            math.sincos(math.radians(yaw), out var s, out var c);
            var expected = new float2(-s, -c); // local (0, -1) turned by the lot's yaw
            Assert.That(math.distance(lot.BayFacing, expected), Is.LessThan(1e-4f));
            Assert.AreEqual(1f, math.length(lot.BayFacing), 1e-4f);
            var back = math.normalize(lot.Centre - lot.Entrance);
            Assert.AreEqual(1f, math.dot(lot.BayFacing, back), 1e-4f, "away from the entrance, towards the back edge");
        }

        /// <summary>A world point in the lot's own frame (+Z the front edge).</summary>
        private static float2 ToLocal(BuiltParkingLot lot, float2 world)
        {
            math.sincos(math.radians(lot.YawDegrees), out var s, out var c);
            var d = world - lot.Centre;
            return new float2(d.x * c - d.y * s, d.x * s + d.y * c);
        }

        /// <summary>Checks the in-lot legs of one bay: entrance first, every leg along a lot edge, a last leg of 2 m or more into the bay.</summary>
        private static void AssertStraightLegs(BuiltParkingLot lot, int bay, string what)
        {
            var route = lot.InLotRoute(bay);
            Assert.That(math.distance(route[0], lot.Entrance), Is.LessThan(1e-3f), $"{what}: starts at the entrance");
            Assert.That(math.distance(route[route.Count - 1], lot.BayPosition(bay)), Is.LessThan(1e-3f), $"{what}: ends at the bay centre");
            Assert.GreaterOrEqual(route.Count, 2, what);
            for (var i = 1; i < route.Count; i++)
            {
                var a = ToLocal(lot, route[i - 1]);
                var b = ToLocal(lot, route[i]);
                Assert.Greater(math.distance(a, b), 0.05f, $"{what}: leg {i} is not empty");
                Assert.IsTrue(math.abs(a.x - b.x) < 1e-3f || math.abs(a.y - b.y) < 1e-3f, $"{what}: leg {i} {a} -> {b} runs along a lot edge");
            }

            var last = route[route.Count - 1] - route[route.Count - 2];
            Assert.GreaterOrEqual(math.length(last), 2f, $"{what}: the last leg is at least 2 m");
            Assert.AreEqual(1f, math.dot(math.normalize(last), lot.BayFacing), 1e-4f, $"{what}: straight into the bay along its depth");
        }

        /// <summary>parking-lots "Cars drive to their bay along the row" over the whole size range of both lot types.</summary>
        [Test]
        public void InLotLegs_AreStraight_OverEveryAllowedSize([Values("parking-lot", "parking-lot-large")] string typeId)
        {
            var type = ParkingLotTypes.Find(typeId);
            for (var x = type.MinSideM; x <= type.MaxSideM + 1e-3f; x += 5f)
            {
                for (var z = type.MinSideM; z <= type.MaxSideM + 1e-3f; z += 5f)
                {
                    var lot = new BuiltParkingLot(1, new float2(500f, 500f), 15f, new float2(x, z), typeId);
                    var layout = lot.Layout;
                    for (var row = 0; row < layout.Rows; row++)
                    {
                        var first = row * layout.PerRow;
                        var lastInRow = math.min(lot.Spaces, first + layout.PerRow) - 1;
                        foreach (var bay in new[] { first, (first + lastInRow) / 2, lastInRow })
                        {
                            AssertStraightLegs(lot, bay, $"{typeId} {x} x {z} bay {bay}");
                        }
                    }
                }
            }
        }

        /// <summary>parking-lots "Car parks in a back row".</summary>
        [Test]
        public void ACarToABackRow_DrivesTheCentreLine_ThenTheRowsFrontLine_ThenIntoTheBay()
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), 15f, new float2(40f, 25f));
            var layout = lot.Layout;
            Assert.AreEqual(4, layout.Rows, "a lot with four rows");
            var bay = 3 * layout.PerRow + 2; // the back row, third column
            var route = lot.InLotRoute(bay);
            Assert.AreEqual(4, route.Count, "entrance, row front line on the centre line, the bay's column, the bay");
            var p1 = ToLocal(lot, route[1]);
            var p2 = ToLocal(lot, route[2]);
            Assert.AreEqual(0f, p1.x, 1e-3f, "along the lot's centre line");
            Assert.AreEqual(layout.RowFrontZ(3), p1.y, 1e-3f, "to the back row's front line");
            Assert.AreEqual(layout.BayCentre(bay).x, p2.x, 1e-3f, "along that line to the bay's column");
            Assert.AreEqual(layout.RowFrontZ(3), p2.y, 1e-3f);
            AssertStraightLegs(lot, bay, "back row");
        }

        /// <summary>parking-lots "Car parks in the front row".</summary>
        [Test]
        public void ACarToTheFrontRow_DrivesAlongTheFrontLine_ThenIntoTheBay()
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), 15f, new float2(40f, 25f));
            var route = lot.InLotRoute(0);
            Assert.AreEqual(3, route.Count, "entrance, the bay's column on the front edge, the bay");
            var p1 = ToLocal(lot, route[1]);
            Assert.AreEqual(lot.SizeM.y * 0.5f, p1.y, 1e-3f, "along the lot's front line");
            Assert.AreEqual(lot.Layout.BayCentre(0).x, p1.x, 1e-3f);
            AssertStraightLegs(lot, 0, "front row");
        }

        /// <summary>parking-lots "Car leaves": the same legs in reverse, then the entry road.</summary>
        [Test]
        public void ACarLeaving_DrivesTheSameLegsInReverse()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var bay = lot.Spaces - 1;
            var routeIn = Mogul.Simulation.Infrastructure.CarSystem.RouteIn(session.Roads, session.Roads.MapEdgePoint, lot, bay, out var roadLength);
            var routeOut = Mogul.Simulation.Infrastructure.CarSystem.RouteOut(session.Roads, lot, bay, session.Roads.MapEdgePoint, out var lotLength);
            routeIn.Reverse();
            Assert.AreEqual(routeIn.Count, routeOut.Count);
            for (var i = 0; i < routeIn.Count; i++)
            {
                Assert.That(math.distance(routeIn[i], routeOut[i]), Is.LessThan(1e-4f), $"point {i}");
            }

            var inLot = lot.InLotRoute(bay);
            inLot.Reverse();
            for (var i = 0; i < inLot.Count; i++)
            {
                Assert.That(math.distance(inLot[i], routeOut[i]), Is.LessThan(1e-4f), $"in-lot point {i}: from the bay back to the entrance");
            }

            Assert.That(math.distance(routeOut[inLot.Count], lot.EntryRoadEnd), Is.LessThan(1e-4f), "then the entry road");
            Assert.AreEqual(Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(routeOut) - roadLength, lotLength, 1e-3f);
        }

        /// <summary>parking-lots "Full lot" and "Rotated lot": every parked car on its bay centre, facing the lot's back edge.</summary>
        [Test]
        public void AFullLot_HasEveryCarSquareInItsBay([Values(0f, 15f, 45f, 90f)] float yaw)
        {
            var roads = RoadTests.Session().Roads;
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), yaw);
            var cars = new Mogul.Simulation.Infrastructure.CarSystem();
            for (var i = 0; i < lot.Spaces; i++)
            {
                cars.Park(roads, lot, 100 + i);
            }

            Assert.AreEqual(-1, cars.FreeBay(lot), "the lot is full");
            Assert.AreEqual(lot.Spaces, cars.Cars.Count);
            foreach (var car in cars.Cars)
            {
                Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.Parked, car.State);
                Assert.That(math.distance(car.Position, lot.BayPosition(car.Bay)), Is.LessThan(0.01f), $"car in bay {car.Bay} on its centre");
                Assert.That(math.distance(car.Heading, lot.BayFacing), Is.LessThan(1e-3f), $"car in bay {car.Bay} faces the back edge");
            }
        }

        /// <summary>
        /// Design D5: the planned drive to the nearest lot uses the straight in-lot legs to bay 0, so a car heading for bay
        /// 0 drives exactly as long as planned and its group is not late (the old diagonal estimate was about 15 s short).
        /// </summary>
        [Test]
        public void ThePlannedDrive_IsTheDriveOfTheRouteToBay0()
        {
            const long day = 10;
            var (session, lot) = CarTests.ConnectedLot();
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.DayVisitor,
                HomeKind = VisitorHomeKind.ParkingLot,
                HomeId = -1,
                StayStartDay = day,
                StayDays = 1,
                ArriveAt = VisitorSystem.At(day, 10.0),
                LeaveAt = VisitorSystem.At(day, 17.0),
            });
            session.Visitors.Registry.AddMember(group, new Visitor { Kind = VisitorKind.DayVisitor });
            var arrive = group.ArriveAt;
            Mogul.Simulation.Infrastructure.Car car = null;
            for (long t = VisitorSystem.At(day, 6.0); t < (long)arrive + 600 && car == null; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
                car = session.Cars.OfGroup(group.Id);
            }

            Assert.IsNotNull(car, "the car set off");
            Assert.AreEqual(0, car.Bay, "to bay 0");
            var route = Mogul.Simulation.Infrastructure.CarSystem.RouteIn(session.Roads, session.Roads.MapEdgePointOf(car.EntryEnd), lot, 0, out var road);
            var drive = Mogul.Simulation.Infrastructure.CarSystem.DriveSeconds(Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(route), road);
            Assert.AreEqual(drive, Mogul.Simulation.Infrastructure.CarSystem.DriveSeconds(car.RouteLength, car.RoadLength), 1e-3, "the car drives that route");
            Assert.AreEqual(arrive, group.ArriveAt, 0.01, "planned as long as the real drive: the group is not late");
        }

        /// <summary>parking-lots "Loaded from a save" (design D4): parked cars at their bay centre facing the back edge; a car driving in goes on to its bay.</summary>
        [Test]
        public void LoadedFromASave_ParkedCarsStandInTheirBays_AndADrivingCarGoesOn()
        {
            const long day = 10;
            var (session, lot) = CarTests.ConnectedLot();
            var parkedGroup = CarTests.DayGroup(session, lot, 8.0);
            var arrivingGroup = CarTests.DayGroup(session, lot, 9.0);
            var cars = session.Cars;
            cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(day, 6.0), VisitorSystem.At(day, 8.99));
            cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(day, 8.99), VisitorSystem.At(day, 8.995));
            Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.Parked, cars.OfGroup(parkedGroup.Id).State);
            var moving = cars.OfGroup(arrivingGroup.Id);
            Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.DrivingIn, moving.State);

            var snapshot = session.Capture();
            foreach (var c in snapshot.Infrastructure.Cars)
            {
                if (c.Group == parkedGroup.Id)
                {
                    c.Along = 20f; // as a save from before the straight legs: short of the end of the new route
                }
            }

            var restored = RoadTests.Session();
            restored.RestoreFrom(Mogul.Simulation.Saving.SaveFormat.FromJson(Mogul.Simulation.Saving.SaveFormat.ToJson(snapshot)));
            var rLot = restored.ParkingLots.Find(lot.Id);
            var parked = restored.Cars.OfGroup(parkedGroup.Id);
            Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.Parked, parked.State);
            Assert.That(math.distance(parked.Position, rLot.BayPosition(parked.Bay)), Is.LessThan(0.01f), "at its bay centre");
            Assert.That(math.distance(parked.Heading, rLot.BayFacing), Is.LessThan(1e-3f), "facing the lot's back edge");

            var driving = restored.Cars.OfGroup(arrivingGroup.Id);
            Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.DrivingIn, driving.State);
            Assert.That(math.distance(driving.Position, moving.Position), Is.LessThan(0.05f), "where it was");
            for (long t = VisitorSystem.At(day, 8.995); t < VisitorSystem.At(day, 9.5) && driving.State != Mogul.Simulation.Infrastructure.CarState.Parked; t += 5)
            {
                restored.Cars.Step(restored.Roads, restored.ParkingLots, restored.Visitors.Registry, t, t + 5);
            }

            Assert.AreEqual(Mogul.Simulation.Infrastructure.CarState.Parked, driving.State, "it went on to its bay");
            Assert.That(math.distance(driving.Position, rLot.BayPosition(driving.Bay)), Is.LessThan(0.01f));
            Assert.That(math.distance(driving.Heading, rLot.BayFacing), Is.LessThan(1e-3f));
        }

        /// <summary>
        /// Task 4.2's automated stand-in for the Play-mode look: on a lot turned 15°, a car driving in or out heads along the
        /// lot's edges everywhere inside the lot (away from the corners, where it turns), and ends facing into its bay.
        /// </summary>
        [Test]
        public void OnA15DegreeLot_CarsHeadAlongTheLotsEdges_IntoAndOutOfTheirBays()
        {
            var (session, _) = CarTests.ConnectedLot();
            var lot = new BuiltParkingLot(9, new float2(200f, 200f), 15f, new float2(60f, 40f));
            var across = math.normalize(ServiceBuildingPlacement.ToWorld(lot.Centre, 15f, new float2(1f, 0f)) - lot.Centre);
            foreach (var bay in new[] { 0, lot.Layout.PerRow + 3, lot.Spaces - 1 })
            {
                foreach (var driveOut in new[] { false, true })
                {
                    var car = new Mogul.Simulation.Infrastructure.Car { Bay = bay };
                    float lotStart, lotEnd;
                    if (driveOut)
                    {
                        car.Route = Mogul.Simulation.Infrastructure.CarSystem.RouteOut(session.Roads, lot, bay, session.Roads.MapEdgePoint, out var lotLength);
                        lotStart = 0f;
                        lotEnd = Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(lot.InLotRoute(bay));
                    }
                    else
                    {
                        car.Route = Mogul.Simulation.Infrastructure.CarSystem.RouteIn(session.Roads, session.Roads.MapEdgePoint, lot, bay, out var road);
                        lotEnd = car.RouteLength;
                        lotStart = lotEnd - Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(lot.InLotRoute(bay));
                    }

                    var corners = new System.Collections.Generic.List<float>();
                    var inLot = lot.InLotRoute(bay);
                    var sum = 0f;
                    for (var i = 1; i < inLot.Count - 1; i++)
                    {
                        sum += math.distance(inLot[i - 1], inLot[i]);
                        corners.Add(driveOut ? lotEnd - sum : lotStart + sum);
                    }

                    for (var along = lotStart + 1.05f; along <= lotEnd - 1.05f; along += 0.25f)
                    {
                        if (corners.Exists(c => math.abs(c - along) < 1.05f))
                        {
                            continue; // turning at a corner
                        }

                        car.Along = along;
                        var h = car.Heading;
                        var square = math.max(math.abs(math.dot(h, across)), math.abs(math.dot(h, lot.BayFacing)));
                        Assert.AreEqual(1f, square, 1e-3f, $"bay {bay} {(driveOut ? "out" : "in")} at {along:0.00} m: along a lot edge");
                    }

                    car.Along = driveOut ? 0f : car.RouteLength;
                    Assert.AreEqual(1f, math.abs(math.dot(car.Heading, lot.BayFacing)), 1e-3f, $"bay {bay}: square in the bay");
                }
            }
        }

        [Test]
        public void EveryBayCentre_LiesInsideTheLot([Values("parking-lot", "parking-lot-large")] string typeId, [Values(0f, 15f, 45f, 90f)] float yaw)
        {
            var type = ParkingLotTypes.Find(typeId);
            for (var x = type.MinSideM; x <= type.MaxSideM + 1e-3f; x += 5f)
            {
                for (var z = type.MinSideM; z <= type.MaxSideM + 1e-3f; z += 5f)
                {
                    var lot = new BuiltParkingLot(1, new float2(500f, 500f), yaw, new float2(x, z), typeId);
                    var footprint = lot.Footprint;
                    var layout = lot.Layout;
                    Assert.AreEqual(lot.Spaces, layout.Spaces);
                    Assert.LessOrEqual(layout.Rows * layout.PerRow, lot.Spaces + layout.PerRow - 1, $"{x} x {z}: no empty row");
                    for (var i = 0; i < lot.Spaces; i++)
                    {
                        Assert.IsTrue(footprint.Contains(lot.BayPosition(i)), $"{x} x {z} bay {i} inside the lot");
                    }
                }
            }
        }
    }
}
