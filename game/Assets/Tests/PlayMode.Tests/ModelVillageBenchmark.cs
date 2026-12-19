#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The reusable frame-cost harness of game-art-detail-foundation design D8 (generalised from the night-light
    /// village of game-play-building-night-lights 5.2): lays out a village of copies of a model (200 by default, 20
    /// per row) under the daylight and night-light presenters, and for each game time renders one frame and records
    /// real-time lights, draw calls, batches, set-pass calls, the CPU time of the render (median of several renders),
    /// the GPU-synced time of the render (median; the render plus a one-pixel read-back that waits for the GPU,
    /// after the queue was drained the same way: GPU recorders report nothing in batch mode) and warm-light
    /// pixels. Under the SRP batcher the batches counter reads 0; draw calls and set-pass calls are the numbers to
    /// compare. It writes the numbers to Builds/TestResults/&lt;name&gt;-village.txt and the pictures to Builds/Review/&lt;name&gt;/.
    /// Every model conversion reuses it with its own prefab. Needs a graphics device.
    /// </summary>
    public sealed class ModelVillageBenchmark : IDisposable
    {
        public readonly struct Sample
        {
            public Sample(string label, float sunDeg, int lights, long drawCalls, long batches, long setPass, double cpuMs, double gpuMs, float warmth)
            {
                Label = label;
                SunDeg = sunDeg;
                Lights = lights;
                DrawCalls = drawCalls;
                Batches = batches;
                SetPass = setPass;
                CpuMs = cpuMs;
                GpuMs = gpuMs;
                Warmth = warmth;
            }

            public string Label { get; }
            public float SunDeg { get; }
            public int Lights { get; }
            public long DrawCalls { get; }
            public long Batches { get; }
            public long SetPass { get; }
            public double CpuMs { get; }

            /// <summary>Render plus a one-pixel read-back after a drained GPU queue: CPU and GPU time of the frame.</summary>
            public double GpuMs { get; }

            /// <summary>Lit-window gold pixels (r &gt; 200, g &gt; 140, b &lt; 120).</summary>
            public float Warmth { get; }

            public string Row => $"{Label}\t{SunDeg:0.0}\t{Lights}\t{DrawCalls}\t{Batches}\t{SetPass}\t{CpuMs:0.00}\t{GpuMs:0.00}\t{Warmth:0}";
        }

        public const string Header = "time\tsun deg\tlights\tdraw calls\tbatches\tset-pass\tcpu render ms\tgpu-synced ms\tlit pixels";

        private readonly List<Object> _owned = new List<Object>();
        private readonly AmbientMode _mode;
        private readonly Color _sky, _equator, _ground, _fog;
        private ProfilerRecorder _drawCalls, _batches, _setPass;
        private Texture2D _pixel;

        /// <param name="name">The file stem: Builds/TestResults/&lt;name&gt;-village.txt and Builds/Review/&lt;name&gt;/.</param>
        public ModelVillageBenchmark(string name)
        {
            Name = name;
            _mode = RenderSettings.ambientMode;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fogColor;
        }

        public string Name { get; }
        public int Count { get; set; } = 200;
        public int PerRow { get; set; } = 20;
        public Vector2 Spacing { get; set; } = new Vector2(32f, 36f);
        public Vector2Int Resolution { get; set; } = new Vector2Int(1280, 720);

        /// <summary>Renders timed per sample; the median is reported.</summary>
        public int TimedRenders { get; set; } = 9;

        public DaylightPresenter Daylight { get; private set; }
        public NightLightPresenter Nights { get; private set; }
        public Camera Camera { get; private set; }
        public List<GameObject> Instances { get; } = new List<GameObject>();
        public List<Sample> Samples { get; } = new List<Sample>();

        /// <summary>Called before every render of Measure: scenes drawn with Graphics.RenderMeshInstanced submit their
        /// draws here, since the camera is rendered by hand (game-art-detail-infrastructure 1.2).</summary>
        public Action BeforeRender { get; set; }

        public static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        public string ReportPath => Path.Combine(RepositoryRoot, "Builds", "TestResults", $"{Name}-village.txt");
        public string ReviewFolder => Path.Combine(RepositoryRoot, "Builds", "Review", Name);

        public static void RequireGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Inconclusive("No graphics device (-nographics): nothing is rendered.");
            }
        }

        /// <summary>Copies of <paramref name="prefab"/>, each with the given light class and its own building seed.</summary>
        public static Func<int, Vector3, GameObject> PrefabVillage(GameObject prefab, NightLightClass lightClass, int family) =>
            (i, at) =>
            {
                var go = Object.Instantiate(prefab, at, Quaternion.identity);
                NightLightRenderers.Apply(go, NightLightRenderers.ValueOf(lightClass, family, i));
                return go;
            };

        /// <summary>The sun with the daylight and night-light presenters, the village and the camera.</summary>
        public void Setup(Func<int, Vector3, GameObject> spawn)
        {
            var sunObject = Own(new GameObject($"{Name} village sun"));
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            Daylight = sunObject.AddComponent<DaylightPresenter>();
            Daylight.Sun = sun;
            Nights = sunObject.AddComponent<NightLightPresenter>();
            Nights.Daylight = Daylight;
#if UNITY_EDITOR
            // The game's settings, with the interior sheet (game-art-detail-night-look 5.3).
            Nights.Settings = UnityEditor.AssetDatabase.LoadAssetAtPath<NightLightSettings>(NightLightSettings.AssetPath);
#endif

            for (var i = 0; i < Count; i++)
            {
                Instances.Add(Own(spawn(i, new Vector3(i % PerRow * Spacing.x, 0f, i / PerRow * Spacing.y))));
            }

            var camObject = Own(new GameObject($"{Name} village camera"));
            Camera = camObject.AddComponent<Camera>();
            Camera.fieldOfView = 40f;
            Camera.farClipPlane = 3000f;
            Camera.transform.SetPositionAndRotation(new Vector3(PerRow * Spacing.x * 0.46875f, 140f, -120f), Quaternion.Euler(35f, 0f, 0f));
            var rt = Own(new RenderTexture(Resolution.x, Resolution.y, 24, RenderTextureFormat.ARGB32));
            Camera.targetTexture = rt;
            Camera.enabled = false;

            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _pixel = Own(new Texture2D(1, 1, TextureFormat.RGBA32, false));
        }

        public T Own<T>(T o) where T : Object
        {
            _owned.Add(o);
            return o;
        }

        /// <summary>Pins the game time, lets the presenters settle, renders and records one sample.</summary>
        public IEnumerator Measure(string label, double gameSeconds, bool savePicture = true)
        {
            Daylight.PinnedGameSeconds = gameSeconds;
            for (var f = 0; f < 4; f++)
            {
                yield return null;
            }

            BeforeRender?.Invoke();

            Camera.Render();
            yield return null; // the frame that drew the village ends: the render counters hold its numbers
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
            var calls = _drawCalls.LastValue;
            var batches = _batches.LastValue;
            var setPass = _setPass.LastValue;

            var cpu = new List<double>();
            var gpu = new List<double>();
            for (var r = 0; r < TimedRenders; r++)
            {
                var watch = Stopwatch.StartNew();
                BeforeRender?.Invoke();
                Camera.Render();
                watch.Stop();
                cpu.Add(watch.Elapsed.TotalMilliseconds);
                yield return null;
                ReadPixel(); // drain the GPU queue
                watch.Restart();
                BeforeRender?.Invoke();
                Camera.Render();
                ReadPixel(); // waits until the GPU finished this render
                watch.Stop();
                gpu.Add(watch.Elapsed.TotalMilliseconds);
                yield return null;
            }

            BeforeRender?.Invoke();

            Camera.Render();
            var rt = Camera.targetTexture;
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = previous;
            var warmth = read.GetPixels32().Count(c => c.r > 200 && c.g > 140 && c.b < 120);
            if (savePicture)
            {
                Directory.CreateDirectory(ReviewFolder);
                File.WriteAllBytes(Path.Combine(ReviewFolder, $"{Name}-{label}.png"), read.EncodeToPNG());
            }

            Object.Destroy(read);
            var sunDeg = (float)Simulation.Time.SunPosition.At(gameSeconds).ElevationDeg;
            Samples.Add(new Sample(label, sunDeg, lights, calls, batches, setPass, Median(cpu), Median(gpu), warmth));
        }

        private void ReadPixel()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = Camera.targetTexture;
            _pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = previous;
        }

        private static double Median(List<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? double.NaN : sorted[sorted.Count / 2];
        }

        public Sample this[string label] => Samples.Last(s => s.Label == label);

        /// <summary>Writes the samples (and any extra lines) to <see cref="ReportPath"/> and the log; returns the text.</summary>
        public string WriteReport(string title, params string[] extra)
        {
            var text = new StringBuilder();
            text.AppendLine(title);
            text.AppendLine($"{Count} copies, {Resolution.x} x {Resolution.y}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}");
            text.AppendLine(Header);
            foreach (var s in Samples)
            {
                text.AppendLine(s.Row);
            }

            foreach (var line in extra)
            {
                text.AppendLine(line);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, text.ToString());
            Debug.Log($"[Village] {Name}\n{text}");
            return text.ToString();
        }

        public void Dispose()
        {
            _drawCalls.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            foreach (var o in _owned)
            {
                if (o != null)
                {
                    Object.Destroy(o);
                }
            }

            _owned.Clear();
            Instances.Clear();
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.fogColor = _fog;
        }
    }
}
#endif
