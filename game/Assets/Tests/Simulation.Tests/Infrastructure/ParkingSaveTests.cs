using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Saving lot types, the parking fee and the fee drive-ons (format 37; game-play-parking-lot-upgrade 6.1).</summary>
    public sealed class ParkingSaveTests
    {
        private static SaveSnapshot Through(SaveSnapshot snapshot) => SaveFormat.FromJson(SaveFormat.ToJson(snapshot));

        private static GameSession Load(SaveSnapshot snapshot)
        {
            var restored = RoadTests.Session();
            restored.RestoreFrom(Through(snapshot));
            return restored;
        }

        private static GameSession RoundTrip(GameSession session) => Load(session.Capture());

        /// <summary>A save with one extra lot as an older game wrote it (no type; no size when <paramref name="size"/> is null).</summary>
        private static BuiltParkingLot OlderLot(float2? size)
        {
            var (session, _) = CarTests.ConnectedLot();
            var snapshot = session.Capture();
            var lot = new ParkingLotSnapshot
            {
                Id = 50, Centre = new Vec2 { X = 600f, Y = 500f }, YawDegrees = 30f,
                Size = size == null ? null : new Vec2 { X = size.Value.x, Y = size.Value.y },
            };
            snapshot.ParkingLots.Add(lot);
            foreach (var l in snapshot.ParkingLots)
            {
                l.Type = null;
            }

            var restored = Load(snapshot);
            return restored.ParkingLots.Find(50);
        }

        [Test]
        public void RoundTrip_KeepsALargeLot_ItsPlace_RotationAndSize()
        {
            var (session, _) = CarTests.ConnectedLot();
            var snapshot = session.Capture();
            snapshot.ParkingLots.Add(new ParkingLotSnapshot
            {
                Id = 50, Centre = new Vec2 { X = 600f, Y = 500f }, YawDegrees = 30f, Size = new Vec2 { X = 90f, Y = 60f },
                Type = ParkingLotTypes.Large.Id,
            });
            var loaded = Load(snapshot);
            var again = RoundTrip(loaded).ParkingLots.Find(50);
            Assert.IsNotNull(again);
            Assert.AreSame(ParkingLotTypes.Large, again.Type);
            Assert.AreEqual(new float2(600f, 500f), again.Centre);
            Assert.AreEqual(30f, again.YawDegrees, 1e-4f);
            Assert.AreEqual(new float2(90f, 60f), again.SizeM);
            Assert.AreEqual(324, again.Spaces);
        }

        [Test]
        public void RoundTrip_KeepsABuiltSmallLotSmall()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var again = RoundTrip(session).ParkingLots.Find(lot.Id);
            Assert.AreSame(ParkingLotTypes.Small, again.Type);
        }

        [Test]
        public void OlderSave_LotWithoutASize_IsA40By25ParkingLotWith60Spaces()
        {
            var lot = OlderLot(null);
            Assert.AreSame(ParkingLotTypes.Small, lot.Type);
            Assert.AreEqual(new float2(40f, 25f), lot.SizeM);
            Assert.AreEqual(60, lot.Spaces);
        }

        [Test]
        public void OlderBigLot_100By40_IsALargeParkingLotWith240Spaces()
        {
            var lot = OlderLot(new float2(100f, 40f));
            Assert.AreSame(ParkingLotTypes.Large, lot.Type);
            Assert.AreEqual(new float2(100f, 40f), lot.SizeM, "the size is kept, even below the Large minimum");
            Assert.AreEqual(240, lot.Spaces);
        }

        [Test]
        public void OlderSmallLot_60By30_IsAParkingLot()
        {
            var lot = OlderLot(new float2(60f, 30f));
            Assert.AreSame(ParkingLotTypes.Small, lot.Type);
            Assert.AreEqual(new float2(60f, 30f), lot.SizeM);
        }

        [Test]
        public void RoundTrip_KeepsTheParkingFee()
        {
            var (session, _) = CarTests.ConnectedLot();
            session.SetParkingFee(7);
            Assert.AreEqual(7, RoundTrip(session).ParkingFees.FeeTaler);
        }

        [Test]
        public void OlderSave_HasTheDefaultFee()
        {
            var (session, _) = CarTests.ConnectedLot();
            session.SetParkingFee(7);
            var snapshot = session.Capture();
            snapshot.Infrastructure.ParkingFeeTaler = -1;
            snapshot.Infrastructure.FeeDriveOnsDay = -1;
            snapshot.Infrastructure.FeeDriveOns = 0;
            snapshot.Infrastructure.LotFeeDriveOns.Clear();
            snapshot.Infrastructure.TooExpensiveWarningDay = -1;
            var restored = Load(snapshot);
            Assert.AreEqual(2, restored.ParkingFees.FeeTaler);
            Assert.AreEqual(0, restored.ResortFeeDriveOnsToday);
        }

        [Test]
        public void OlderSave_WithoutAnInfrastructureSnapshot_HasTheDefaultFee()
        {
            var (session, _) = CarTests.ConnectedLot();
            session.SetParkingFee(7);
            var snapshot = session.Capture();
            snapshot.Infrastructure = null;
            Assert.AreEqual(2, Load(snapshot).ParkingFees.FeeTaler);
        }

        [Test]
        public void LoadAfterAWarning_RaisesNoSecondWarningThatDay()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(5);
            var raised = new List<Notification>();
            session.Visitors.Raised += raised.Add;
            DriveOn(session, 11, 9.0);
            Assert.AreEqual(1, raised.Count(n => n.Title == ParkingWarnings.TooExpensiveTitle), "raised once before saving");

            var restored = RoundTrip(session);
            Assert.AreEqual(session.ParkingWarnings.LastTooExpensiveDay, restored.ParkingWarnings.LastTooExpensiveDay);
            Assert.AreEqual(session.ResortFeeDriveOnsToday, restored.ResortFeeDriveOnsToday);
            Assert.AreEqual(session.FeeDriveOnsToday(lot.Id), restored.FeeDriveOnsToday(lot.Id));
            var again = new List<Notification>();
            restored.Visitors.Raised += again.Add;
            DriveOn(restored, 3, 13.0);
            Assert.Greater(restored.ResortFeeDriveOnsToday, 11, "more cars drove on after loading");
            Assert.IsEmpty(again.Where(n => n.Title == ParkingWarnings.TooExpensiveTitle), "no second warning that day");
        }

        private static void DriveOn(GameSession session, int cars, double fromHour)
        {
            for (var i = 0; i < cars; i++)
            {
                ParkingFeeTests.ChoosingGroup(session, fromHour + i * 0.01, 1f);
            }

            ParkingFeeTests.Run(session, fromHour - 2.5, fromHour + cars * 0.01 + 0.5);
        }
    }
}
