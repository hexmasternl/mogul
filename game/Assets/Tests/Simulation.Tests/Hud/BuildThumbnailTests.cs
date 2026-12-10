using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Hud
{
    /// <summary>The build card picture registry (game-ui-build-cards task 2.1, spec build-thumbnails "Placeholder for a missing picture").</summary>
    public sealed class BuildThumbnailTests
    {
        [TearDown]
        public void Restore() => BuildThumbnails.Use(null);

        [Test]
        public void UnknownId_GetsItsCategoryPlaceholder_NeverNull()
        {
            foreach (BuildCardCategory category in System.Enum.GetValues(typeof(BuildCardCategory)))
            {
                var texture = BuildThumbnails.Get("no.such.element", category);
                Assert.IsNotNull(texture, category.ToString());
                Assert.IsTrue(BuildThumbnails.IsPlaceholder(texture), category.ToString());
                Assert.AreSame(texture, BuildThumbnails.Placeholder(category), "one placeholder per category");
                Assert.AreEqual((Color32)BuildThumbnails.PlaceholderColour, (Color32)texture.GetPixel(0, 0), "surface-300, not transparent");
            }

            Assert.IsNotNull(BuildThumbnails.Get(null, BuildCardCategory.Lift));
        }

        [Test]
        public void KnownId_GetsItsTexture()
        {
            var set = ScriptableObject.CreateInstance<BuildThumbnailSet>();
            var texture = new Texture2D(4, 4);
            try
            {
                set.Set("lift.tow.tbar", texture);
                BuildThumbnails.Use(set);
                Assert.AreSame(texture, BuildThumbnails.Get("lift.tow.tbar", BuildCardCategory.Lift));
                Assert.IsFalse(BuildThumbnails.IsPlaceholder(texture));
                Assert.IsTrue(BuildThumbnails.Has("lift.tow.tbar"));
                Assert.IsFalse(BuildThumbnails.Has("lift.tow.button"));
            }
            finally
            {
                Object.DestroyImmediate(set);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
