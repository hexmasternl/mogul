using System.Collections;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>Show me on a notification with a place (game-play-visitor-spawning 7.1).</summary>
    public sealed class ShowMeTests : HudFixture
    {
        private static long _id = 9_000_000;

        private static Notification Raise(float2? place)
        {
            var notification = new Notification(_id++, NotificationSeverity.Warning, "Guests find the Hotel 1 too expensive", "Lower the price.", 0,
                place);
            Hud.Notifications.Add(notification);
            return notification;
        }

        [UnityTest]
        public IEnumerator ShowMe_CentresThePlace_AndMarksTheNotificationRead()
        {
            yield return NewGame();
            var camera = CameraControls.Current;
            Assert.IsNotNull(camera);
            var place = camera.TargetView.Focus + new float2(120f, -80f);
            var notification = Raise(place);
            yield return new UnityEngine.WaitForSecondsRealtime(0.5f); // the pill's entry animation
            Click(Hud.Drawer.Pill.TitleButton);
            yield return Frames(2);
            Assert.IsTrue(Hud.Notifications.IsOpen);
            var button = Hud.Drawer.ShowMeButton;
            Assert.AreEqual(DisplayStyle.Flex, button.resolvedStyle.display, "a notification with a place offers Show me");
            Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, "width");
            Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, "height");

            Click(button);
            yield return Frames(30);
            Assert.Less(math.distance(camera.TargetView.Focus, place), 1f, "the camera is centred on the place");
            Assert.IsTrue(Hud.Notifications.IsRead(notification), "the notification is read");
            Assert.IsFalse(Hud.Notifications.IsOpen);
        }

        [UnityTest]
        public IEnumerator ANotificationWithoutAPlace_HasNoShowMe()
        {
            yield return NewGame();
            Raise(null);
            yield return new UnityEngine.WaitForSecondsRealtime(0.5f); // the pill's entry animation
            Click(Hud.Drawer.Pill.TitleButton);
            yield return Frames(2);
            Assert.IsTrue(Hud.Notifications.IsOpen);
            Assert.AreEqual(DisplayStyle.None, Hud.Drawer.ShowMeButton.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator ARetextedMessage_UpdatesTheOpenDrawer()
        {
            yield return NewGame();
            var notification = Raise(new float2(100f, 100f));
            yield return new UnityEngine.WaitForSecondsRealtime(0.5f); // the pill's entry animation
            Click(Hud.Drawer.Pill.TitleButton);
            yield return Frames(2);
            notification.Retext("12 visitors are stuck here.");
            Assert.AreEqual("12 visitors are stuck here.", Hud.Drawer.Message.text);
        }
    }
}
