#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;

namespace Mogul.UI.Game
{
    /// <summary>
    /// One reading of the performance overlay (game-ui-performance-overlay design §3). A figure the platform does not
    /// report is <see cref="double.NaN"/>; <see cref="Has"/> tells whether a figure is available.
    /// </summary>
    public struct PerformanceSample
    {
        /// <summary>Frames per second over the last second.</summary>
        public double Fps;

        /// <summary>Average frame time over the last second (ms).</summary>
        public double AverageFrameMs;

        /// <summary>Worst frame time over the last second (ms).</summary>
        public double WorstFrameMs;

        /// <summary>CPU main thread time (ms), from the frame timings.</summary>
        public double MainThreadMs;

        /// <summary>CPU render thread time (ms), from the frame timings.</summary>
        public double RenderThreadMs;

        /// <summary>GPU frame time (ms); not reported by every graphics API.</summary>
        public double GpuMs;

        /// <summary>The game process's CPU use as a share of all cores (%).</summary>
        public double CpuLoadPercent;

        /// <summary>Total memory the game uses (bytes).</summary>
        public double SystemUsedBytes;

        /// <summary>Managed heap in use (bytes).</summary>
        public double GcUsedBytes;

        /// <summary>Managed heap reserved (bytes).</summary>
        public double GcReservedBytes;

        /// <summary>Graphics memory (bytes).</summary>
        public double GfxUsedBytes;

        /// <summary>Managed memory allocated in the last frame (bytes).</summary>
        public double GcAllocatedInFrameBytes;

        public double DrawCalls;
        public double Batches;
        public double SetPassCalls;
        public double Triangles;

        public int ScreenWidth;
        public int ScreenHeight;
        public string QualityName;
        public int VSyncCount;
        public int TargetFrameRate;

        /// <summary>Whether a figure is available (not "n/a").</summary>
        public static bool Has(double value) => !double.IsNaN(value);

        /// <summary>A sample with every measured figure unavailable.</summary>
        public static PerformanceSample Unavailable => new()
        {
            Fps = double.NaN,
            AverageFrameMs = double.NaN,
            WorstFrameMs = double.NaN,
            MainThreadMs = double.NaN,
            RenderThreadMs = double.NaN,
            GpuMs = double.NaN,
            CpuLoadPercent = double.NaN,
            SystemUsedBytes = double.NaN,
            GcUsedBytes = double.NaN,
            GcReservedBytes = double.NaN,
            GfxUsedBytes = double.NaN,
            GcAllocatedInFrameBytes = double.NaN,
            DrawCalls = double.NaN,
            Batches = double.NaN,
            SetPassCalls = double.NaN,
            Triangles = double.NaN,
            QualityName = string.Empty,
        };
    }

    /// <summary>
    /// A preallocated ring buffer of unscaled frame times; the statistics cover the newest frames that fit in the
    /// window (one second), so adding a frame allocates nothing.
    /// </summary>
    public sealed class FrameTimeWindow
    {
        private readonly float[] _seconds;
        private readonly float _windowSeconds;
        private int _next;
        private int _count;

        public FrameTimeWindow(int capacity, float windowSeconds)
        {
            _seconds = new float[capacity];
            _windowSeconds = windowSeconds;
        }

        /// <summary>How many frame times the buffer holds (at most its capacity).</summary>
        public int Count => _count;

        public void Clear()
        {
            _next = 0;
            _count = 0;
        }

        public void Add(float seconds)
        {
            if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                return;
            }

            _seconds[_next] = seconds;
            _next = (_next + 1) % _seconds.Length;
            if (_count < _seconds.Length)
            {
                _count++;
            }
        }

