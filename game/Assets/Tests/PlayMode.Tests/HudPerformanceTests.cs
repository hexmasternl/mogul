using System;
using System.Collections;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The HUD stays inside the 1 ms UI budget (game-player-hud design, task 7.1): its per-frame tick is measured
    /// through its profiler marker while a notification queue and money flashes are live, and a steady HUD
    /// allocates nothing per frame.
    /// </summary>
    public sealed class HudPerformanceTests : HudFixture
    {
        private const double BudgetNs = 1_000_000;

        [UnityTest]
        public IEnumerator Tick_StaysUnderOneMillisecond_PerFrame([Values(false, true)] bool resortMenuOpen)
        {
            yield return NewGame();
            if (resortMenuOpen)
            {
                // game-hud-resort-menu task 5.2: the budget holds with the Resort menu open as well.
                Click(GameUi.ResortMenu.Pill);
                yield return Frames(20);
                Assert.IsTrue(GameUi.ResortMenu.IsOpen);
            }

            var source = new FakeStatusSource();
            Hud.UseStatus(source);
            var session = GameUi.Session;
            session.PlaceholderNotifications.Raise(Mogul.Simulation.Views.NotificationSeverity.Urgent, "Lift stopped", "The T-bar stopped.", 0);
            session.PlaceholderNotifications.Raise(Mogul.Simulation.Views.NotificationSeverity.Info, "Snowfall", "Fresh snow overnight.", 0);
            yield return Frames(5);

            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, HudController.TickMarkerName, 300);
            long worst = 0;
            long total = 0;
            var samples = 0;
            for (var frame = 0; frame < 240; frame++)
            {
                if (frame % 15 == 0)
                {
                    var s = source.Current;
                    source.Current = s.WithBalance(s.BalanceTaler + 1_250);
                }

                yield return null;
                if (recorder.LastValue > 0)
                {
                    worst = Math.Max(worst, recorder.LastValue);
                    total += recorder.LastValue;
                    samples++;
                }
            }

            Assert.Greater(samples, 100, "the marker is recorded every frame");
            var average = total / (double)samples;
            Debug.Log($"HUD tick (Resort menu {(resortMenuOpen ? "open" : "closed")}): average {average / 1000:0.0} µs, worst {worst / 1000:0.0} µs over {samples} frames");
            Assert.Less(average, BudgetNs, "average HUD tick");
            Assert.Less(worst, BudgetNs, "worst HUD tick");
        }

        [UnityTest]
        public IEnumerator SteadyHud_AllocatesNothing_PerTick()
        {
            yield return NewGame();
            Hud.UseStatus(new FakeStatusSource());
            yield return Frames(3);

            // Drive the HUD by hand over many polls with unchanged values: nothing is rebuilt, nothing allocated.
            var t = Time.unscaledTimeAsDouble + 10;
            for (var i = 0; i < 20; i++)
            {
                Hud.Tick(t += 0.1);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++)
            {
                Hud.Tick(t += 0.1);
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before, "bytes allocated by 200 steady ticks");
        }
    }
}
