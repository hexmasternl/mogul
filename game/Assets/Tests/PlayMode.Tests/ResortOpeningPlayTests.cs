using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The November scenario in the Game scene (game-play-resort-opening 4.1): a new game on 1 November, a T-bar, a
    /// slope loop and an apartment built on the real map before noon, run to the next evening. The opening notification
    /// reaches the HUD drawer and its Show me centres the apartment, guests arrive the same day, go out skiing the next
    /// morning, and accommodation and pass income come in.
    /// </summary>
    public sealed class ResortOpeningPlayTests : HudFixture
    {
        [UnityTest]
        public IEnumerator ANewGame_OpensOnceTheFirstLoopAndApartmentAreBuilt()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = runner.Session;
            runner.GameSpeed = 0f; // the test steps the session itself
            session.BalanceTaler = 10_000_000;
            var nov1 = VisitorSystem.DayOf(session.Calendar.GameSeconds);
            Assert.AreEqual(VisitorSim(2026, 11, 1), nov1, "a new game starts on 1 November 2026");
            Assert.Less(VisitorSystem.HourOf(session.Calendar.GameSeconds), 12.0, "before noon");

            var camera = CameraControls.Current;
            Assert.IsNotNull(camera);
            var apartment = BuildLoopAndApartment(session, camera.TargetView.Focus);
            if (apartment == null)
            {
                Assert.Inconclusive("no spot for a T-bar loop and an apartment near the start view");
            }

            var apartmentRef = new StructureRef(StructureKind.Apartment, apartment.Id);
            session.SetNightlyPrice(apartmentRef, (int)(session.NightlyValueOf(apartmentRef) * 0.6)); // every group accepts
            Assert.IsTrue(session.VisitorWorld.Network.HasSkiLoop);

            var raised = new List<Notification>();
            var hudHadIt = false;
            session.Visitors.Raised += n =>
            {
                raised.Add(n);
                if (n.Severity == NotificationSeverity.Info)
                {
                    // The HUD listens to the same feed (subscribed first): the queue has it now.
                    hudHadIt = Hud.Notifications.UnreadCount > 0;
                }
            };
            var outNextMorning = new HashSet<int>();
            var skiedNextMorning = new HashSet<int>();
            var nextEvening = VisitorSystem.At(nov1 + 1, 18.0);
            var steps = 0;
            while (session.Calendar.GameSeconds < nextEvening)
            {
                session.Step();
                var t = session.Calendar.GameSeconds;
                if (VisitorSystem.DayOf(t) == nov1 + 1 && VisitorSystem.HourOf(t) < 13.0)
                {
                    foreach (var v in session.Visitors.Registry.All)
                    {
                        if (v.IsOutside)
                        {
                            outNextMorning.Add(v.Id);
                        }

                        if (v.State == VisitorState.Riding || v.State == VisitorState.Skiing)
                        {
                            skiedNextMorning.Add(v.Id);
                        }
                    }
                }

                if (++steps % 5000 == 0)
                {
                    yield return null;
                }
            }

            Assert.IsTrue(session.Visitors.Opening.Open);
            Assert.AreEqual(nov1, session.Visitors.Opening.OpeningDay, "opened on 1 November");
            var info = raised.Where(n => n.Severity == NotificationSeverity.Info).ToList();
            Assert.AreEqual(1, info.Count, "one opening notification");
            var stays = session.Visitors.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest).ToList();
            Assert.IsTrue(stays.Any(g => g.StayStartDay == nov1 && g.HasArrived), "guests arrived the same day");
            Assert.Greater(outNextMorning.Count, 0, "guests go out the next morning");
            Assert.Greater(skiedNextMorning.Count, 0, "and ride or ski");
            Assert.Greater(session.Visitors.Income.AccommodationSeason, 0, "accommodation income");
            Assert.Greater(session.Visitors.Income.LiftPassSeason, 0, "pass income");

            // The notification is in the HUD drawer, and Show me centres the apartment.
            Assert.IsTrue(hudHadIt, "the HUD queue received the opening notification");
            yield return Frames(2);

            // An Info line fades after 8 s of real time, and the run above takes longer: clear the queue and show the
            // same notification again to use its Show me.
            for (var i = 0; i < 100 && Hud.Notifications.Shown != null; i++)
            {
                if (!Hud.Notifications.Dismiss())
                {
                    Hud.Notifications.Open();
                    Hud.Notifications.Close();
                }
            }

            // The camera's focus rectangle (CameraBounds) may not reach the spot this search found on the test map; lift it
            // so the check is about where Show me points, not about the camera limits.
            Mogul.Presentation.Viewing.CameraRig.Current.IgnoreLimits = true;
            Hud.Notifications.Add(info[0]);
            yield return Frames(2);
            Assert.AreSame(info[0], Hud.Notifications.Shown, "the opening notification is shown");
            Click(Hud.Drawer.LineButton);
            yield return Frames(2);
            var button = Hud.Drawer.ShowMeButton;
            Assert.IsTrue(Hud.Notifications.IsOpen, "the drawer is open");
            Assert.AreEqual(DisplayStyle.Flex, button.resolvedStyle.display, "it offers Show me");
            Click(button);
            Assert.IsFalse(Hud.Notifications.IsOpen, "Show me closes the drawer");
            yield return Frames(30);
            Assert.Less(math.distance(camera.TargetView.Focus, apartment.Centre), 1f,
                $"Show me centres the apartment at {apartment.Centre}, camera at {camera.TargetView.Focus}");
            Mogul.Presentation.Viewing.CameraRig.Current.IgnoreLimits = false;
        }

        private static long VisitorSim(int year, int month, int day)
        {
            var target = new System.DateTime(year, month, day);
            for (long d = 0; d < 4000; d++)
            {
                if (Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(VisitorSystem.At(d, 12.0)).Date == target)
                {
                    return d;
                }
            }

            return -1;
        }

        /// <summary>
        /// A T-bar of 330–400 m up the fall line near <paramref name="near"/>, a slope from beside its top back to beside
        /// its base, and an apartment near its base; returns the apartment, or null when the map has no such spot.
        /// </summary>
        private static BuiltApartment BuildLoopAndApartment(GameSession session, float2 near)
        {
            var field = session.Field;
            var candidates = new List<(float Distance, float2 At)>();
            for (var z = 80f; z < field.DepthMetres - 80f; z += 40f)
            {
                for (var x = 80f; x < field.WidthMetres - 80f; x += 40f)
                {
                    var d = math.distance(new float2(x, z), near);
                    if (d < 900f)
                    {
                        candidates.Add((d, new float2(x, z)));
                    }
                }
            }

            foreach (var (_, at) in candidates.OrderBy(c => c.Distance).Take(800))
            {
                var steep = field.SteepnessAt(at.x, at.y);
                var fall = field.FallDirectionAt(at.x, at.y);
                if (steep < 5f || steep > 30f || math.lengthsq(fall) < 1e-6f)
                {
                    continue;
                }

                var up = -math.normalize(fall);
                var side = new float2(up.y, -up.x);
                foreach (var length in new[] { 400f, 330f })
                {
                    var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, at, at + up * length).Execute(session);
                    if (!tow.Built)
                    {
                        continue;
                    }

                    var ends = session.LiftEnds().First(e => e.LiftId == tow.Lift.Id);
                    foreach (var s in new[] { 1f, -1f })
                    {
                        var slope = session.BuildSlope(new SlopeRequest(ends.Exit + s * side * 40f + up * 30f, 120f,
                            ends.Entrance + s * side * 40f - up * 30f, 120f));
                        if (!slope.Built)
                        {
                            continue;
                        }

                        var apartment = BuildApartmentNear(session, ends.Entrance - s * side * 60f - up * 20f);
                        if (apartment != null)
                        {
                            return apartment;
                        }
                    }

                    break;
                }
            }

            return null;
        }

        private static BuiltApartment BuildApartmentNear(GameSession session, float2 near)
        {
            foreach (var design in ApartmentCatalogue.All)
            {
                for (var r = 0f; r <= 120f; r += 20f)
                {
                    for (var a = 0f; a < 360f; a += 30f)
                    {
                        var at = near + r * new float2(math.sin(math.radians(a)), math.cos(math.radians(a)));
                        if (!session.InPlayArea(at))
                        {
                            continue; // the camera (and so Show me) stays inside the play area
                        }

                        foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
                        {
                            var built = new BuildApartmentCommand(design.Id, at, yaw).Execute(session);
                            if (built.Built)
                            {
                                return built.Apartment;
                            }
                        }
                    }
                }
            }

            return null;
        }
    }
}
