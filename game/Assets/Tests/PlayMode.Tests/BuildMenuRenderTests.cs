using System.Collections;
using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Build button and its row in the Game scene, with a picture of each state (game-player-hud 5.2).</summary>
    public sealed class BuildMenuRenderTests : HudFixture
    {
        [UnityTest]
        public IEnumerator Row_ShowsLiftsAvailable_AndTheOthersComingSoon()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(2);
            var menu = GameUi.BuildMenu;
            Assert.AreEqual("Build", menu.BuildButton.Q<Label>("build-label").text);
            var safe = HudRoot.Q("content").worldBound;
            Assert.AreEqual(safe.center.x, menu.BuildButton.worldBound.center.x, 1f, "Build is centred");
            Assert.AreEqual(safe.yMax - 24f, menu.BuildButton.worldBound.yMax, 1f, "space-6 from the bottom of the safe area");
            Capture(texture, "hud-build-closed");

            Click(menu.BuildButton);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(menu.IsOpen);

            // The tow-lift tool from the tow-lifts change registers for Lifts; Slopes and Accommodation have no tool yet.
            Assert.IsTrue(menu.TileOf(BuildCategory.Lifts).enabledSelf, "Lifts has the tow-lift tool");
            foreach (var category in new[] { BuildCategory.Slopes, BuildCategory.Accommodation })
            {
                var tile = menu.TileOf(category);
                Assert.IsFalse(tile.enabledSelf, category + " is disabled");
                var soon = tile.Q<Label>(className: "build-tile__soon");
                Assert.AreEqual(BuildMenuController.ComingSoon, soon.text);
                Assert.IsTrue(IsShown(soon), category + " shows Coming soon");
            }

            Assert.IsFalse(IsShown(menu.TileOf(BuildCategory.Lifts).Q<Label>(className: "build-tile__soon")));
            Capture(texture, "hud-build-open");
        }
    }
}
