using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The HUD switches to its Night token colours in the same frame (spec game-hud; game-player-hud 3.3).</summary>
    public sealed class HudThemeTests : HudFixture
    {
        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        [UnityTest]
        public IEnumerator NightTheme_SwitchesPill_Line_AndBuildButton_InTheSameFrame()
        {
            yield return NewGame();
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "Details.");
            yield return new WaitForSecondsRealtime(0.35f);

            var pill = Hud.MoneyPill.Q(className: "hud-pill__body");
            var line = Hud.Drawer.LineButton;
            var build = GameUi.BuildMenu.BuildButton;
            Assert.AreEqual(Hex("#eaf3fc"), pill.resolvedStyle.backgroundColor, "Day surface-200");
            Assert.AreEqual(Hex("#e07a1f"), line.resolvedStyle.backgroundColor, "Day ember");
            Assert.AreEqual(Hex("#eaf3fc"), build.resolvedStyle.backgroundColor, "Day surface-200");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return null; // one frame: style resolution runs once for the whole panel

            Assert.AreEqual(Hex("#12263f"), pill.resolvedStyle.backgroundColor, "Night surface-200 on the pill");
            Assert.AreEqual(Hex("#f08c32"), line.resolvedStyle.backgroundColor, "Night ember on the line");
            Assert.AreEqual(Hex("#12263f"), build.resolvedStyle.backgroundColor, "Night surface-200 on Build");
            Assert.AreEqual(Hex("#e4eefa"), Hud.Money.Value.Label.resolvedStyle.color, "Night ink on the figure");
        }
    }
}
