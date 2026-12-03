using System.Diagnostics;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Mogul ▸ Generate base terrain (design §2): runs the generator on the committed settings, shows a
    /// preview and the audit report, and writes the assets. Writing a map that fails the audit needs an
    /// explicit override. Also runnable in batch mode through <see cref="GenerateFromCommandLine"/>.
    /// </summary>
    public sealed class BaseMapGeneratorWindow : EditorWindow
    {
        private BaseMapSettingsAsset _settings;
        private float _spacing = 2f;
        private GeneratedMap _map;
        private AuditReport _report;
        private Texture2D _preview;
        private bool _override;
        private Vector2 _scroll;
        private string _timing;

        [MenuItem("Mogul/Generate base terrain")]
        public static void Open() => GetWindow<BaseMapGeneratorWindow>("Base terrain");

        private void OnEnable() => _settings = BaseMapWriter.LoadOrCreateSettings();

        private void OnGUI()
        {
            _settings = (BaseMapSettingsAsset)EditorGUILayout.ObjectField("Settings", _settings, typeof(BaseMapSettingsAsset), false);
            _spacing = EditorGUILayout.Popup("Resolution", _spacing >= 2f && _spacing < 4f ? 0 : 1, new[] { "2 m (final)", "8 m (quick look)" }) == 0 ? 2f : 8f;

            using (new EditorGUI.DisabledScope(_settings == null))
            {
                if (GUILayout.Button("Generate", GUILayout.Height(32)))
                {
                    Generate();
                }
            }

            if (_map == null)
            {
                EditorGUILayout.HelpBox("Generate to see the preview and the audit report.", MessageType.Info);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField(_timing);
            if (_preview != null)
            {
                var rect = GUILayoutUtility.GetAspectRect(1f, GUILayout.MaxWidth(512));
                GUI.DrawTexture(rect, _preview, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.HelpBox(_report.ToString(), _report.Passed ? MessageType.Info : MessageType.Error);
            foreach (var note in _map.Notes)
            {
                EditorGUILayout.LabelField(note, EditorStyles.wordWrappedMiniLabel);
            }

            foreach (var warning in _map.Warnings)
            {
                EditorGUILayout.LabelField(warning, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.EndScrollView();

            var final = math.abs(_map.Heights.Spacing - 2f) < 0.01f;
            if (!_report.Passed)
            {
                _override = EditorGUILayout.ToggleLeft("Write even though the audit failed", _override);
            }

            using (new EditorGUI.DisabledScope(!final || (!_report.Passed && !_override)))
            {
                if (GUILayout.Button(final ? "Write assets" : "Write assets (needs the 2 m resolution)", GUILayout.Height(28)))
                {
                    BaseMapWriter.Write(_map, _report, _settings);
                    Debug.Log("Base map written to " + BaseMapWriter.Folder);
                }
            }
        }

        private void Generate()
        {
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(_settings.Settings));
            settings.Spacing = _spacing;
            var watch = Stopwatch.StartNew();
            try
            {
                _map = BaseMapGenerator.Generate(settings, (label, at) => EditorUtility.DisplayProgressBar("Generating base terrain", label, at));
                EditorUtility.DisplayProgressBar("Generating base terrain", "Auditing", 1f);
                _report = MapAudit.Run(_map);
                _preview = Preview(_map, 512);
                _timing = $"Generated at {_spacing} m in {watch.Elapsed.TotalSeconds:F0} s";
                _override = false;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// Batch mode: generates at 2 m from BaseMapSettings.asset, audits and writes. Exits with 1 when the audit
        /// fails (nothing is written) unless the command line has <c>-forceWrite</c>.
        /// </summary>
        public static void GenerateFromCommandLine()
        {
            var force = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-forceWrite") >= 0;
            var asset = BaseMapWriter.LoadOrCreateSettings();
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
            settings.Spacing = 2f;
            var watch = Stopwatch.StartNew();
            var map = BaseMapGenerator.Generate(settings, (label, at) => Debug.Log($"[BaseMap] {at:P0} {label} ({watch.Elapsed.TotalSeconds:F0} s)"));
            var report = MapAudit.Run(map);
            Debug.Log("[BaseMap] " + report + "\n" + string.Join("\n", map.Notes) + "\n" + string.Join("\n", map.Warnings));
            Debug.Log($"[BaseMap] {map.Trees.Count} trees, {map.Rocks.Count} rocks, {map.Shacks.Count} shacks, generated in {watch.Elapsed.TotalSeconds:F0} s");
            if (!report.Passed && !force)
            {
                Debug.LogError("[BaseMap] The audit failed; nothing was written.");
                EditorApplication.Exit(1);
                return;
            }

            BaseMapWriter.Write(map, report, asset);
            Debug.Log($"[BaseMap] Written in {watch.Elapsed.TotalSeconds:F0} s total");
        }

        /// <summary>A quick shaded relief with trees, rocks, roads and shacks, for the window.</summary>
        public static Texture2D Preview(GeneratedMap map, int pixels)
        {
            var field = map.Heights;
            var texture = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
            var scale = field.WidthMetres / pixels;
            var light = math.normalize(new float3(-1f, 1.4f, -0.6f));
            var colours = new Color[pixels * pixels];
            for (var py = 0; py < pixels; py++)
            {
                for (var px = 0; px < pixels; px++)
                {
                    var x = (px + 0.5f) * scale;
                    var z = (py + 0.5f) * scale;
                    var h = field.AltitudeAt(x, z);
                    var gx = (field.AltitudeAt(x + scale, z) - field.AltitudeAt(x - scale, z)) / (2f * scale);
                    var gz = (field.AltitudeAt(x, z + scale) - field.AltitudeAt(x, z - scale)) / (2f * scale);
                    var n = math.normalize(new float3(-gx, 1f, -gz));
                    var shade = 0.35f + 0.65f * math.saturate(math.dot(n, light));
                    var steep = math.degrees(math.atan(math.length(new float2(gx, gz))));
                    var c = steep > 40f ? new Color(0.45f, 0.43f, 0.42f) : h < MapAltitude.ValleyFloor + 20f ? new Color(0.85f, 0.85f, 0.75f) : Color.white;
                    if (math.frac(h / 100f) < 0.03f)
                    {
                        c *= 0.8f;
                    }

                    colours[py * pixels + px] = c * shade;
                }
            }

            void Dot(float2 p, Color c)
            {
                var x = (int)(p.x / scale);
                var y = (int)(p.y / scale);
                if (x >= 0 && y >= 0 && x < pixels && y < pixels)
                {
                    colours[y * pixels + x] = c;
                }
            }

            foreach (var tree in map.Trees)
            {
                Dot(tree.Position, new Color(0.15f, 0.35f, 0.2f));
            }

            foreach (var rock in map.Rocks)
            {
                Dot(rock.Position, new Color(0.2f, 0.2f, 0.22f));
            }

            foreach (var track in map.Tracks)
            {
                foreach (var p in track.Points)
                {
                    Dot(p, track.Kind == TrackKind.Road ? Color.red : new Color(1f, 0.55f, 0f));
                }
            }

            foreach (var shack in map.Shacks)
            {
                for (var dy = -2; dy <= 2; dy++)
                {
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        Dot(shack.Position + new float2(dx, dy) * scale, Color.magenta);
                    }
                }
            }

            texture.SetPixels(colours);
            texture.Apply();
            return texture;
        }
    }
}
