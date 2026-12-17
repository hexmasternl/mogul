using Mogul.UI.Game;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The performance overlay's labels, text and refresh cost (game-ui-performance-overlay section 2).</summary>
    public sealed class PerformanceOverlayTests
    {
        private static PerformanceSample Sample(double averageMs = 16f, double worstMs = 16f)
        {
            var sample = PerformanceSample.Unavailable;
            sample.Fps = 1000.0 / averageMs;
            sample.AverageFrameMs = averageMs;
            sample.WorstFrameMs = worstMs;
            sample.MainThreadMs = 8.25;
            sample.RenderThreadMs = 3.5;
            sample.CpuLoadPercent = 23.4;
            sample.SystemUsedBytes = 812.0 * 1024 * 1024;
            sample.GcUsedBytes = 120.0 * 1024 * 1024;
            sample.GcReservedBytes = 160.0 * 1024 * 1024;
            sample.GfxUsedBytes = 300.0 * 1024 * 1024;
            sample.GcAllocatedInFrameBytes = 1536;
            sample.DrawCalls = 1200;
            sample.Batches = 800;
            sample.SetPassCalls = 120;
            sample.Triangles = 1234567;
            sample.ScreenWidth = 1920;
            sample.ScreenHeight = 1080;
            sample.QualityName = "High";
            sample.VSyncCount = 0;
            sample.TargetFrameRate = -1;
            return sample;
        }

        [Test]
        public void EveryFigureHasALabelWithItsUnit_AndGpuShowsNotAvailable()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            overlay.Apply(Sample());
            foreach (var name in PerformanceOverlay.FigureNames)
            {
                Assert.That(overlay.Figure(name), Is.Not.Null, name);
                Assert.That(overlay.Figure(name).text, Is.Not.Empty, name);
            }

            Assert.That(overlay.Figure(PerformanceOverlay.FpsName).text, Is.EqualTo("Frame rate 62.5 fps"));
            Assert.That(overlay.Figure(PerformanceOverlay.FrameAverageName).text, Is.EqualTo("Frame avg 16.0 ms"));
            Assert.That(overlay.Figure(PerformanceOverlay.MainThreadName).text, Is.EqualTo("Main thread 8.3 ms").Or.EqualTo("Main thread 8.2 ms"));
            Assert.That(overlay.Figure(PerformanceOverlay.GpuName).text, Is.EqualTo("GPU n/a"), "GPU time not reported");
            Assert.That(overlay.Figure(PerformanceOverlay.CpuLoadName).text, Is.EqualTo("CPU load 23 %"));
            Assert.That(overlay.Figure(PerformanceOverlay.MemoryName).text, Is.EqualTo("Memory 812 MB"));
            Assert.That(overlay.Figure(PerformanceOverlay.ManagedName).text, Is.EqualTo("Managed heap 120 MB used · 160 MB reserved"));
            Assert.That(overlay.Figure(PerformanceOverlay.GraphicsMemoryName).text, Is.EqualTo("Graphics memory 300 MB"));
            Assert.That(overlay.Figure(PerformanceOverlay.GcAllocName).text, Is.EqualTo("GC alloc 1.5 KB/frame"));
            Assert.That(overlay.Figure(PerformanceOverlay.DrawCallsName).text, Is.EqualTo("Draw calls 1,200 · batches 800"));
            Assert.That(overlay.Figure(PerformanceOverlay.TrianglesName).text, Is.EqualTo("Triangles 1,234,567"));
            Assert.That(overlay.Figure(PerformanceOverlay.ResolutionName).text, Is.EqualTo("Resolution 1920×1080"));
            Assert.That(overlay.Figure(PerformanceOverlay.QualityName).text, Is.EqualTo("Quality High"));
            Assert.That(overlay.Figure(PerformanceOverlay.VSyncName).text, Is.EqualTo("VSync off · target default"));
        }

        [Test]
        public void UnavailableFigures_ShowNotAvailable()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            overlay.Apply(PerformanceSample.Unavailable);
            Assert.That(overlay.Figure(PerformanceOverlay.FpsName).text, Is.EqualTo("Frame rate n/a"));
            Assert.That(overlay.Figure(PerformanceOverlay.MemoryName).text, Is.EqualTo("Memory n/a"));
            Assert.That(overlay.Figure(PerformanceOverlay.GcAllocName).text, Is.EqualTo("GC alloc n/a"));
            Assert.That(overlay.Figure(PerformanceOverlay.SetPassName).text, Is.EqualTo("Set-pass calls n/a"));
        }

        [Test]
        public void VSyncAndTargetText()
        {
            Assert.That(PerformanceOverlay.VSyncText(1, 60), Is.EqualTo("VSync every frame · target 60 fps"));
            Assert.That(PerformanceOverlay.VSyncText(2, 0), Is.EqualTo("VSync every 2nd frame · target default"));
            Assert.That(PerformanceOverlay.VSyncText(4, 30), Is.EqualTo("VSync every 4th frame · target 30 fps"));
        }

        [Test]
        public void AnUnchangedRefresh_WritesNoLabels()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            overlay.Apply(Sample());
            var writes = overlay.LabelWrites;
            Assert.That(writes, Is.EqualTo(PerformanceOverlay.FigureNames.Length), "the first refresh writes every label");
            overlay.Apply(Sample());
            Assert.That(overlay.LabelWrites, Is.EqualTo(writes), "nothing changed, nothing written");
            overlay.Apply(Sample(averageMs: 20));
            Assert.That(overlay.LabelWrites, Is.EqualTo(writes + 2), "only the frame rate and the average frame time");
        }

        [Test]
        public void FrameTimesOverBudget_AreAmberThenRed()
        {
            Assert.That(PerformanceOverlay.SeverityOf(16.0), Is.EqualTo(FrameSeverity.Normal));
            Assert.That(PerformanceOverlay.SeverityOf(16.6), Is.EqualTo(FrameSeverity.Normal));
            Assert.That(PerformanceOverlay.SeverityOf(16.8), Is.EqualTo(FrameSeverity.Warn));
            Assert.That(PerformanceOverlay.SeverityOf(33.3), Is.EqualTo(FrameSeverity.Warn));
            Assert.That(PerformanceOverlay.SeverityOf(33.4), Is.EqualTo(FrameSeverity.Bad));
            Assert.That(PerformanceOverlay.SeverityOf(1000.0 * (1f / 60f)), Is.EqualTo(FrameSeverity.Normal), "a float 60 fps frame is on budget");
            Assert.That(PerformanceOverlay.SeverityOf(1000.0 * (1f / 30f)), Is.EqualTo(FrameSeverity.Warn), "a float 30 fps frame is amber, not red");
            Assert.That(PerformanceOverlay.SeverityOf(double.NaN), Is.EqualTo(FrameSeverity.Normal));
        }

        /// <summary>Scenarios "Frame time over budget" and "Frame time far over budget".</summary>
        [Test]
        public void TheFrameLabels_TakeTheirBudgetColour()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            overlay.Apply(Sample(averageMs: 20, worstMs: 40));
            var fps = overlay.Figure(PerformanceOverlay.FpsName);
            var average = overlay.Figure(PerformanceOverlay.FrameAverageName);
            var worst = overlay.Figure(PerformanceOverlay.FrameWorstName);
            Assert.IsTrue(fps.ClassListContains(PerformanceOverlay.WarnClass), "fps amber");
            Assert.IsTrue(average.ClassListContains(PerformanceOverlay.WarnClass), "average amber");
            Assert.IsTrue(worst.ClassListContains(PerformanceOverlay.BadClass), "worst red");
            Assert.IsFalse(worst.ClassListContains(PerformanceOverlay.WarnClass));

            overlay.Apply(Sample(averageMs: 10, worstMs: 12));
            foreach (var label in new[] { fps, average, worst })
            {
                Assert.IsFalse(label.ClassListContains(PerformanceOverlay.WarnClass), label.name);
                Assert.IsFalse(label.ClassListContains(PerformanceOverlay.BadClass), label.name);
            }

            Assert.IsFalse(overlay.Figure(PerformanceOverlay.MemoryName).ClassListContains(PerformanceOverlay.WarnClass), "other figures stay plain");
        }

        [Test]
        public void HiddenOnCreation_AndShowingStartsTheSampler_HidingStopsIt()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            Assert.IsFalse(overlay.IsVisible);
            Assert.That(overlay.Root.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.IsFalse(overlay.Sampler.IsRunning);
            Assert.That(overlay.Sampler.RecordersRunning, Is.Zero, "no recorders while hidden");
            overlay.Tick(0.1f);
            Assert.That(overlay.Sampler.Frames.Count, Is.Zero, "no frames measured while hidden");

            overlay.IsVisible = true;
            try
            {
                Assert.That(overlay.Root.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.IsTrue(overlay.Sampler.IsRunning);
                Assert.That(overlay.Sampler.RecordersRunning, Is.GreaterThan(0));
                Assert.That(overlay.Figure(PerformanceOverlay.MemoryName).text, Is.Not.Empty, "showing refreshes at once");
                overlay.Tick(1f / 60f);
                Assert.That(overlay.Sampler.Frames.Count, Is.EqualTo(1));
            }
            finally
            {
                overlay.IsVisible = false;
            }

            Assert.That(overlay.Root.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(overlay.Sampler.RecordersRunning, Is.Zero, "the recorders are disposed on hide");
            var writes = overlay.LabelWrites;
            overlay.Refresh();
            Assert.That(overlay.LabelWrites, Is.EqualTo(writes), "a hidden overlay refreshes nothing");
        }

        /// <summary>Task 3.1: the camera read-out tells when it opens or closes, once per change.</summary>
        [Test]
        public void TheCameraReadOut_RaisesOpenChanged_OnlyWhenItsStateChanges()
        {
            var camera = CameraDebugPanel.Attach(new VisualElement());
            var raised = new System.Collections.Generic.List<bool>();
            camera.OpenChanged += raised.Add;
            camera.IsOpen = true;
            camera.IsOpen = true;
            camera.IsOpen = false;
            camera.IsOpen = false;
            CollectionAssert.AreEqual(new[] { true, false }, raised);
        }

        [Test]
        public void TheOverlayRefreshesAtLeastTwiceASecond() => Assert.That(PerformanceOverlay.RefreshMs, Is.LessThanOrEqualTo(500));

        [Test]
        public void TheOverlayAndEveryLabelIgnorePicking()
        {
            var overlay = PerformanceOverlay.Attach(new VisualElement(), null);
            Assert.That(overlay.Root.pickingMode, Is.EqualTo(PickingMode.Ignore));
            overlay.Root.Query<VisualElement>().ForEach(e => Assert.That(e.pickingMode, Is.EqualTo(PickingMode.Ignore), e.name));
            Assert.That(overlay.Root.style.backgroundColor.value.a, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(overlay.Root.style.backgroundColor.value.r, Is.Zero);
        }
    }
}