        /// <summary>Frames per second, average and worst frame time (ms) of the newest frames within the window; NaN when empty.</summary>
        public void Measure(out double fps, out double averageMs, out double worstMs)
        {
            var frames = 0;
            var sum = 0.0;
            var worst = 0.0;
            for (var i = 0; i < _count; i++)
            {
                var index = (_next - 1 - i + _seconds.Length) % _seconds.Length;
                var seconds = (double)_seconds[index];
                if (frames > 0 && sum + seconds > _windowSeconds)
                {
                    break; // only the last second; the newest frame always counts
                }

                frames++;
                sum += seconds;
                if (seconds > worst)
                {
                    worst = seconds;
                }
            }

            if (frames == 0)
            {
                fps = averageMs = worstMs = double.NaN;
                return;
            }

            fps = frames / sum;
            averageMs = sum / frames * 1000.0;
            worstMs = worst * 1000.0;
        }
    }

    /// <summary>
    /// Measures what the performance overlay shows (game-ui-performance-overlay design §3): frame times from a
    /// one-second ring buffer, thread and GPU times from <see cref="FrameTimingManager"/>, the process's CPU load from
    /// its processor time, and memory and rendering counters from <see cref="ProfilerRecorder"/>s. The recorders run
    /// only between <see cref="Start"/> and <see cref="Stop"/>; <see cref="RecordFrame"/> allocates nothing.
    /// Compiled only into the editor and development builds.
    /// </summary>
    public sealed class PerformanceSampler : IDisposable
    {
        /// <summary>Frame times kept (enough for one second at over 1000 fps).</summary>
        public const int FrameCapacity = 1024;

        /// <summary>The window the frame figures cover (s).</summary>
        public const float WindowSeconds = 1f;

        private const int SystemUsed = 0;
        private const int GcUsed = 1;
        private const int GcReserved = 2;
        private const int GfxUsed = 3;
        private const int GcAllocated = 4;
        private const int DrawCallsIndex = 5;
        private const int BatchesIndex = 6;
        private const int SetPassIndex = 7;
        private const int TrianglesIndex = 8;

        private static readonly (ProfilerCategory Category, string Name)[] Counters =
        {
            (ProfilerCategory.Memory, "System Used Memory"),
            (ProfilerCategory.Memory, "GC Used Memory"),
            (ProfilerCategory.Memory, "GC Reserved Memory"),
            (ProfilerCategory.Memory, "Gfx Used Memory"),
            (ProfilerCategory.Memory, "GC Allocated In Frame"),
            (ProfilerCategory.Render, "Draw Calls Count"),
            (ProfilerCategory.Render, "Batches Count"),
            (ProfilerCategory.Render, "SetPass Calls Count"),
            (ProfilerCategory.Render, "Triangles Count"),
        };

        private readonly FrameTimeWindow _frames = new(FrameCapacity, WindowSeconds);
        private readonly FrameTiming[] _timings = new FrameTiming[16];
        private readonly ProfilerRecorder[] _recorders = new ProfilerRecorder[Counters.Length];
        private Process _process;
        private double _lastProcessorSeconds;
        private long _lastWallTicks;
        private bool _hasCpuBaseline;

        /// <summary>Whether the sampler is measuring.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>The frame times of the last second.</summary>
        public FrameTimeWindow Frames => _frames;

        /// <summary>How many profiler recorders are running (none while stopped).</summary>
        public int RecordersRunning
        {
            get
            {
                var running = 0;
                for (var i = 0; i < _recorders.Length; i++)
                {
                    if (_recorders[i].Valid && _recorders[i].IsRunning)
                    {
                        running++;
                    }
                }

                return running;
            }
        }

        /// <summary>The game's CPU load (% of all cores) from the process's processor time over the wall-clock time; NaN when unknown.</summary>
        public static double CpuLoadPercent(double processorSeconds, double wallSeconds, int cores)
        {
            if (!(wallSeconds > 0.0) || cores <= 0 || double.IsNaN(processorSeconds) || processorSeconds < 0.0)
            {
                return double.NaN;
            }

            return Math.Min(100.0, processorSeconds / wallSeconds / cores * 100.0);
        }

        /// <summary>Starts the profiler recorders and the CPU baseline, and clears the frame times.</summary>
        public void Start()
        {
            if (IsRunning)
            {
                return;
            }

            for (var i = 0; i < Counters.Length; i++)
            {
                _recorders[i] = ProfilerRecorder.StartNew(Counters[i].Category, Counters[i].Name);
            }

            _frames.Clear();
            _hasCpuBaseline = false;
            try
            {
                _process = Process.GetCurrentProcess();
            }
            catch (Exception)
            {
                _process = null; // no process information on this platform: CPU load shows n/a
            }

            SampleCpu();
            IsRunning = true;
        }

        /// <summary>Disposes the profiler recorders: nothing is measured until <see cref="Start"/>.</summary>
        public void Stop()
        {
            for (var i = 0; i < _recorders.Length; i++)
            {
                if (_recorders[i].Valid)
                {
                    _recorders[i].Dispose();
                }

                _recorders[i] = default;
            }

            _process?.Dispose();
            _process = null;
            _hasCpuBaseline = false;
            IsRunning = false;
        }

        public void Dispose() => Stop();

        /// <summary>Adds one frame's unscaled time and captures the frame timings; does nothing while stopped.</summary>
        public void RecordFrame(float unscaledDeltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            _frames.Add(unscaledDeltaTime);
            FrameTimingManager.CaptureFrameTimings();
        }

        /// <summary>Reads every figure now (call at refresh rate, not every frame).</summary>
        public PerformanceSample Sample()
        {
            var sample = PerformanceSample.Unavailable;
            _frames.Measure(out sample.Fps, out sample.AverageFrameMs, out sample.WorstFrameMs);
            ReadFrameTimings(ref sample);
            sample.CpuLoadPercent = SampleCpu();
            sample.SystemUsedBytes = Read(SystemUsed);
            sample.GcUsedBytes = Read(GcUsed);
            sample.GcReservedBytes = Read(GcReserved);
            sample.GfxUsedBytes = Read(GfxUsed);
            sample.GcAllocatedInFrameBytes = Read(GcAllocated);
            sample.DrawCalls = Read(DrawCallsIndex);
            sample.Batches = Read(BatchesIndex);
            sample.SetPassCalls = Read(SetPassIndex);
            sample.Triangles = Read(TrianglesIndex);
            sample.ScreenWidth = Screen.width;
            sample.ScreenHeight = Screen.height;
            var names = QualitySettings.names;
            var level = QualitySettings.GetQualityLevel();
            sample.QualityName = level >= 0 && level < names.Length ? names[level] : string.Empty;
            sample.VSyncCount = QualitySettings.vSyncCount;
            sample.TargetFrameRate = Application.targetFrameRate;
            return sample;
        }

        private double Read(int index)
        {
            var recorder = _recorders[index];
            return recorder.Valid && recorder.IsRunning ? recorder.LastValue : double.NaN;
        }

        private void ReadFrameTimings(ref PerformanceSample sample)
        {
            if (!FrameTimingManager.IsFeatureEnabled())
            {
                return;
            }

            var count = (int)FrameTimingManager.GetLatestTimings((uint)_timings.Length, _timings);
            if (count <= 0)
            {
                return;
            }

            double main = 0.0, render = 0.0, gpu = 0.0;
            for (var i = 0; i < count; i++)
            {
                main += _timings[i].cpuMainThreadFrameTime;
                render += _timings[i].cpuRenderThreadFrameTime;
                gpu += _timings[i].gpuFrameTime;
            }

            // A zero time means the platform does not report it.
            sample.MainThreadMs = main > 0.0 ? main / count : double.NaN;
            sample.RenderThreadMs = render > 0.0 ? render / count : double.NaN;
            sample.GpuMs = gpu > 0.0 ? gpu / count : double.NaN;
        }

        /// <summary>The CPU load since the previous call (NaN on the first call or when the platform does not tell).</summary>
        private double SampleCpu()
        {
            if (_process == null)
            {
                return double.NaN;
            }

            double processorSeconds;
            try
            {
                _process.Refresh();
                processorSeconds = _process.TotalProcessorTime.TotalSeconds;
            }
            catch (Exception)
            {
                return double.NaN;
            }

            var wallTicks = Stopwatch.GetTimestamp();
            var load = double.NaN;
            if (_hasCpuBaseline)
            {
                load = CpuLoadPercent(processorSeconds - _lastProcessorSeconds, (wallTicks - _lastWallTicks) / (double)Stopwatch.Frequency,
                    Environment.ProcessorCount);
            }

            _lastProcessorSeconds = processorSeconds;
            _lastWallTicks = wallTicks;
            _hasCpuBaseline = true;
            return load;
        }
    }
}
#endif
