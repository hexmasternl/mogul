using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using UnityEditor;

namespace Mogul.Tests.Terrain
{
    /// <summary>
    /// The full audit against every committed catalogue map other than the base map (game-play-map-selection 3.1, 3.2,
    /// spec map-catalogue "Audit of a new map"): heights from the map's BaseHeights.bytes, trees and rocks from its tiles,
    /// measured against that map's own profile. <see cref="CommittedMapAuditTests"/> covers the base map. Regeneration
    /// determinism is checked in batch mode by <c>BaseMapGeneratorWindow.VerifyMapFromCommandLine -mapId &lt;id&gt;</c>.
    /// </summary>
    public sealed class CatalogueMapAuditTests
    {
        private static readonly string[] NewMaps = { "low-range", "glacier-range" };

        private static MapEntry Entry(string id)
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);
            var entry = catalogue.Find(id);
            Assert.That(entry, Is.Not.Null, $"catalogue map '{id}'");
            Assert.That(entry.Map, Is.Not.Null, $"'{id}' has been generated");
            return entry;
        }

        [TestCaseSource(nameof(NewMaps))]
        public void TheCommittedMapPassesTheFullAudit(string id)
        {
            var entry = Entry(id);
            var definition = entry.Map;
            Assert.That(definition.AuditPassed, Is.True, "the audit passed when the map was written");
            Assert.That(definition.SettingsHash, Is.EqualTo(BaseMapSettingsAsset.Hash(entry.Settings.Settings)), "written from the committed settings");
            Assert.That(definition.GeneratorVersion, Is.EqualTo(BaseMapSettings.GeneratorVersion), "written by this generator version");
            Assert.That(definition.Profile.SameAs(entry.Profile), Is.True, "the map's profile is its entry's");

            var samples = new AuditSamples(definition.LoadHeightField(), new MapRegions(entry.Settings.Settings));
            var report = MapAudit.Run(samples, definition.BuildCover());
            Assert.That(report.Passed, Is.True, report.ToString());
            Assert.That(report[MapAudit.Treeline].Passed, Is.True, "no tree above this map's treeline");
        }

        [TestCaseSource(nameof(NewMaps))]
        public void TheStartAreaHoldsTheValleyAndApron_AndIsSmall(string id)
        {
            // Spec map-catalogue "Start area on a new map": the start area holds the valley floor and the apron and is
            // smaller than a quarter of the map.
            var entry = Entry(id);
            var areas = entry.PlayAreas.ToDefinition();
            var playArea = new Mogul.Simulation.Viewing.PlayArea(areas);
            var regions = new MapRegions(entry.Settings.Settings);
            var field = entry.Map.LoadHeightField();
            var start = MapAudit.StartArea;
            var valley = 0;
            var apron = 0;
            for (var x = start.x + 20f; x < start.y; x += 100f)
            {
                var edge = regions.ValleyEdgeZ(x);
                Assert.That(playArea.Contains(new Unity.Mathematics.float2(x, edge - 50f)), Is.True, $"valley floor at x {x}");
                Assert.That(playArea.Contains(new Unity.Mathematics.float2(x, edge + entry.Settings.Settings.ApronDepth * 0.5f)), Is.True, $"apron at x {x}");
                valley += regions.Classify(x, edge - 50f) == MapRegion.Valley ? 1 : 0;
                apron += regions.Classify(x, edge + 50f) == MapRegion.Apron ? 1 : 0;
                Assert.That(field.AltitudeAt(x, edge - 50f), Is.EqualTo(entry.Profile.ValleyFloor).Within(15f), $"valley floor level at x {x}");
            }

            Assert.That(areas.Get(areas.StartAreaId).Area, Is.LessThan(0.25f * Mogul.Simulation.Terrain.MapAltitude.MapSize * Mogul.Simulation.Terrain.MapAltitude.MapSize),
                "start area under 25 % of the map");
            CollectionAssert.AreEqual(new[] { areas.StartAreaId }, playArea.Revealed, "a new game reveals only the start area");
            Assert.That(valley, Is.GreaterThan(0));
            Assert.That(apron, Is.GreaterThan(0));
            Assert.That(playArea.Contains(entry.StartView.Focus), Is.True, "the start view looks at the start area");
        }
    }
}
