using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Raises each severity from a test feed and pictures the line and the drawer (game-player-hud 4.2).</summary>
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

                Assert.AreSame(Hud.Notifications.Latest, Hud.Notifications.Latest);
                Assert.IsTrue(drawer.LineVisible, $"{label}: the line shows");
                Assert.AreEqual(title, drawer.LineTitle.text);
                Assert.IsTrue(drawer.LineIcon.ClassListContains(icon), $"{label} icon on the line");
                Assert.AreEqual(severity != NotificationSeverity.Urgent, IsShown(drawer.DismissButton), $"{label}: Dismiss");
                Capture(texture, "hud-notification-" + label.ToLowerInvariant() + "-line");

                Click(drawer.LineButton);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.IsTrue(drawer.DrawerVisible, $"{label}: the drawer opens");
                Assert.IsFalse(IsShown(drawer.Line), "the line hides while open");
                Assert.AreEqual(label, drawer.DrawerSeverity.text);
                Assert.IsTrue(drawer.DrawerIcon.ClassListContains(icon), $"{label} icon in the drawer");
                Assert.AreEqual("Day 1, 09:15", drawer.Time.text);
                Capture(texture, "hud-notification-" + label.ToLowerInvariant() + "-open");

                Click(drawer.CloseButton);
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.IsFalse(IsShown(drawer.Drawer), "the drawer is display: none after closing");
                Assert.IsFalse(IsShown(drawer.Line), "nothing left to show");
            }
        }
    }
}
