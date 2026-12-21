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
    /// Mogul ▸ Generate map… (base-terrain design §2, game-play-map-selection 2.4): picks a map of the catalogue, runs the
    /// generator on its committed settings, shows a quick relief and the audit report, and writes the assets into the
    /// map's folder (the folder of its settings asset), then renders its card preview and points its catalogue entry at
    /// the written map. Writing a map that fails the audit needs an explicit override. Also runnable in batch mode:
    /// <see cref="GenerateMapFromCommandLine"/>, <see cref="VerifyMapFromCommandLine"/> and
    /// <see cref="RenderPreviewsFromCommandLine"/> take <c>-mapId &lt;id&gt;</c>.
    /// </summary>
    public sealed class BaseMapGeneratorWindow : EditorWindow
    {
        private MapCatalogue _catalogue;
        private int _selected;
        private BaseMapSettingsAsset _settings;
        private float _spacing = 2f;
        private GeneratedMap _map;
        private AuditReport _report;
        private Texture2D _preview;
        private bool _override;
        private Vector2 _scroll;
        private string _timing;

        [MenuItem("Mogul/Generate map…")]
        public static void Open() => GetWindow<BaseMapGeneratorWindow>("Generate map");

        private void OnEnable() => _catalogue = LoadCatalogue();

        private MapEntry SelectedEntry =>
            _catalogue != null && _selected >= 0 && _selected < _catalogue.Maps.Count ? _catalogue.Maps[_selected] : null;

        private void OnGUI()
        {
            _catalogue = (MapCatalogue)EditorGUILayout.ObjectField("Catalogue", _catalogue, typeof(MapCatalogue), false);
            if (_catalogue == null || _catalogue.Maps.Count == 0)
            {
                EditorGUILayout.HelpBox("No map catalogue (" + MapCatalogue.AssetPath + ").", MessageType.Error);
                return;
            }

            var names = _catalogue.Maps.ConvertAll(m => $"{m.Name} ({m.Id})").ToArray();
            var selected = EditorGUILayout.Popup("Map", _selected, names);
            if (selected != _selected)
            {
                _selected = selected;
                _map = null;
            }

            _settings = SelectedEntry?.Settings;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Settings", _settings, typeof(BaseMapSettingsAsset), false);
                EditorGUILayout.TextField("Folder", _settings != null ? BaseMapWriter.FolderOf(_settings) : "");
            }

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
                    var how = WriteEntry(_catalogue, SelectedEntry, _map, _report, true);
                    Debug.Log($"Map '{SelectedEntry.Id}' written to {BaseMapWriter.FolderOf(_settings)}; preview {how}");
                }
            }

            using (new EditorGUI.DisabledScope(SelectedEntry?.Map == null))
            {
                if (GUILayout.Button("Render preview only"))
                {
                    var entry = SelectedEntry;
                    var how = MapPreviewRenderer.RenderInto(entry, BaseMapWriter.FolderOf(entry.Settings));
                    SaveCatalogue(_catalogue);
                    Debug.Log($"Preview of '{entry.Id}' {how}");
                }
            }
        }

        /// <summary>The committed map catalogue.</summary>
        public static MapCatalogue LoadCatalogue() => AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);

        private static void SaveCatalogue(MapCatalogue catalogue)
        {
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Writes a generated map into its entry's folder, points the entry at the written definition and (optionally)
        /// renders its preview; saves the catalogue. Returns how the preview was made, or "kept" without one.
        /// </summary>
        public static string WriteEntry(MapCatalogue catalogue, MapEntry entry, GeneratedMap map, AuditReport report, bool preview)
        {
            var definition = BaseMapWriter.Write(map, report, entry.Settings);
            entry.Map = definition;
            var how = preview ? MapPreviewRenderer.RenderInto(entry, BaseMapWriter.FolderOf(entry.Settings)) : "kept";
            SaveCatalogue(catalogue);
            return how;
        }

        /// <summary>The value after <paramref name="name"/> on the command line, or null.</summary>
        private static string Argument(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            var i = System.Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>The catalogue entry named by <c>-mapId</c> (the base map without one); logs and exits with 1 when unknown.</summary>
        private static MapEntry EntryFromCommandLine(string tag, out MapCatalogue catalogue)
        {
            catalogue = LoadCatalogue();
            var id = Argument("-mapId") ?? MapCatalogue.BaseId;
            var entry = catalogue != null ? catalogue.Find(id) : null;
            if (entry == null || entry.Settings == null)
            {
                Debug.LogError($"[{tag}] No catalogue map '{id}' with settings in {MapCatalogue.AssetPath}.");
                EditorApplication.Exit(1);
            }

            return entry;
        }

        private static BaseMapSettings FinalSettings(BaseMapSettingsAsset asset)
        {
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
            settings.Spacing = 2f;
            return settings;
        }

        private void Generate()
        {
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(_settings.Settings));
            settings.Spacing = _spacing;
            var watch = Stopwatch.StartNew();
            try
            {
                _map = BaseMapGenerator.Generate(settings, (label, at) => EditorUtility.DisplayProgressBar("Generating map", label, at));
                EditorUtility.DisplayProgressBar("Generating map", "Auditing", 1f);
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

        /// <summary>Batch mode: <see cref="GenerateMapFromCommandLine"/> for the base map (kept for existing scripts).</summary>
        public static void GenerateFromCommandLine() => GenerateMapFromCommandLine();

        /// <summary>
        /// Batch mode (game-play-map-selection 2.4): generates the catalogue map <c>-mapId &lt;id&gt;</c> (default
        /// <c>base</c>) at 2 m from its settings, audits it, writes it into its folder, points its entry at it and
        /// renders its preview (<c>-noPreview</c> skips that). Exits with 1 when the audit fails (nothing is written)
        /// unless the command line has <c>-forceWrite</c>.
        /// </summary>
        public static void GenerateMapFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            var force = System.Array.IndexOf(args, "-forceWrite") >= 0;
            var preview = System.Array.IndexOf(args, "-noPreview") < 0;
            var entry = EntryFromCommandLine("GenerateMap", out var catalogue);
            var watch = Stopwatch.StartNew();
            var map = BaseMapGenerator.Generate(FinalSettings(entry.Settings), (label, at) => Debug.Log($"[GenerateMap] {at:P0} {label} ({watch.Elapsed.TotalSeconds:F0} s)"));
            var report = MapAudit.Run(map);
            Debug.Log($"[GenerateMap] {entry.Id}: profile {map.Settings.Profile}\n" + report + "\n" + string.Join("\n", map.Notes) + "\n" + string.Join("\n", map.Warnings));
            Debug.Log($"[GenerateMap] {map.Trees.Count} trees, {map.Rocks.Count} rocks, {map.Shacks.Count} shacks, generated in {watch.Elapsed.TotalSeconds:F0} s");
            if (!report.Passed && !force)
            {
                Debug.LogError("[GenerateMap] The audit failed; nothing was written.");
                EditorApplication.Exit(1);
                return;
            }

            var how = WriteEntry(catalogue, entry, map, report, preview);
            var crc = Mogul.Simulation.Saving.Crc32.Compute(entry.Map.Heights.bytes);
            Debug.Log($"[GenerateMap] {entry.Id} written to {BaseMapWriter.FolderOf(entry.Settings)} (heights CRC32 {crc:x8}), preview {how}, {watch.Elapsed.TotalSeconds:F0} s total");
        }

        /// <summary>
        /// Batch mode (game-play-map-selection 2.4): renders the card preview of <c>-mapId &lt;id&gt;</c>, or of every
        /// catalogue map that has a committed map when no id is given, and saves the catalogue.
        /// </summary>
        public static void RenderPreviewsFromCommandLine()
        {
            var catalogue = LoadCatalogue();
            var id = Argument("-mapId");
            foreach (var entry in catalogue.Maps)
            {
                if ((id != null && entry.Id != id) || entry.Map == null)
                {
                    continue;
                }

                var how = MapPreviewRenderer.RenderInto(entry, BaseMapWriter.FolderOf(entry.Settings));
                Debug.Log($"[MapPreview] {entry.Id}: {how} ({SystemInfo.graphicsDeviceType})");
            }

            SaveCatalogue(catalogue);
        }

        /// <summary>
        /// Batch mode (game-art-detail-nature 5.4): regenerates the committed map in memory and writes only
        /// SmallCover.bytes. Exits with 1, writing nothing, when the regenerated heights differ from BaseHeights.bytes
        /// or the trees and rocks differ from the committed tiles, which the small-cover pass must leave untouched.
        /// </summary>
        public static void WriteSmallCoverFromCommandLine()
        {
            var asset = BaseMapWriter.LoadOrCreateSettings();
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
            settings.Spacing = 2f;
            var map = BaseMapGenerator.Generate(settings, (label, at) => Debug.Log($"[SmallCover] {at:P0} {label}"));
            var definition = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.DefinitionPath);
            var committed = System.IO.File.ReadAllBytes(BaseMapWriter.HeightsPath);
            var problem = !System.Linq.Enumerable.SequenceEqual(committed, map.Heights.ToBytes(map.Settings.Profile)) ? "the regenerated heights differ"
                : SameCover(definition.BuildCover(), map) ?? null;
            if (problem != null)
            {
                Debug.LogError($"[SmallCover] {problem}; nothing was written.");
                EditorApplication.Exit(1);
                return;
            }

            BaseMapWriter.WriteSmallCover(map, definition);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SmallCover] {map.SmallCover.Count} items written; trees ({map.Trees.Count}) and rocks ({map.Rocks.Count}) unchanged");
        }

        /// <summary>
        /// Batch mode (game-play-map-selection 1.3): regenerates the map from BaseMapSettings.asset at 2 m in memory and
        /// checks it against the committed files without writing anything: the heights byte for byte (CRC32 logged), the
        /// trees and rocks of the tiles, the shacks, the small-cover count, the settings hash and the audit. Exits with 1
        /// when anything differs or the audit fails.
        /// </summary>
        public static void VerifyCommittedFromCommandLine() => VerifyMapFromCommandLine();

        /// <summary>
        /// Batch mode (game-play-map-selection 2.4): <see cref="VerifyCommittedFromCommandLine"/> for the catalogue map
        /// <c>-mapId &lt;id&gt;</c> (default <c>base</c>): regenerates it from its settings and checks it against its
        /// committed files. Exits with 1 when anything differs or the audit fails.
        /// </summary>
        public static void VerifyMapFromCommandLine()
        {
            var entry = EntryFromCommandLine("VerifyMap", out _);
            var asset = entry.Settings;
            var folder = BaseMapWriter.FolderOf(asset);
            var settings = FinalSettings(asset);
            var watch = Stopwatch.StartNew();
            var map = BaseMapGenerator.Generate(settings, (label, at) => Debug.Log($"[VerifyMap] {at:P0} {label} ({watch.Elapsed.TotalSeconds:F0} s)"));
            var definition = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.DefinitionPathIn(folder));
            var committed = System.IO.File.ReadAllBytes(BaseMapWriter.HeightsPathIn(folder));
            Debug.Log($"[VerifyMap] map '{entry.Id}' in {folder}");
            var regenerated = map.Heights.ToBytes(map.Settings.Profile);
            var committedCrc = Mogul.Simulation.Saving.Crc32.Compute(committed);
            var regeneratedCrc = Mogul.Simulation.Saving.Crc32.Compute(regenerated);
            Debug.Log($"[VerifyMap] profile {map.Settings.Profile}; BaseHeights.bytes CRC32 committed {committedCrc:x8}, regenerated {regeneratedCrc:x8}");
            var report = MapAudit.Run(map);
            Debug.Log("[VerifyMap] " + report);
            var committedCover = definition.BuildCover();
            var problems = new System.Collections.Generic.List<string>();
            if (!System.Linq.Enumerable.SequenceEqual(committed, regenerated))
            {
                problems.Add("the regenerated heights differ from BaseHeights.bytes");
            }

            var cover = SameCover(committedCover, map);
            if (cover != null)
            {
                problems.Add(cover);
            }

            if (committedCover.Shacks.Count != map.Shacks.Count
                || !System.Linq.Enumerable.All(map.Shacks, s => committedCover.Shacks.Exists(c => math.distance(c.Position, s.Position) < 0.05f && c.Kind == s.Kind)))
            {
                problems.Add($"the shacks differ ({committedCover.Shacks.Count} committed, {map.Shacks.Count} generated)");
            }

            var smallCover = definition.LoadSmallCover().Count;
            if (smallCover != map.SmallCover.Count)
            {
                problems.Add($"the small cover differs ({smallCover} committed, {map.SmallCover.Count} generated)");
            }

            if (definition.SettingsHash != BaseMapSettingsAsset.Hash(asset.Settings))
            {
                problems.Add($"the settings hash differs ({definition.SettingsHash} committed, {BaseMapSettingsAsset.Hash(asset.Settings)} now)");
            }

            if (!report.Passed)
            {
                problems.Add("the audit fails");
            }

            if (problems.Count > 0)
            {
                Debug.LogError("[VerifyMap] FAILED: " + string.Join("; ", problems));
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[VerifyMap] OK: heights identical (CRC32 {regeneratedCrc:x8}), {map.Trees.Count} trees, {map.Rocks.Count} rocks, "
                      + $"{map.Shacks.Count} shacks, {map.SmallCover.Count} small cover items unchanged, audit passes ({watch.Elapsed.TotalSeconds:F0} s)");
        }

        /// <summary>Null when the committed cover holds the same trees and rocks as the map (positions within 5 cm), else why not.</summary>
        public static string SameCover(MapCover committed, GeneratedMap map)
        {
            if (committed.Trees.Count != map.Trees.Count || committed.Rocks.Count != map.Rocks.Count)
            {
                return $"tree/rock counts differ ({committed.Trees.Count}/{committed.Rocks.Count} committed, {map.Trees.Count}/{map.Rocks.Count} generated)";
            }

            var grid = new PointGrid(4f);
            committed.Trees.ForEach(t => grid.Add(t.Position));
            committed.Rocks.ForEach(r => grid.Add(r.Position));
            foreach (var p in map.Cover.ObjectPositions())
            {
                if (!grid.AnyWithin(p, 0.05f) && !map.Shacks.Exists(s => math.distance(s.Position, p) < 0.01f))
                {
                    return $"a generated tree or rock at {p} is not on the committed map";
                }
            }

            return null;
        }

        /// <summary>
        /// Batch mode: regenerates the committed map and rewrites only SnowMask.png. Exits with 1 when the
        /// regenerated heights differ from BaseHeights.bytes, or when the R or G channel would change (only B,
        /// the steepness, may change; game-snow-cover-steep-ground task 1.2).
        /// </summary>
        public static void RewriteSnowMaskFromCommandLine()
        {
            var asset = BaseMapWriter.LoadOrCreateSettings();
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
            settings.Spacing = 2f;
            var map = BaseMapGenerator.Generate(settings, (label, at) => Debug.Log($"[SnowMask] {at:P0} {label}"));
            var committed = System.IO.File.ReadAllBytes(BaseMapWriter.HeightsPath);
            if (!System.Linq.Enumerable.SequenceEqual(committed, map.Heights.ToBytes(map.Settings.Profile)))
            {
                Debug.LogError("[SnowMask] The regenerated heights differ from BaseHeights.bytes; nothing was written.");
                EditorApplication.Exit(1);
                return;
            }

            var old = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            old.LoadImage(System.IO.File.ReadAllBytes(BaseMapWriter.SnowMaskPath));
            var before = old.GetPixels32();
            Object.DestroyImmediate(old);
            var after = SnowMaskBuilder.Build(map);
            var changedRg = 0;
            var changedB = 0;
            for (var p = 0; p < before.Length && p * 4 < after.Length; p++)
            {
                var i = p * 4;
                changedRg += before[p].r != after[i] || before[p].g != after[i + 1] ? 1 : 0;
                changedB += before[p].b != after[i + 2] ? 1 : 0;
            }

            Debug.Log($"[SnowMask] {changedRg} pixels with a different R or G, {changedB} with a different B, of {after.Length / 4}");
            if (before.Length * 4 != after.Length || changedRg != 0)
            {
                Debug.LogError("[SnowMask] R or G would change; nothing was written.");
                EditorApplication.Exit(1);
                return;
            }

            BaseMapWriter.WriteSnowMask(map);
            Debug.Log("[SnowMask] Written.");
        }

        /// <summary>Batch mode: runs the full audit on the committed map and logs the report and a start-area steepness sketch.</summary>
        public static void AuditCommittedFromCommandLine()
        {
            var id = Argument("-mapId");
            var definition = id != null ? LoadCatalogue().Find(id).Map : AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.DefinitionPath);
            var field = definition.LoadHeightField();
            var samples = new AuditSamples(field, new MapRegions(definition.Settings.Settings));
            var report = MapAudit.Run(samples, definition.BuildCover());
            Debug.Log("[BaseMapAudit] committed map\n" + report + "\n" + StartAreaSketch(field));
        }

        /// <summary>
        /// Batch mode, for tuning: generates from BaseMapSettings.asset (or the settings of catalogue map <c>-mapId</c>) at <c>-spacing</c> metres (default 8), with
        /// optional field overrides <c>-set Name=Value,Name=Value</c>, and logs the audit and a start-area sketch.
        /// Writes nothing.
        /// </summary>
        public static void TuneFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            var asset = Argument("-mapId") != null ? LoadCatalogue().Find(Argument("-mapId")).Settings : BaseMapWriter.LoadOrCreateSettings();
            var spacing = 8f;
            var variants = new System.Collections.Generic.List<string>();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-spacing")
                {
                    spacing = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (args[i] == "-set")
                {
                    variants.Add(args[i + 1]);
                }
            }

            if (variants.Count == 0)
            {
                variants.Add("");
            }

            // Each -set is one variant on top of the committed settings; all are generated in turn.
            foreach (var variant in variants)
            {
                var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
                settings.Spacing = spacing;
                foreach (var pair in variant.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = pair.Split('=');
                    var info = typeof(BaseMapSettings).GetField(parts[0]);
                    info.SetValue(settings, System.Convert.ChangeType(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture), info.FieldType));
                }

                var watch = Stopwatch.StartNew();
                var map = BaseMapGenerator.Generate(settings);
                var report = MapAudit.Run(map);
                Debug.Log($"[BaseMapTune] variant '{variant}' generated at {spacing} m in {watch.Elapsed.TotalSeconds:F0} s\n"
                          + report + "\n" + string.Join("\n", map.Notes) + "\n" + string.Join("\n", map.Warnings) + "\n" + StartAreaSketch(map.Heights));
            }
        }

        /// <summary>The start area in 40 m cells, north at the top: '.' ≤ 30°, '+' ≤ 35°, '#' steeper; plus column altitudes.</summary>
        private static string StartAreaSketch(HeightField field)
        {
            var a = MapAudit.StartArea;
            var sb = new System.Text.StringBuilder("Start area steepness (40 m cells, north up)\n");
            for (var z = a.w + 400f; z >= a.z - 100f; z -= 40f)
            {
                sb.Append($"{z,5:0} ");
                for (var x = a.x - 200f; x <= a.y + 200f; x += 40f)
                {
                    var inside = x >= a.x && x <= a.y && z >= a.z && z <= a.w;
                    var s = field.SteepnessAt(x, z);
                    var c = s <= 30f ? '.' : s <= 35f ? '+' : '#';
                    sb.Append(inside ? c : c == '.' ? ',' : c == '+' ? '-' : '%');
                }

                sb.AppendLine();
            }

            for (var x = a.x; x <= a.y; x += 200f)
            {
                sb.Append($"x {x:0}:");
                for (var z = a.z; z <= a.w + 400f; z += 50f)
                {
                    sb.Append($" {field.AltitudeAt(x, z):0}");
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>A quick shaded relief with trees, rocks, roads and shacks, for the window.</summary>
        public static Texture2D Preview(GeneratedMap map, int pixels)
        {
            var field = map.Heights;
            var texture = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
            var scale = field.WidthMetres / pixels;
            var light = math.normalize(new float3(-1f, 1.4f, -0.6f));
            var valleyFloor = map.Settings.Profile.ValleyFloor;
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
                    var c = steep > 40f ? new Color(0.45f, 0.43f, 0.42f) : h < valleyFloor + 20f ? new Color(0.85f, 0.85f, 0.75f) : Color.white;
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
