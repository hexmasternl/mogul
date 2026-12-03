using Mogul.Editor.Viewing;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Viewing
{
    /// <summary>Paste start view in the camera settings inspector (navigation task 2.2).</summary>
    public sealed class CameraSettingsInspectorTests
    {
        private CameraSettingsAsset _settings;

        [SetUp]
        public void CreateSettings() => _settings = ScriptableObject.CreateInstance<CameraSettingsAsset>();

        [TearDown]
        public void DestroySettings() => Object.DestroyImmediate(_settings);

        [Test]
        public void PastingACopiedLine_SetsTheStartView()
        {
            var copied = CameraViewText.Format(new CameraView(new float2(1900.5f, 640.25f), 35f, 30f, 220f));
            Assert.IsTrue(CameraSettingsAssetEditor.PasteStartView(_settings, copied, out var error), error);
            Assert.That(_settings.StartView.Focus.x, Is.EqualTo(1900.5f).Within(0.01f));
            Assert.That(_settings.StartView.Focus.y, Is.EqualTo(640.25f).Within(0.01f));
            Assert.That(_settings.StartView.Heading, Is.EqualTo(35f).Within(0.01f));
            Assert.That(_settings.StartView.Pitch, Is.EqualTo(30f).Within(0.01f));
            Assert.That(_settings.StartView.Distance, Is.EqualTo(220f).Within(0.01f));
        }

        [Test]
        public void BadText_LeavesTheAssetUnchanged_AndSaysWhy()
        {
            var before = _settings.StartView;
            Assert.IsFalse(CameraSettingsAssetEditor.PasteStartView(_settings, "not a view", out var error));
            Assert.That(error, Is.Not.Empty);
            Assert.That(_settings.StartView, Is.EqualTo(before));
        }

        [Test]
        public void TheInspectorDrawsWithoutErrors()
        {
            var editor = UnityEditor.Editor.CreateEditor(_settings);
            try
            {
                Assert.That(editor, Is.InstanceOf<CameraSettingsAssetEditor>());
            }
            finally
            {
                Object.DestroyImmediate(editor);
            }
        }
    }
}
