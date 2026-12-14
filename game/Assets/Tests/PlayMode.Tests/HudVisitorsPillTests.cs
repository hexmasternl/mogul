using System.Collections;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The visitors pill follows the running game (game-ui-hud-updates 1.3; game-hud "Visitors pill shows resort and
    /// slope counts", "HUD values stay current"): with a T-bar loop and hotel guests who start skiing, the Resort and
    /// Slopes texts match the session's counts within half a second of real time at Play and at Fastest, and Slopes
    /// shows 0 in the night fast-forward.
    /// </summary>
    public sealed class HudVisitorsPillTests : SaveFixture
    {
        /// <summary>The spec's limit on how far a HUD figure may lag the simulation, in real seconds.</summary>
        private const float LagSeconds = 0.5f;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static VisitorsPillController Pill => GameUi.Hud.Visitors;

        [UnityTest]
        public IEnumerator VisitorsArriveAndSki_PillMatchesTheSession_AtPlayAndFastest_AndSlopesIsZeroAtNight()
        {
            yield return NewGame();
            var session = Game;
            session.Speed.Select(GameSpeed.Paused);

            // Only the HUD is under test: drawing the visitors needs compute shaders a -nographics run lacks.
            var drawing = Mogul.Presentation.Session.SimulationRunner.Current.GetComponent<Mogul.Presentation.Visitors.VisitorRenderSource>();
            if (drawing != null)
            {
                drawing.enabled = false;
            }

            var day = SkiLoopSites.DayIndexOf(2027, 1, 12);
            SkiLoopSites.BuildLoopWithGuests(session, day);

            // The guests arrive in the evening and go skiing after the lift opens.
            yield return SkiLoopSites.StepUntil(session, VisitorSystem.At(day, 9.5));
            Assert.Greater(session.VisitorsInResort, 0, "the guests are in the resort");

            var maxSlopes = 0;
            yield return Watch(session, GameSpeed.Play, 3f, s => maxSlopes = Mathf.Max(maxSlopes, s));
            yield return Watch(session, GameSpeed.Fastest, 3f, s => maxSlopes = Mathf.Max(maxSlopes, s));
            Assert.Greater(maxSlopes, 0, "visitors skied, queued or rode a lift while watched");
            Assert.AreNotEqual("0", Pill.Resort.Text, "the Resort figure rose above 0");

            // Into the night: everyone has left the slopes; the pill shows 0 through the fast-forward. At Play the
            // night takes 10 real seconds (at Fastest only half a second), so watch it at Play.
            session.Speed.Select(GameSpeed.Paused);
            yield return SkiLoopSites.StepUntil(session, VisitorSystem.At(day, 21.0) + 60);
            yield return Watch(session, GameSpeed.Play, 2f, null);
            Assert.IsTrue(session.Calendar.IsNight, "the night fast-forward runs");
            Assert.AreEqual(0, session.VisitorsOnSlopes, "nobody is on the slopes at night");
            Assert.AreEqual("0", Pill.Slopes.Text, "the Slopes figure falls to 0");
            Assert.AreEqual(HudFormat.Count(session.VisitorsInResort), Pill.Resort.Text, "the Resort figure counts the guests at home");
            session.Speed.Select(GameSpeed.Paused);
        }

        /// <summary>
        /// Runs the game at <paramref name="speed"/> for <paramref name="seconds"/> of real time and checks every frame
        /// that the pill shows counts the session had within the last half second.
        /// </summary>
        private static IEnumerator Watch(GameSession session, GameSpeed speed, float seconds, System.Action<int> onSlopes)
        {
            var history = new List<(float At, string Resort, string Slopes)>();
            session.Speed.Select(speed);
            var start = Time.realtimeSinceStartup;
            yield return null;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                var now = Time.realtimeSinceStartup;
                history.Add((now, HudFormat.Count(session.VisitorsInResort), HudFormat.Count(session.VisitorsOnSlopes)));
                onSlopes?.Invoke(session.VisitorsOnSlopes);
                if (now - start > LagSeconds)
                {
                    Assert.IsTrue(SeenRecently(history, now, h => h.Resort == Pill.Resort.Text),
                        $"Resort shows {Pill.Resort.Text}; the session had {history[history.Count - 1].Resort} ({speed})");
                    Assert.IsTrue(SeenRecently(history, now, h => h.Slopes == Pill.Slopes.Text),
                        $"Slopes shows {Pill.Slopes.Text}; the session had {history[history.Count - 1].Slopes} ({speed})");
                }

                yield return null;
            }
        }

        private static bool SeenRecently(List<(float At, string Resort, string Slopes)> history, float now,
            System.Func<(float At, string Resort, string Slopes), bool> match)
        {
            for (var i = history.Count - 1; i >= 0 && now - history[i].At <= LagSeconds; i--)
            {
                if (match(history[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
