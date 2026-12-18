using System.Collections;
using Mogul.UI.Saving;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The modal message's answers (game-ui-hud-updates 3.3): a tap on the dimmed scrim answers the secondary button
    /// when there is one, Escape still answers it, one-answer messages keep their behaviour, and a busy message
    /// answers nothing. Run on the main menu's MessagePanel.
    /// </summary>
    public sealed class MessagePanelTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheScene() => LeaveToEmptyScene();

        private static MessagePanel Message => Menu.Message;

        private static void Escape()
        {
            using var cancel = NavigationCancelEvent.GetPooled();
            Message.Panel.SendEvent(cancel);
        }

        /// <summary>
        /// Taps (or clicks) the dimmed scrim near its top-left corner, outside the dialog: pointer events are picked by
        /// position, so a tap at the scrim's centre would land on the dialog.
        /// </summary>
        internal static void TapOutside(MessagePanel message, bool touch = true)
        {
            var at = message.Scrim.worldBound.min + new UnityEngine.Vector2(8f, 8f);
            if (touch)
            {
                var t = new UnityEngine.Touch { fingerId = 0, position = at, phase = UnityEngine.TouchPhase.Began };
                using (var down = PointerDownEvent.GetPooled(t))
                {
                    message.Scrim.SendEvent(down);
                }

                t.phase = UnityEngine.TouchPhase.Ended;
                using (var up = PointerUpEvent.GetPooled(t))
                {
                    message.Scrim.SendEvent(up);
                }

                return;
            }

            using (var down = PointerDownEvent.GetPooled(new UnityEngine.Event { type = UnityEngine.EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 }))
            {
                message.Scrim.SendEvent(down);
            }

            using (var up = PointerUpEvent.GetPooled(new UnityEngine.Event { type = UnityEngine.EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 }))
            {
                message.Scrim.SendEvent(up);
            }
        }

        [UnityTest]
        public IEnumerator TwoAnswers_ATapOnTheScrim_AnswersTheSecondary_ATapOnTheFrameDoesNot([Values(false, true)] bool touch)
        {
            Boot();
            yield return LoadMainMenu();
            var primary = 0;
            var secondary = 0;
            Message.Show("Title", "Text", "Yes", () => primary++, "No", () => secondary++);
            yield return null;

            Click(Message.Panel, touch);
            yield return null;
            Assert.IsTrue(Message.IsOpen, "a tap on the dialog itself answers nothing");

            TapOutside(Message, touch);
            yield return null;
            Assert.IsFalse(Message.IsOpen, "a tap outside closes it");
            Assert.AreEqual(0, primary);
            Assert.AreEqual(1, secondary, "with the secondary answer");
        }

        [UnityTest]
        public IEnumerator TwoAnswers_Escape_AnswersTheSecondary()
        {
            Boot();
            yield return LoadMainMenu();
            var secondary = 0;
            Message.Show("Title", "Text", "Yes", null, "No", () => secondary++);
            yield return null;
            Escape();
            yield return null;
            Assert.IsFalse(Message.IsOpen);
            Assert.AreEqual(1, secondary);
        }

        [UnityTest]
        public IEnumerator OneAnswer_TheScrimDoesNothing_EscapeStillCloses()
        {
            Boot();
            yield return LoadMainMenu();
            var answered = 0;
            Message.Show("Title", "Text", "OK", () => answered++);
            yield return null;

            TapOutside(Message);
            yield return null;
            Assert.IsTrue(Message.IsOpen, "a one-answer message stays open on a tap outside, as before");

            Escape();
            yield return null;
            Assert.IsFalse(Message.IsOpen, "Escape closes a one-answer message, as before");
            Assert.AreEqual(0, answered, "without answering OK");

            Message.Show("Title", "Text", "OK", () => answered++);
            yield return null;
            Click(Message.PrimaryButton, touch: true);
            yield return null;
            Assert.IsFalse(Message.IsOpen);
            Assert.AreEqual(1, answered, "OK answers");
        }

        [UnityTest]
        public IEnumerator Busy_AnswersNothing_UntilTheNextMessage()
        {
            Boot();
            yield return LoadMainMenu();
            var answers = 0;
            Message.Show("Title", "Text", "Yes", () => answers++, "No", () => answers++);
            Message.ShowBusy(SavedTexts.Saving);
            yield return null;
            Assert.AreEqual(SavedTexts.Saving, Message.PrimaryButton.text);
            Assert.IsFalse(Message.PrimaryButton.enabledSelf);
            Assert.IsFalse(Message.SecondaryButton.enabledSelf);

            TapOutside(Message);
            Escape();
            yield return null;
            Assert.IsTrue(Message.IsOpen, "a busy message stays");
            Assert.AreEqual(0, answers);

            Message.Show("Again", "Text", "Yes", () => answers++, "No", null);
            yield return null;
            Assert.IsTrue(Message.PrimaryButton.enabledSelf, "the next message can be answered");
            Click(Message.PrimaryButton, touch: true);
            yield return null;
            Assert.AreEqual(1, answers);
        }
    }
}
