using System.Linq;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>
    /// The play-through of game-play-demolish-move-structures task 9.2 as an automated test: a resort with a tow lift with
    /// riders, slopes and a hotel with guests; demolish a slope, move the hotel, demolish the tow lift with riders on it,
    /// save and load. Each confirmation changes the balance by exactly the shown figures, and nothing is left behind.
    /// </summary>
    public sealed class DemolitionPlayThroughTests
    {
        /// <summary>Sets the terrain within <paramref name="radius"/> m of <paramref name="centre"/> to the height there.</summary>
        private static void LevelTerrace(Mogul.Simulation.Terrain.HeightField field, float2 centre, float radius)
        {
            var height = field.AltitudeAt(centre.x, centre.y);
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    if (math.distance(new float2(x * field.Spacing, z * field.Spacing), centre) <= radius)
                    {
                        field[x, z] = height;
                    }
                }
            }
        }

        [Test]
        public void DemolishSlope_MoveHotel_DemolishTowLiftWithRiders_SaveAndLoad()
        {
            var session = LiftDemolitionTests.Busy();
            var liftId = session.Lifts.TowLifts[0].Id;
            var liftRef = new StructureRef(StructureKind.Lift, liftId);
            Assume.That(session.RidersOn(liftId), Is.GreaterThanOrEqualTo(1), "riders on the tow lift");
            var hotel = session.Hotels.All.First();
            var hotelRef = new StructureRef(StructureKind.Hotel, hotel.Id);
            var guests = session.Visitors.Registry.All.Select(v => session.Visitors.Registry.FindGroup(v.GroupId)).Where(g => g != null && g.HomeKind == VisitorHomeKind.Hotel && g.HomeId == hotel.Id).Distinct().ToList();
            Assume.That(guests.Count, Is.GreaterThan(0), "the hotel has guests");
            var slope = session.SlopeNetwork.Slopes.Last();
            var slopeRef = new StructureRef(StructureKind.Slope, slope.Id);

            // 1. Demolish a slope: no refund, no fee, the balance does not move.
            var slopeQuote = session.QuoteDemolition(slopeRef);
            Assert.AreEqual(0, slopeQuote.RefundTaler);
            Assert.AreEqual(0, slopeQuote.FeeTaler);
            var before = session.BalanceTaler;
            var slopeOutcome = session.Demolish(slopeRef);
            Assert.That(slopeOutcome, Is.EqualTo(DemolitionOutcome.Removed).Or.EqualTo(DemolitionOutcome.Emptying));
            Assert.AreEqual(before, session.BalanceTaler, "a slope books nothing");

            // 2. Move the hotel: the balance goes down by exactly the shown price; the guests keep their rooms.
            session.BalanceTaler = 50_000_000; // a hotel move costs a quarter of Tl 4,000,000, more than the rich world holds
            Assert.IsTrue(session.TryGetSpot(hotelRef, out var from, out _, out _), "the hotel has a spot");
            // Since game-play-hotel-build-tool a moved hotel is checked with its real footprint and the hotel placement
            // rules (at most 5° and 1.5 m height difference). The rich world is one 10° slope, so level a terrace there.
            var to = from + new float2(-80f, 40f);
            LevelTerrace(session.Field, to, 90f);
            var moveQuote = session.QuoteMove(hotelRef, to, 90f);

            Assert.IsNull(moveQuote.Issue, "the new spot is allowed");
            before = session.BalanceTaler;
            var moveResult = session.Move(hotelRef, to, 90f, moveQuote.Price);
            Assert.IsTrue(moveResult.IsOk, "the move is made: " + moveResult.Kind);
            Assert.AreEqual(before - moveQuote.Price.TotalTaler, session.BalanceTaler, "the move charges the shown price");
            Assert.IsTrue(session.TryGetSpot(hotelRef, out var moved, out _, out _));
            Assert.AreEqual(to.x, moved.x, 0.01f);
            Assert.AreEqual(to.y, moved.y, 0.01f);
            foreach (var g in guests)
            {
                Assert.AreEqual(hotel.Id, g.HomeId, "the guests stay in the moved hotel");
            }

            // 3. Demolish the tow lift with riders on it: the net is booked at once, the riders finish.
            var liftQuote = session.QuoteDemolition(liftRef);
            before = session.BalanceTaler;
            Assert.AreEqual(DemolitionOutcome.Emptying, session.Demolish(liftRef));
            Assert.AreEqual(before + liftQuote.NetTaler, session.BalanceTaler, "the lift's net is booked on Confirm");
            Assert.AreEqual(0, LiftDemolitionTests.Queued(session, liftId), "its queue empties at once");

            // 4. Save and load while the lift (and maybe the slope) are still emptying.
            var json = SaveFormat.ToJson(session.Capture());
            var restored = GameSession.Restore(SaveFormat.FromJson(json), SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "save, load and save again give identical content");
            Assert.AreEqual(session.BalanceTaler, restored.BalanceTaler);
            Assert.IsTrue(restored.IsLiftDemolishing(liftId), "the lift is still emptying after the load");
            Assert.IsTrue(restored.TryGetSpot(hotelRef, out var loaded, out _, out _));
            Assert.AreEqual(to.x, loaded.x, 0.01f);
            Assert.AreEqual(to.y, loaded.y, 0.01f);

            // 5. Run on until both are gone; then nothing refers to them any more.
            var steps = 0;
            while ((restored.Lifts.TypeIdOf(liftId) != null || restored.SlopeNetwork.FindSlope(slope.Id) != null) && steps++ < 40000)
            {
                restored.Step();
            }

            Assert.IsNull(restored.Lifts.TypeIdOf(liftId), "the tow lift is gone");
            Assert.IsNull(restored.SlopeNetwork.FindSlope(slope.Id), "the slope is gone");
            Assert.AreEqual(0, restored.RidersOn(liftId));
            Assert.AreEqual(0, LiftDemolitionTests.Queued(restored, liftId));
            Assert.IsFalse(restored.LiftWorks.HasWorks(liftId));
            Assert.AreEqual(0, restored.ClosingSlopes.Count);
            Assert.IsFalse(restored.BuildValues.Of(liftRef).HasValue, "no build value left for the lift");
            Assert.IsFalse(restored.QuoteDemolition(liftRef).Exists);
            Assert.IsFalse(restored.QuoteDemolition(slopeRef).Exists);
            Assert.IsFalse(restored.LiftEnds().Any(e => e.LiftId == liftId), "no lift end left in the network");
            Assert.IsFalse(restored.Visitors.Registry.All.Any(v => v.LiftId == liftId), "no visitor is on the lift");
            Assert.DoesNotThrow(() => DemolitionTestWorld.RunGameSeconds(restored, 600), "the resort runs on");
        }
    }
}
