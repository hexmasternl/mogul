using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Riders drawn on their carrier (game-play-real-time-motion 4.1, lift-riding spec "Riders are drawn on their
    /// carrier"): the rider's riding point is the bar's at every frame rate, Button riders use the Button pose, and three
    /// riders on a Quad chair are drawn seated on that chair.
    /// </summary>
    public sealed class RidersOnCarriersTests : HudFixture
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void Cleanup()
        {
            Time.captureDeltaTime = 0f;
            foreach (var go in _created.Where(o => o != null))
            {
                Object.Destroy(go);
            }

            _created.Clear();
        }

        /// <summary>A tow lift of <paramref name="typeId"/> somewhere on the base map.</summary>
        internal static TowLift BuildTow(GameSession session, string typeId, float length)
        {
            var field = session.Field;
            session.InPlayArea = _ => true;
            for (var z = 200f; z < field.DepthMetres - 400f; z += 140f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f; x += 140f)
                {
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var p = new float2(x, z);
                    session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
                    var result = new BuildTowLiftCommand(typeId, p, p + math.normalize(uphill) * length).Execute(session);
                    if (result.Built)
                    {
                        return result.Lift;
                    }
                }
            }

            Assert.Fail("no site for a tow lift");
            return null;
        }

        /// <summary>Guests from a hotel at the map centre, enough for <paramref name="count"/> riders.</summary>
        internal static List<Visitor> Guests(GameSession session, int count)
        {
            var field = session.Field;
            var at = new float2(field.WidthMetres * 0.5f, field.DepthMetres * 0.5f);
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, at);
            var list = new List<Visitor>();
            while (list.Count < count)
            {
                foreach (var id in session.SpawnTestVisitors().Stay.Members)
                {
                    list.Add(session.Visitors.Registry.Find(id));
                }
            }

            return list.Take(count).ToList();
        }

        /// <summary>Seats <paramref name="riders"/> on carrier <paramref name="carrier"/> of lift <paramref name="liftId"/>.</summary>
        private static void Seat(GameSession session, int liftId, int carrier, IReadOnlyList<Visitor> riders)
        {
            session.Step(); // the visitor system sees the network with the new lift
            var ride = session.Visitors.Network.Edges.First(e => e.Kind == NetworkEdgeKind.Ride && e.RefId == liftId);
            foreach (var v in riders)
            {
                v.State = VisitorState.Riding;
                v.Edge = ride.Index;
                v.Node = ride.To;
                v.LiftId = liftId;
                v.Carrier = carrier;
                v.NoWaySince = double.NaN;
            }
        }

        private static int UpCarrier(TowLift lift)
        {
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                var s = lift.CarrierArcLength(i);
                if (s > 10.0 && s < 60.0)
                {
                    return i;
                }
            }

            return -1;
        }

        [UnityTest]
        public IEnumerator ATBarRider_HoldsTheBar_In120FramesAtVaryingFrameTimes()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            var source = SimulationRunner.Current.GetComponent<VisitorRenderSource>();
            var lift = BuildTow(session, TowLiftCatalogue.TBarId, 400f);
            var riders = Guests(session, 2);
            yield return null;
            Assert.IsTrue(LiftRiderAnchors.TryGet(lift.Id, out var anchor), "the lift view seats riders");
            var view = (TowLiftView)anchor;
            Assert.AreEqual("Ride_TBar", anchor.RidePose);
            var carrier = UpCarrier(lift);
            Assert.GreaterOrEqual(carrier, 0);
            Assert.IsTrue(lift.SetRiders(carrier, 2));
            Seat(session, lift.Id, carrier, riders);
            session.Speed.Select(GameSpeed.Play);

            var frameTimes = new[] { 1f / 30f, 1f / 144f, 1f / 60f, 0.05f, 1f / 75f };
            var checkedFrames = 0;
            for (var f = 0; f < 120; f++)
            {
                Time.captureDeltaTime = frameTimes[f % frameTimes.Length];
                yield return null;
                Assert.IsTrue(view.Carriers.TryRidingPoint(carrier, out var bar, out _), $"frame {f}: the carrier is drawn ridden");
                foreach (var v in riders)
                {
                    Assert.AreEqual(VisitorState.Riding, v.State, $"frame {f}");
                    Assert.AreEqual(carrier, v.Carrier);
                    Assert.IsTrue(source.TryRidingPoint(v.Id, out var held), $"frame {f}: rider {v.Id} is drawn on the carrier");
                    Assert.Less(Vector3.Distance(held, bar), 0.01f, $"frame {f}: the rider's riding point is the bar's");
                }

                checkedFrames++;
            }

            Assert.AreEqual(120, checkedFrames);
            Assert.Greater(session.Clock.Steps, 10, "the lift moved meanwhile");
            var instances = source.Instances.ToArray().Where(i => riders.Any(r => r.Id == i.Id)).ToList();
            Assert.AreEqual(2, instances.Count);
            Assert.AreNotEqual(instances[0].Mirror, instances[1].Mirror, "one each side of the stem");
        }

        [UnityTest]
        public IEnumerator AButtonLiftRider_UsesTheButtonPose()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            var source = SimulationRunner.Current.GetComponent<VisitorRenderSource>();
            var lift = BuildTow(session, TowLiftCatalogue.ButtonId, 250f);
            var rider = Guests(session, 1)[0];
            yield return null;
            var carrier = UpCarrier(lift);
            Assert.IsTrue(lift.SetRiders(carrier, 1));
            Seat(session, lift.Id, carrier, new[] { rider });
            yield return null;
            yield return null;

            Assert.IsTrue(LiftRiderAnchors.TryGet(lift.Id, out var anchor));
            Assert.AreEqual("Ride_Button", anchor.RidePose);
            var bones = VisitorRenderAssets.Load()?.CharacterSet?.Bones;
            Assume.That(bones, Is.Not.Null, "the visitor character assets are imported");
            var suffix = rider.Sport == Mogul.Simulation.Visitors.Appearance.VisitorSport.Snowboard ? "_Board" : "_Ski";
            var button = bones.IndexOf("Ride_Button" + suffix, Mogul.Simulation.Visitors.Appearance.VisitorSex.Male);
            var tBar = bones.IndexOf("Ride_TBar" + suffix, Mogul.Simulation.Visitors.Appearance.VisitorSex.Male);
            Assert.GreaterOrEqual(button, 0, "a Button riding clip exists");
            Assert.AreNotEqual(tBar, button);
            var instance = source.Instances.ToArray().First(i => i.Id == rider.Id);
            Assert.AreEqual(button, instance.Clip, "drawn in the Button lift riding pose");
            Assert.IsTrue(source.TryRidingPoint(rider.Id, out var disc));
            Assert.IsTrue(((TowLiftView)anchor).Carriers.TryRidingPoint(carrier, out var drawn, out _));
            Assert.Less(Vector3.Distance(disc, drawn), 0.01f, "the disc between the legs");
        }

        [UnityTest]
        public IEnumerator AQuadChairWithThreeRiders_DrawsThreeSeatedVisitorsOnThatChair()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            var source = SimulationRunner.Current.GetComponent<VisitorRenderSource>();
            var field = session.Field;
            var a = new float2(field.WidthMetres * 0.5f + 200f, field.DepthMetres * 0.5f - 200f);
            var line = new ChairLiftLine(ChairLiftCatalogue.QuadId, a, a + new float2(0f, 400f), new[] { new ChairTower(200f, 10) });
            var lift = session.Lifts.AddChairLift(ChairCablePath.Build(line, field));
            var view = ChairLiftView.Create(null, ChairViewLines.LoadInfo(), lift);
            _created.Add(view.gameObject);
            var riders = Guests(session, 3);
            for (var i = 0; i < 300; i++)
            {
                session.Step(); // up to line speed
            }

            var chair = Enumerable.Range(0, lift.ChairCount).First(c => lift.IsLoadedStretch(lift.ChairArcLength(c)) && lift.ChairArcLength(c) > lift.Path.LoadLine + 20.0);
            Assert.IsTrue(lift.SetRiders(chair, 3));
            Seat(session, lift.Id, chair, riders);
            lift.Stop();
            for (var i = 0; i < 200; i++)
            {
                session.Step(); // stopped, so the chair stays on the up side
            }

            yield return null;
            yield return null;
            var instances = source.Instances.ToArray().Where(i => riders.Any(r => r.Id == i.Id)).ToList();
            Assert.AreEqual(3, instances.Count, "three visitors drawn");
            var grip = view.Chairs.ChairMatrix(chair).GetColumn(3);
            var places = new HashSet<int>();
            foreach (var instance in instances)
            {
                var offset = instance.Position - (Vector3)grip;
                Assert.AreEqual(-VisitorAttachPoints.ChairSeatBelowGrip, offset.y, 0.3f, "seated below the grip");
                Assert.Less(new Vector2(offset.x, offset.z).magnitude, 1.2f, "on that chair");
                places.Add(Mathf.RoundToInt(Vector3.Dot(offset, view.Chairs.ChairMatrix(chair).GetColumn(0)) / VisitorAttachPoints.ChairSeatPitch * 2f));
            }

            Assert.AreEqual(3, places.Count, "on three different places");
        }
    }
}
