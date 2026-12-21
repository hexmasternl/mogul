using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Terrain;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Batch-mode stand-in for profiling the catalogue maps on the reference laptop (game-play-map-selection 3.4): for every
    /// catalogue map it loads the map with <see cref="BaseMapLoader"/> as a game does (cold once, then warm), counts what
    /// the start view has to draw (trees, rocks, small cover, terrain samples, backdrop triangles, trees visible per LOD
    /// from the start view), times a 1920 × 1080 render of the start view's terrain tiles and backdrop on this machine (CPU
    /// and GPU together, the GPU waited for by a read-back; trees are counted, not timed, see RenderStartView) and sums the committed files' size. Run with
    /// <c>-executeMethod Mogul.Editor.Maps.MapMeasurements.MeasureFromCommandLine</c> (without -nographics for the
    /// render). It writes <c>Builds/TestResults/map-measurements.txt</c>. It is no substitute for the reference
    /// laptop's GPU time: the dev machine's GPU is much faster.
    /// </summary>
    public static class MapMeasurements
    {
        public const string OutputPath = "Builds/TestResults/map-measurements.txt";
        private const int Loads = 3;
        private const int Renders = 20;

        public static void MeasureFromCommandLine()
        {
            var catalogue = BaseMapGeneratorWindow.LoadCatalogue();
            var report = new StringBuilder();
            report.AppendLine($"Map measurements ({SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.processorType})");
            report.AppendLine("map | cold load s | warm load s | trees | rocks | small cover | terrain samples | backdrop tris | trees drawn at start view (per LOD) | terrain + backdrop render ms (1080p, this machine) | files MB");
            // Two passes: render timings first with no instanced tree draws queued at all (in batch mode the queue is
            // never emptied, so a single submit would slow every later render), then the counts, which submit the trees.
            // The base map comes once more at the end: a render time that only grows with the order is the editor.
            var order = catalogue.Maps.Append(catalogue.Default).ToList();
            var renders = order.Select(e => Measure(e, false)).ToList();
            for (var i = 0; i < order.Count; i++)
            {
                report.AppendLine(Measure(order[i], true).Replace("{render}", renders[i]));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllText(OutputPath, report.ToString());
            Debug.Log("[MapMeasure]\n" + report);
        }

        /// <summary>With <paramref name="count"/>: the report row (render time left as "{render}"); without: the render time only.</summary>
        private static string Measure(MapEntry entry, bool count)
        {
            var loads = new List<float>();
            BaseMapLoader loader = null;
            GameObject go = null;
            for (var i = 0; i < Loads; i++)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }

                go = new GameObject("Map measurement " + entry.Id);
                loader = go.AddComponent<BaseMapLoader>();
                loader.Entry = entry;
                loader.Load();
                loads.Add(loader.LoadSeconds);
            }

            try
            {
                var terrainSamples = loader.Terrains.Sum(t => (long)t.terrainData.heightmapResolution * t.terrainData.heightmapResolution);
                var backdropTriangles = entry.Map.Backdrop != null ? entry.Map.Backdrop.triangles.Length / 3 : 0;
                var smallCover = entry.Map.LoadSmallCover().Count;
                var (perLod, renderMs) = RenderStartView(entry, loader, count);
                if (!count)
                {
                    return renderMs;
                }

                var folder = BaseMapWriter.FolderOf(entry.Settings);
                var bytes = Directory.GetFiles(folder).Where(f => !f.EndsWith(".meta")).Sum(f => new FileInfo(f).Length);
                var warm = loads.Skip(1).Average();
                return $"{entry.Id} | {loads[0]:0.00} | {warm:0.00} | {loader.CoverTreeCount} | {loader.CoverRockCount} | {smallCover} | {terrainSamples} | {backdropTriangles} | "
                       + $"{perLod} | {{render}} | {bytes / 1048576.0:0.0}";
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Trees visible per LOD from the start view, and the median 1080p render time of its terrain and backdrop (or "n/a" without a GPU).</summary>
        private static (string PerLod, string RenderMs) RenderStartView(MapEntry entry, BaseMapLoader loader, bool count)
        {
            var cameraObject = new GameObject("Measurement camera");
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = 50f;
                camera.nearClipPlane = 0.5f;
                camera.farClipPlane = 12000f;
                var view = entry.StartView;
                var profile = entry.Profile;
                var focus = new Vector3(view.Focus.x, profile.ToWorldY(loader.Heights.AltitudeAt(view.Focus.x, view.Focus.y)), view.Focus.y);
                var rotation = Quaternion.Euler(view.Pitch, view.Heading, 0f);
                camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * view.Distance, rotation);
                SnowGlobals.SetMask(entry.Map.SnowMask, MapAltitude.MapSize);
                if (count)
                {
                    loader.Trees.Submit(camera);
                    return (string.Join("/", loader.Trees.VisiblePerLod), null);
                }

                var perLod = "";
                foreach (var terrain in loader.Terrains)
                {
                    terrain.drawTreesAndFoliage = false;
                }
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    return (perLod, "n/a");
                }

                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var read = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                var times = new List<double>();
                try
                {
                    camera.targetTexture = rt;
                    camera.aspect = 1920f / 1080f;
                    for (var i = 0; i < Renders + 10; i++)
                    {
                        var watch = Stopwatch.StartNew();
                        camera.Render();
                        RenderTexture.active = rt;
                        read.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // waits for the GPU
                        read.Apply();
                        if (i >= 10)
                        {
                            times.Add(watch.Elapsed.TotalMilliseconds);
                        }
                    }
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(read);
                }

                times.Sort();
                return (perLod, $"{times[times.Count / 2]:0.0}");
            }
            finally
            {
                SnowGlobals.Clear();
                Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
