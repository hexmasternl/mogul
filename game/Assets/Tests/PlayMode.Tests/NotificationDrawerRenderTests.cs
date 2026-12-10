using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Raises each severity from a test feed and pictures the pill and the drawer (game-player-hud 4.2).</summary>
    public sealed class NotificationDrawerRenderTests : HudFixture
    {
        [UnityTest]
        public IEnumerator EachSeverity_ShowsItsIconAndLabel_CollapsedAndOpen()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            var drawer = Hud.Drawer;

            var cases = new (NotificationSeverity Severity, string Title, string Label, string Icon)[]
            {
                (NotificationSeverity.Info, "Dorfbahn reopened", "Info", "hud-icon--info"),
                (NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "Warning", "hud-icon--warning"),
                (NotificationSeverity.Urgent, "Skier injured on Talabfahrt", "Urgent", "hud-icon--urgent"),
            };

            foreach (var (severity, title, label, icon) in cases)
            {
                feed.Raise(severity, title, title + ". " + string.Concat(System.Linq.Enumerable.Repeat(
                    "The queue at the valley station keeps growing while the lift runs at half speed. ", 3)), 9 * 3600 + 15 * 60);
                yield return new WaitForSecondsRealtime(0.3f);

                Assert.IsTrue(drawer.Pill.Visible, $"{label}: the pill shows");
                Assert.IsTrue(drawer.Pill.IsTakeover, $"{label}: it takes over the pill");
                Assert.AreEqual(title, drawer.Pill.Label.text);
                Assert.IsTrue(drawer.Pill.Icon.ClassListContains(icon), $"{label} icon on the pill");
                Assert.IsTrue(IsShown(drawer.Pill.OkButton), $"{label}: OK");
                Capture(texture, "hud-notification-" + label.ToLowerInvariant() + "-pill");

                Click(drawer.Pill.TitleButton);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.IsTrue(drawer.DrawerVisible, $"{label}: the drawer opens");
                Assert.IsFalse(drawer.Pill.IsTakeover, "opening ends the takeover");
                Assert.AreEqual(label, drawer.DrawerSeverity.text);
                Assert.IsTrue(drawer.DrawerIcon.ClassListContains(icon), $"{label} icon in the drawer");
                Assert.AreEqual("Day 1, 09:15", drawer.Time.text);
                Capture(texture, "hud-notification-" + label.ToLowerInvariant() + "-open");

                Click(drawer.CloseButton);
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.IsFalse(IsShown(drawer.Drawer), "the drawer is display: none after closing");
                Assert.AreEqual("No new notifications", drawer.Pill.Label.text, "the pill stays, with nothing unread");
            }
        }
    }
}
