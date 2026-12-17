#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>How a frame figure is tinted in the performance overlay.</summary>
    public enum FrameSeverity
    {
        Normal,
        Warn,
        Bad,
    }

    /// <summary>
    /// Development-only performance overlay (game-ui-performance-overlay): a compact black, semi-transparent panel in
    /// the top-left of the safe area, below the HUD top bar, with the live frame rate, frame and thread times, CPU
    /// load, memory and rendering figures from a <see cref="PerformanceSampler"/>. It is read-only and ignores
    /// pointer input, so taps and drags reach the map underneath. Compiled only into the editor and development builds.
    /// </summary>
    public sealed class PerformanceOverlay
    {
        public const string RootName = "performance-overlay";
        public const string FpsName = "perf-fps";
        public const string FrameAverageName = "perf-frame-average";
        public const string FrameWorstName = "perf-frame-worst";
        public const string MainThreadName = "perf-main-thread";
        public const string RenderThreadName = "perf-render-thread";
        public const string GpuName = "perf-gpu";
        public const string CpuLoadName = "perf-cpu-load";
        public const string MemoryName = "perf-memory";
        public const string ManagedName = "perf-managed";
        public const string GraphicsMemoryName = "perf-graphics-memory";
        public const string GcAllocName = "perf-gc-alloc";
        public const string DrawCallsName = "perf-draw-calls";
        public const string SetPassName = "perf-set-pass";
        public const string TrianglesName = "perf-triangles";
        public const string ResolutionName = "perf-resolution";
        public const string QualityName = "perf-quality";
        public const string VSyncName = "perf-vsync";

        public const string RootClass = "perf-overlay";
        public const string LineClass = "perf-overlay__line";

        /// <summary>A frame figure over the 60 fps budget: amber (`gold`).</summary>
        public const string WarnClass = "perf-overlay__line--warn";

        /// <summary>A frame figure over the 30 fps budget: red (`invalid`).</summary>
        public const string BadClass = "perf-overlay__line--bad";

        /// <summary>The 60 fps frame budget (ms): slower frames are amber.</summary>
        public const double WarnFrameMs = 1000.0 / 60.0;

        /// <summary>The 30 fps frame time (ms): slower frames are red.</summary>
        public const double BadFrameMs = 1000.0 / 30.0;

        /// <summary>Every figure's label, top to bottom.</summary>
        public static readonly string[] FigureNames =
        {
            FpsName, FrameAverageName, FrameWorstName, MainThreadName, RenderThreadName, GpuName, CpuLoadName, MemoryName,
            ManagedName, GraphicsMemoryName, GcAllocName, DrawCallsName, SetPassName, TrianglesName, ResolutionName,
            QualityName, VSyncName,
        };

        /// <summary>The overlay's background: black at 65 % (design §2).</summary>
        public static readonly Color Background = new(0f, 0f, 0f, 0.65f);

        /// <summary>The gap between the HUD top bar and the overlay (px).</summary>
        public const float TopGap = 8f;

        /// <summary>The overlay's distance from the safe area's left edge (px), as the debug stack's from the right.</summary>
        public const float LeftInset = 24f;

        /// <summary>How often the figures refresh while the overlay is shown (ms): at least twice a second.</summary>
        public const long RefreshMs = 250;

        /// <summary>Shown for a figure the platform does not report.</summary>
        public const string NotAvailable = "n/a";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly IVisualElementScheduledItem _refresh;
        private readonly VisualElement _host;
        private readonly VisualElement _topBar;
        private readonly Label[] _labels;
        private bool _visible;

        private PerformanceOverlay(VisualElement host, VisualElement topBar)
        {
            _host = host;
            _topBar = topBar;
            Root = new VisualElement { name = RootName, pickingMode = PickingMode.Ignore };
            Root.AddToClassList(RootClass);
            Root.style.position = Position.Absolute;
            Root.style.left = LeftInset;
            Root.style.top = LeftInset;
            Root.style.backgroundColor = Background;
            Root.style.minWidth = 240;
            Root.style.paddingLeft = 8;
            Root.style.paddingRight = 8;
            Root.style.paddingTop = 6;
            Root.style.paddingBottom = 6;
            Root.style.display = DisplayStyle.None; // hidden until the camera read-out opens

            _labels = new Label[FigureNames.Length];
            for (var i = 0; i < FigureNames.Length; i++)
            {
                var label = new Label { name = FigureNames[i], pickingMode = PickingMode.Ignore };
                label.AddToClassList("caption");
                label.AddToClassList(LineClass);
                Root.Add(label);
                _labels[i] = label;
            }

            host.Add(Root);
            if (topBar != null)
            {
                topBar.RegisterCallback<GeometryChangedEvent>(_ => Place());
            }

            host.RegisterCallback<GeometryChangedEvent>(_ => Place());

            _refresh = Root.schedule.Execute(() =>
            {
                TimedRefreshes++;
                Refresh();
            }).Every(RefreshMs);
            _refresh.Pause(); // nothing refreshes while hidden
        }

        public VisualElement Root { get; }

        /// <summary>What the overlay measures with.</summary>
        public PerformanceSampler Sampler { get; } = new();

        /// <summary>How many times a label's text was written (a refresh writes only what changed).</summary>
        public int LabelWrites { get; private set; }

        /// <summary>How many timed refreshes ran (paused while hidden).</summary>
        public int TimedRefreshes { get; private set; }

        /// <summary>
        /// Whether the overlay is shown and measuring. Showing it starts the sampler and the timed refresh; hiding it
        /// stops both, so nothing is measured or written while hidden. Hidden on creation.
        /// </summary>
        public bool IsVisible
        {
            get => _visible;
            set
            {
                if (_visible == value)
                {
                    return;
                }

                _visible = value;
                if (value)
                {
                    Sampler.Start();
                    Root.style.display = DisplayStyle.Flex;
                    _refresh.Resume();
                    Refresh();
                }
                else
                {
                    _refresh.Pause();
                    Sampler.Stop();
                    Root.style.display = DisplayStyle.None;
                }
            }
        }

        /// <summary>Records one frame's unscaled time while visible (call every frame; allocates nothing).</summary>
        public void Tick(float unscaledDeltaTime)
        {
            if (_visible)
            {
                Sampler.RecordFrame(unscaledDeltaTime);
            }
        }

        /// <summary>Hides the overlay and disposes the sampler's recorders.</summary>
        public void Dispose() => IsVisible = false;

        /// <summary>Adds the overlay to the safe area, below the HUD's top bar.</summary>
        public static PerformanceOverlay Attach(VisualElement host, VisualElement topBar) => new PerformanceOverlay(host, topBar);

        /// <summary>The label of a figure by its name (one of <see cref="FigureNames"/>).</summary>
        public Label Figure(string name) => Root.Q<Label>(name);

        /// <summary>Reads the sampler and writes the figures (also runs every <see cref="RefreshMs"/> while visible).</summary>
        public void Refresh()
        {
            if (IsVisible)
            {
                Apply(Sampler.Sample());
            }
        }

        /// <summary>Writes a sample's figures; a label is written only when its text changes.</summary>
        public void Apply(in PerformanceSample sample)
        {
            Set(0, "Frame rate " + Number(sample.Fps, "F1", "fps"));
            Set(1, "Frame avg " + Milliseconds(sample.AverageFrameMs));
            Set(2, "Frame worst " + Milliseconds(sample.WorstFrameMs));
            Set(3, "Main thread " + Milliseconds(sample.MainThreadMs));
            Set(4, "Render thread " + Milliseconds(sample.RenderThreadMs));
            Set(5, "GPU " + Milliseconds(sample.GpuMs));
            Set(6, "CPU load " + Number(sample.CpuLoadPercent, "F0", "%"));
            Set(7, "Memory " + Megabytes(sample.SystemUsedBytes));
            Set(8, "Managed heap " + Megabytes(sample.GcUsedBytes) + " used · " + Megabytes(sample.GcReservedBytes) + " reserved");
            Set(9, "Graphics memory " + Megabytes(sample.GfxUsedBytes));
            Set(10, "GC alloc " + (PerformanceSample.Has(sample.GcAllocatedInFrameBytes)
                ? (sample.GcAllocatedInFrameBytes / 1024.0).ToString("F1", Invariant) + " KB/frame"
                : NotAvailable));
            Set(11, "Draw calls " + Count(sample.DrawCalls) + " · batches " + Count(sample.Batches));
            Set(12, "Set-pass calls " + Count(sample.SetPassCalls));
            Set(13, "Triangles " + Count(sample.Triangles));
            Set(14, string.Format(Invariant, "Resolution {0}×{1}", sample.ScreenWidth, sample.ScreenHeight));
            Set(15, "Quality " + (string.IsNullOrEmpty(sample.QualityName) ? NotAvailable : sample.QualityName));
            Set(16, VSyncText(sample.VSyncCount, sample.TargetFrameRate));

            var average = SeverityOf(sample.AverageFrameMs);
            Tint(_labels[0], average);
            Tint(_labels[1], average);
            Tint(_labels[2], SeverityOf(sample.WorstFrameMs));
        }

        /// <summary>
        /// How far a frame time is over budget (design §5): above 16.7 ms amber, above 33.3 ms red. Frame times come from
        /// single-precision deltas (1f / 30f is 33.333335 ms), so a time within <see cref="BudgetToleranceMs"/> of a budget
        /// counts as on it: a steady 30 fps is amber, a steady 60 fps normal.
        /// </summary>
        public static FrameSeverity SeverityOf(double frameMs)
        {
            if (!PerformanceSample.Has(frameMs) || frameMs <= WarnFrameMs + BudgetToleranceMs)
            {
                return FrameSeverity.Normal;
            }

            return frameMs > BadFrameMs + BudgetToleranceMs ? FrameSeverity.Bad : FrameSeverity.Warn;
        }

        /// <summary>How far (ms) above a budget a frame time may lie and still count as on it (float rounding).</summary>
        public const double BudgetToleranceMs = 0.001;

        private static void Tint(Label label, FrameSeverity severity)
        {
            label.EnableInClassList(WarnClass, severity == FrameSeverity.Warn);
            label.EnableInClassList(BadClass, severity == FrameSeverity.Bad);
        }

        /// <summary>"12.3 ms", or "n/a".</summary>
        public static string Milliseconds(double ms) => Number(ms, "F1", "ms");

        /// <summary>"812 MB" from bytes, or "n/a".</summary>
        public static string Megabytes(double bytes) =>
            PerformanceSample.Has(bytes) ? (bytes / (1024.0 * 1024.0)).ToString("F0", Invariant) + " MB" : NotAvailable;

        /// <summary>"1,234" or "n/a".</summary>
        public static string Count(double value) => PerformanceSample.Has(value) ? value.ToString("N0", Invariant) : NotAvailable;

        /// <summary>"VSync off · target default", "VSync every frame · target 60 fps", "VSync every 2nd frame · …".</summary>
        public static string VSyncText(int vSyncCount, int targetFrameRate)
        {
            var vSync = vSyncCount <= 0 ? "off"
                : vSyncCount == 1 ? "every frame"
                : vSyncCount == 2 ? "every 2nd frame"
                : string.Format(Invariant, "every {0}th frame", vSyncCount);

            var target = targetFrameRate <= 0 ? "default" : targetFrameRate.ToString(Invariant) + " fps";
            return "VSync " + vSync + " · target " + target;
        }

        private static string Number(double value, string format, string unit) =>
            PerformanceSample.Has(value) ? value.ToString(format, Invariant) + " " + unit : NotAvailable;

        private void Set(int index, string text)
        {
            var label = _labels[index];
            if (label.text != text)
            {
                label.text = text;
                LabelWrites++;
            }
        }

        /// <summary>Puts the overlay just below the HUD top bar.</summary>
        private void Place()
        {
            if (_topBar == null)
            {
                return;
            }

            var bar = _topBar.worldBound;
            var host = _host.worldBound;
            if (float.IsNaN(bar.yMax) || float.IsNaN(host.yMin))
            {
                return;
            }

            Root.style.top = Mathf.Max(0f, bar.yMax - host.yMin) + TopGap;
        }
    }
}
#endif
