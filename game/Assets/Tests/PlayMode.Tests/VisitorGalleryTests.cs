using System.Collections;
using System.Linq;
using Mogul.Presentation.Visitors;
using Mogul.Tools.Dev;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The visitor gallery (assets-visitor-characters task 6.1): its contents, the Randomise button and what it does.</summary>
    public sealed class VisitorGalleryTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator Gallery_ShowsEveryCharacterInEveryPose_AndRandomiseRecoloursEveryVisitor()
        {
            _root = new GameObject("Visitor gallery test");
            _root.SetActive(false);
            var document = _root.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Mogul/UI/Resources/MogulPanelSettings.asset");
            var gallery = _root.AddComponent<VisitorGallery>();
            gallery.Set = AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>("Assets/Mogul/Content/Models/Characters/Visitors/VisitorCharacterSet.asset");
            gallery.Material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/Visitor.mat");
            gallery.Cull = AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Mogul/Presentation/Shaders/VisitorCull.compute");
            _root.SetActive(true);
            yield return null;
            yield return null;

            // The 20 visitors and the six staff figures (instructor, worker, medic; male and female), which share the
            // character set since game-art-detail-staff-uniforms and are shown here too (the medic only appears here).
            var characters = gallery.Set.Characters.Length;
            Assert.AreEqual(20 + 6, characters, "20 visitors and 6 staff figures");
            var grid = gallery.Items.Take(characters * VisitorGallery.Poses.Length).ToArray();
            Assert.AreEqual(characters * 11, grid.Length);
            Assert.AreEqual(characters, grid.Select(i => i.Character).Distinct().Count(), "every character");
            Assert.AreEqual(11, grid.Where(i => i.Character == 0).Select(i => i.Clip).Distinct().Count(), "11 poses");
            Assert.IsTrue(gallery.Items.All(i => i.Clip >= 0), "every pose has a clip");
            Assert.AreEqual(characters * 11 + 4 + 2 + 2, gallery.Count, "grid, chair riders, T-bar riders and the pair");

            var button = gallery.Panel?.Q<Button>(VisitorGallery.RandomiseName);
            Assert.IsNotNull(button, "Randomise colours button");
            Assert.GreaterOrEqual(button.resolvedStyle.height, 44f);
            Assert.GreaterOrEqual(button.resolvedStyle.width, 44f);

            var before = gallery.Items.Select(i => i.Colours).ToArray();
            using (var click = NavigationSubmitEvent.GetPooled())
            {
                click.target = button;
                button.SendEvent(click);
            }

            yield return null;
            var changed = gallery.Items.Where((item, i) => item.Colours != before[i]).Count();
            Assert.AreEqual(before.Length, changed, "every visitor recoloured");
        }
    }
}
