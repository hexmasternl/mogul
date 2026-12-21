using System.Linq;
using Mogul.Presentation.Terrain;
using NUnit.Framework;
using UnityEditor;

namespace Mogul.Tests.Terrain
{
    /// <summary>The committed map catalogue (game-play-map-selection 2.1, spec map-catalogue "Catalogue contents", "Unique ids").</summary>
    public sealed class MapCatalogueTests
    {
        private static MapCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);

        [Test]
        public void TheCatalogueHoldsTheBaseMap()
        {
            Assert.That(Catalogue, Is.Not.Null, MapCatalogue.AssetPath);
            var entry = Catalogue.Find(MapCatalogue.BaseId);
            Assert.That(entry, Is.Not.Null, "an entry with id 'base'");
            Assert.That(Catalogue.Default, Is.SameAs(entry), "the base map is the default");
            Assert.That(Catalogue.Find(MapCatalogue.LegacyBaseId), Is.SameAs(entry), "saves from before the catalogue name it 'BaseMap'");
            Assert.That(Catalogue.Resolve(null), Is.SameAs(entry));
            Assert.That(Catalogue.Resolve("no-such-map"), Is.Null);
        }

        [Test]
        public void IdsAreUnique()
        {
            var ids = Catalogue.Maps.Select(m => m.Id).ToList();
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void EveryEntryHasAllFieldsSet()
        {
            foreach (var entry in Catalogue.Maps)
            {
                Assert.That(entry.Id, Is.Not.Null.And.Not.Empty, "id");
                Assert.That(entry.Name, Is.Not.Null.And.Not.Empty, $"{entry.Id}: name");
                Assert.That(entry.Description, Is.Not.Null.And.Not.Empty, $"{entry.Id}: description");
                Assert.That(entry.Preview, Is.Not.Null, $"{entry.Id}: preview image (Mogul ▸ Generate map…)");
                Assert.That(AssetDatabase.GetAssetPath(entry.Preview), Is.EqualTo(Mogul.Editor.Maps.BaseMapWriter.PreviewPathIn(Mogul.Editor.Maps.BaseMapWriter.FolderOf(entry.Settings))),
                    $"{entry.Id}: the preview lives in the map's folder");
                Assert.That(entry.Map, Is.Not.Null, $"{entry.Id}: map definition");
                Assert.That(Mogul.Editor.Maps.BaseMapWriter.FolderOf(entry.Map), Is.EqualTo(Mogul.Editor.Maps.BaseMapWriter.FolderOf(entry.Settings)),
                    $"{entry.Id}: the map is written next to its settings");
                Assert.That(entry.Settings, Is.Not.Null, $"{entry.Id}: generator settings");
                Assert.That(entry.Map.Settings, Is.SameAs(entry.Settings), $"{entry.Id}: the map was written from the entry's settings");
                Assert.That(entry.PlayAreas, Is.Not.Null, $"{entry.Id}: play areas");
                Assert.That(entry.PlayAreas.Areas.Any(a => a.Id == entry.PlayAreas.StartAreaId), Is.True, $"{entry.Id}: a start area");
                Assert.That(entry.StartView.Distance, Is.GreaterThan(0f), $"{entry.Id}: start view");
                Assert.That(entry.Climate.PrecipitationFactor, Is.GreaterThan(0f), $"{entry.Id}: climate preset");
                Assert.That(System.Enum.IsDefined(typeof(MapDifficulty), entry.Difficulty), Is.True, $"{entry.Id}: difficulty hint");
            }
        }

        [Test]
        public void TheBaseMapKeepsItsPlayAreasAndStartView()
        {
            // game-play-map-selection 2.2: the base map's existing areas and start view became its entry's.
            var entry = Catalogue.Find(MapCatalogue.BaseId);
            var areas = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Viewing.PlayAreaSettingsAsset>(Mogul.Presentation.Viewing.PlayAreaSettingsAsset.AssetPath);
            var camera = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Viewing.CameraSettingsAsset>(Mogul.Presentation.Viewing.CameraSettingsAsset.AssetPath);
            Assert.That(entry.PlayAreas, Is.SameAs(areas));
            Assert.That(entry.StartView, Is.EqualTo(camera.StartView));
            Assert.That(entry.Map, Is.SameAs(AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(Mogul.Editor.Maps.BaseMapWriter.DefinitionPath)));
        }

        [Test]
        public void ALoaderGivesItsEntrysAreasAndStartView()
        {
            var go = new UnityEngine.GameObject("loader");
            try
            {
                var loader = go.AddComponent<BaseMapLoader>();
                Assert.That(loader.MapId, Is.EqualTo(MapCatalogue.BaseId), "without a catalogue: the base map");
                Assert.That(loader.StartView, Is.Null);
                loader.Catalogue = Catalogue;
                var entry = Catalogue.Find(MapCatalogue.BaseId);
                Assert.That(loader.Entry, Is.SameAs(entry), "no map set: the default entry");
                loader.Map = entry.Map;
                Assert.That(loader.Entry, Is.SameAs(entry), "the entry of the set map");
                Assert.That(loader.PlayAreas, Is.SameAs(entry.PlayAreas));
                Assert.That(loader.StartView, Is.EqualTo(entry.StartView));
                Assert.That(loader.MapId, Is.EqualTo(MapCatalogue.BaseId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SavesFromBeforeTheCatalogueNameTheBaseMap()
        {
            Assert.That(MapCatalogue.SameId("BaseMap", "base"), Is.True, "the definition's asset name, as saves stored it");
            Assert.That(MapCatalogue.SameId("base", "base"), Is.True);
            Assert.That(MapCatalogue.SameId("low-range", "base"), Is.False);
        }

        [Test]
        public void TheBaseMapsClimateIsNeutral()
        {
            Assert.That(Catalogue.Find(MapCatalogue.BaseId).Climate.IsNeutral, Is.True);
        }
    }
}
