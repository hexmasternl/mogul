using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Lighting
{
    /// <summary>The night-light settings defaults (game-play-building-night-lights task 1.2) and the interior sheet (game-art-detail-night-look 2.1).</summary>
    public sealed class NightLightSettingsTests
    {
        [Test]
        public void Defaults_MatchTheRuleConstants()
        {
            var settings = ScriptableObject.CreateInstance<NightLightSettings>();
            try
            {
                var t = settings.Tuning;
                Assert.That(t.BandTopDeg, Is.EqualTo(0f));
                Assert.That(t.BandBottomDeg, Is.EqualTo(-5f));
                Assert.That(t.WindowSpreadDeg, Is.EqualTo(1f));
                Assert.That(t.FadeDeg, Is.EqualTo(0.5f));
                Assert.That(t.EveningShare, Is.EqualTo(0.7f));
                Assert.That(t.NightShare, Is.EqualTo(0.2f));
                Assert.That(t.ShareDropStartHour, Is.EqualTo(23f));
                Assert.That(t.ShareDropEndHour, Is.EqualTo(24f));
                Assert.That(t.MountainCloseHour, Is.EqualTo(19f));
                Assert.That(t.ValleyCloseHour, Is.EqualTo(23f));
                Assert.That(t.DancingCloseHour, Is.EqualTo(3f));
                Assert.That(t.StaggerMinutes + t.CloseFadeMinutes, Is.EqualTo(30f));
                Assert.That(t, Is.EqualTo(NightLightTuning.Default));
                Assert.That(settings.LightColour, Is.EqualTo(NightLightSettings.Gold));
                Assert.That(ColorUtility.ToHtmlStringRGB(settings.LightColour), Is.EqualTo("F5B942"));
                Assert.That(settings.Intensity, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void InteriorAtlas_IsTheLinearClampedSheetOfTheSettingsAsset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<NightLightSettings>(NightLightSettings.AssetPath);
            Assert.That(settings, Is.Not.Null);
            var atlas = settings.InteriorAtlas;
            Assert.That(atlas, Is.Not.Null, "NightLightSettings.InteriorAtlas");
            Assert.That(AssetDatabase.GetAssetPath(atlas), Is.EqualTo("Assets/Mogul/Content/Textures/InteriorAtlas.png"));
            Assert.That(atlas.width, Is.EqualTo(512));
            Assert.That(atlas.height, Is.EqualTo(512));
            Assert.That(atlas.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(atlas.mipmapCount, Is.GreaterThan(1));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas));
            Assert.That(importer.sRGBTexture, Is.False, "the sheet multiplies the window colour, so it is linear");
        }

        [Test]
        public void LookDefaults_AreWarmToNeutralAndThePoolIsGoneBeforeLod1()
        {
            Assert.That(NightLightSettings.Warm.b, Is.LessThan(NightLightSettings.Neutral.b), "warm is the deeper colour");
            Assert.That(NightLightSettings.Warm.r, Is.EqualTo(NightLightSettings.Neutral.r));
            Assert.That(NightLightSettings.DefaultPoolFadeEnd, Is.GreaterThan(NightLightSettings.DefaultPoolFadeStart));
            Assert.That(NightLightSettings.DefaultPoolFadeEnd, Is.LessThan(55f), "the Small apartment's LOD0 switch is about 55 m away");
        }
    }
}
