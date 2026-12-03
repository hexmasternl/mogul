using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Tests.Content
{
    /// <summary>The hotel review scene (hotel task 7.1): every size × variant × shape at three widths, the refused examples, the snow cycle.</summary>
    public sealed class HotelGalleryTests
    {
        private Scene _scene;

        [OneTimeSetUp]
        public void Open() => _scene = EditorSceneManager.OpenScene(HotelGallery.ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, true);

        private HotelView[] Views => _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HotelView>(true)).ToArray();

        [Test]
        public void Gallery_ShowsEverySizeVariantAndShape_AtThreeWidths()
        {
            var placed = Views.Where(v => !v.name.StartsWith("Refused")).ToArray();
            Assert.AreEqual(3 * 2 * 2 * 3, placed.Length);
            foreach (var (size, variant, shape) in HotelGallery.Rows())
            {
                var design = HotelCatalogue.Get(size, variant);
                var widths = placed.Where(v => v.Layout.DesignId == design.Id && v.Layout.Shape == shape)
                    .Select(v => v.Layout.LeftSections).OrderBy(n => n).ToArray();
                CollectionAssert.AreEqual(HotelGallery.SectionCounts(design), widths, $"{design.Id} {shape}");
            }
        }

        [Test]
        public void EveryGalleryPlacement_IsValid_AndTheRefusedOnesHaveTheirReason()
        {
            var field = HotelGallery.Field();
            var regions = new HotelGallery.Regions();
            foreach (var (layout, at) in HotelGallery.Slots())
            {
                Assert.IsTrue(HotelPlacement.Evaluate(field, regions, layout, at, HotelGallery.Yaw).IsValid, $"{layout.DesignId} at {at}");
            }

            var labels = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TextMesh>(true)).Select(t => t.text).ToArray();
            foreach (var (issue, at) in HotelGallery.Refused)
            {
                Assert.AreEqual(issue, HotelPlacement.Evaluate(field, regions, HotelGallery.RefusedLayout, at, HotelGallery.Yaw).Issue);
                Assert.Contains($"Can't build here: {HotelGallery.Reason(issue)}", labels);
                Assert.AreEqual(1, Views.Count(v => v.name == $"Refused: {issue}"));
            }
        }

        [Test]
        public void Gallery_HasTheSnowCycleButton() =>
            Assert.AreEqual(1, _scene.GetRootGameObjects().Count(g => g.GetComponent<BuildingSnowCycle>() != null));
    }
}
