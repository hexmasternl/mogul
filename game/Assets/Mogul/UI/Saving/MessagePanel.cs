using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Saving
{
    /// <summary>
    /// A modal message with a primary and an optional secondary answer (game-save-game): reachable by click, tap and
    /// keyboard (Enter answers the primary, Escape the secondary, or closes when there is only one answer). A tap on the
    /// dimmed scrim outside the frame answers the secondary when there is one; a one-answer message ignores it
    /// (game-ui-hud-updates design §4).
    /// </summary>
    public sealed class MessagePanel
    {
        private Action _onPrimary;
        private Action _onSecondary;

        public MessagePanel(VisualElement container)
        {
            Container = container ?? throw new ArgumentNullException(nameof(container));
            Scrim = container.Q("message-scrim");
            Panel = container.Q("message-panel");
            Title = container.Q<Label>("message-title");
            Text = container.Q<Label>("message-text");
            PrimaryButton = container.Q<Button>("message-primary");
            SecondaryButton = container.Q<Button>("message-secondary");
            PrimaryButton.clicked += () => Answer(_onPrimary);
            SecondaryButton.clicked += () => Answer(_onSecondary);
            Panel.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                Answer(_onPrimary);
                evt.StopPropagation();
            });
            Panel.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                Answer(_onSecondary);
                evt.StopPropagation();
            });
            Scrim.RegisterCallback<PointerDownEvent>(OnScrimPointerDown);
            Hide();
        }

        public VisualElement Container { get; }

        public VisualElement Scrim { get; }

        public VisualElement Panel { get; }

        public Label Title { get; }

        public Label Text { get; }

        public Button PrimaryButton { get; }

        public Button SecondaryButton { get; }

        public bool IsOpen { get; private set; }

        /// <summary>True while the message waits for work with its answers disabled (<see cref="ShowBusy"/>).</summary>
        public bool IsBusy { get; private set; }

        /// <summary>Whether the shown message has a secondary answer (which Escape and a tap on the scrim give).</summary>
        public bool HasSecondary { get; private set; }

        /// <summary>Shows the message; <paramref name="secondary"/> null gives one answer.</summary>
        public void Show(string title, string text, string primary, Action onPrimary, string secondary = null, Action onSecondary = null)
        {
            Title.text = title;
            Text.text = text;
            PrimaryButton.text = primary;
            _onPrimary = onPrimary;
            _onSecondary = onSecondary;
            HasSecondary = secondary != null;
            SecondaryButton.text = secondary ?? string.Empty;
            SecondaryButton.style.display = secondary == null ? DisplayStyle.None : DisplayStyle.Flex;
            SetBusy(false);
            Container.style.display = DisplayStyle.Flex;
            IsOpen = true;
            PrimaryButton.Focus();
        }

        /// <summary>
        /// Keeps the last message open with both answers disabled and <paramref name="primaryText"/> (such as
        /// "Saving…") on the primary button, until the next <see cref="Show"/> or <see cref="Hide"/> (game-ui-hud-updates design §4).
        /// </summary>
        public void ShowBusy(string primaryText)
        {
            PrimaryButton.text = primaryText;
            SetBusy(true);
            Container.style.display = DisplayStyle.Flex;
            IsOpen = true;
        }

        public void Hide()
        {
            Container.style.display = DisplayStyle.None;
            IsOpen = false;
            SetBusy(false);
        }

        private void SetBusy(bool busy)
        {
            IsBusy = busy;
            PrimaryButton.SetEnabled(!busy);
            SecondaryButton.SetEnabled(!busy);
        }

        /// <summary>
        /// A press on the dimmed area outside the frame: the secondary answer when there is one; a one-answer message
        /// stays open (game-ui-hud-updates design §4). Presses never reach the world below.
        /// </summary>
        private void OnScrimPointerDown(PointerDownEvent evt)
        {
            evt.StopPropagation();
            if (evt.target == Scrim && HasSecondary)
            {
                Answer(_onSecondary);
            }
        }

        private void Answer(Action action)
        {
            if (!IsOpen || IsBusy)
            {
                return;
            }

            Hide();
            action?.Invoke();
        }
    }
}
