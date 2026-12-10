using System.Collections;
using System.IO;
using Mogul.Simulation.Milestones;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Goals pill with its unclaimed badge (game-play-milestones task 4.1).</summary>
    public sealed class GoalsPillTests : HudFixture
    {
        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        [UnityTest]
        public IEnumerator GoalsPill_SitsRightOfTheMoneyPill_At1920x1080_WithA44PxHitTarget()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            var money = Hud.MoneyPill.worldBound;
            var goals = Hud.GoalsPill.worldBound;
            Assert.AreEqual(money.xMax + 8f, goals.xMin, 0.5f, "directly right of the money pill (space-2 gap)");
            Assert.AreEqual(money.yMin, goals.yMin, 0.5f, "on the same row");
            Assert.GreaterOrEqual(goals.width, 44f);
            Assert.GreaterOrEqual(goals.height, 44f);
            Assert.Less(goals.xMax, HudRoot.Q("resort-pill").worldBound.xMin, "left of the Resort pill");
            Assert.Less(goals.yMax, GameUi.SpeedControls.Root.worldBound.yMin + 0.5f, "the speed controls stay below");
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Badge_ShowsTwo_WithTwoUnclaimed_AndHides_WithNone()
        {
            yield return NewGame();
            var goals = Hud.Goals;
            Assert.IsFalse(goals.BadgeVisible, "nothing to claim in a new game");
            Assert.IsFalse(IsShown(goals.Badge));

            GameUi.Game.Milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            GameUi.Game.Milestones.DebugComplete(MilestoneCatalogue.FirstSlopeId);
            yield return Frames(2);
            Assert.IsTrue(IsShown(goals.Badge));
            Assert.AreEqual("2", goals.Badge.text);

            GameUi.Game.Milestones.Claim(MilestoneCatalogue.FirstLiftId);
            GameUi.Game.Milestones.Claim(MilestoneCatalogue.FirstSlopeId);
            yield return Frames(2);
            Assert.IsFalse(IsShown(goals.Badge), "hidden when nothing waits");
        }

        [UnityTest]
        public IEnumerator Hover_ChangesNothing()
        {
            yield return NewGame();
            var body = Hud.GoalsPill.Q(className: "hud-pill__body");
            var before = body.resolvedStyle.backgroundColor;
            var border = body.resolvedStyle.borderTopColor;
            using (var enter = PointerEnterEvent.GetPooled())
            {
                enter.target = Hud.GoalsPill;
                Hud.GoalsPill.SendEvent(enter);
            }

            yield return Frames(2);
            Assert.AreEqual(before, body.resolvedStyle.backgroundColor);
            Assert.AreEqual(border, body.resolvedStyle.borderTopColor);
            var uss = File.ReadAllText(Path.Combine(Application.dataPath, "Mogul/UI/Game/GameHud.uss"));
            StringAssert.DoesNotContain("goals-pill:hover", uss, "no hover-only state");
        }

        [UnityTest]
        public IEnumerator NightTheme_UsesTheNightPillAndBadgeColours()
        {
            yield return NewGame();
            GameUi.Game.Milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            var body = Hud.GoalsPill.Q(className: "hud-pill__body");
            yield return Frames(2);
            Assert.AreEqual(Hex("#eaf3fc"), body.resolvedStyle.backgroundColor, "Day surface-200");
            Assert.AreEqual(Hex("#1f5fa8"), Hud.Goals.Badge.resolvedStyle.backgroundColor, "Day brand");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return null;
            Assert.AreEqual(Hex("#12263f"), body.resolvedStyle.backgroundColor, "Night surface-200");
            Assert.AreEqual(Hex("#5aa2e6"), Hud.Goals.Badge.resolvedStyle.backgroundColor, "Night brand");
        }
    }
}
