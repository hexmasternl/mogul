using System;
using System.Collections.Generic;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// What a details panel shows for one selected object (game-play-lift-maintenance design §6). A content builds its
    /// elements once in <see cref="Root"/> and refreshes them from the game in <see cref="Refresh"/>, which the panel
    /// calls every frame it is open. New object kinds add an implementation and register a factory with
    /// <see cref="DetailsPanel.Register"/>.
    /// </summary>
    public interface IDetailsContent
    {
        /// <summary>The header text (the object's name or type).</summary>
        string Title { get; }

        /// <summary>The content's elements, put in the panel's scrolling body.</summary>
        VisualElement Root { get; }

        /// <summary>False once the object is gone: the panel closes.</summary>
        bool IsValid { get; }

        /// <summary>Reads the game again and updates the elements.</summary>
        void Refresh();
    }

    /// <summary>
    /// A small confirmation inside the details panel (design §6): a message with on-screen Confirm and Cancel. Cancel
    /// changes nothing. Reused by later destructive actions (demolition).
    /// </summary>
    public sealed class ConfirmDialog
    {
        public const string OpenClass = "details-confirm--open";

        private Action _onConfirm;

        public ConfirmDialog(VisualElement root)
        {
            Root = root;
            Message = root.Q<Label>("details-confirm-message");
            ConfirmButton = root.Q<Button>("details-confirm-ok");
            CancelButton = root.Q<Button>("details-confirm-cancel");
            ConfirmButton.clicked += Confirm;
            CancelButton.clicked += Cancel;
        }

        public VisualElement Root { get; }

        public Label Message { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        public bool IsOpen => Root.ClassListContains(OpenClass);

        /// <summary>Asks <paramref name="message"/>; <paramref name="onConfirm"/> runs only on Confirm.</summary>
        public void Ask(string message, string confirmLabel, Action onConfirm) => Ask(message, confirmLabel, onConfirm, null);

        /// <summary>
        /// Asks <paramref name="message"/>; when <paramref name="blockedReason"/> is set, Confirm is disabled and the
        /// reason is shown under the message (game-play-structure-details design §5: an unaffordable option).
        /// </summary>
        public void Ask(string message, string confirmLabel, Action onConfirm, string blockedReason)
        {
            _onConfirm = onConfirm;
            BlockedReason = blockedReason;
            Message.text = blockedReason == null ? message : message + "\n" + blockedReason;
            ConfirmButton.text = confirmLabel;
            ConfirmButton.SetEnabled(blockedReason == null);
            Root.AddToClassList(OpenClass);
        }

        /// <summary>Why Confirm is disabled; null when it is enabled.</summary>
        public string BlockedReason { get; private set; }

        public void Confirm()
        {
            if (BlockedReason != null)
            {
                return;
            }

            var action = _onConfirm;
            Close();
            action?.Invoke();
        }

        public void Cancel() => Close();

        private void Close()
        {
            _onConfirm = null;
            BlockedReason = null;
            ConfirmButton.SetEnabled(true);
            Root.RemoveFromClassList(OpenClass);
        }
    }

    /// <summary>
    /// The details panel (object-details-panel spec): opened by selecting an object in the world, anchored to the right
    /// screen edge between the top HUD row and the bottom bar and left of the camera controls, with a close button and
    /// Escape (through <see cref="NavigationCancelEvent"/>) to close. Contents come from factories per
    /// <see cref="SelectionKind"/>.
    /// </summary>
    public sealed class DetailsPanel
    {
        public const string InstanceName = "details-instance";
        public const string HiddenClass = "hud--hidden";

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        /// <summary>The panel's widest (px); narrower when the window is.</summary>
        public const float MaxWidth = 340f;

        private readonly Dictionary<SelectionKind, Func<int, IDetailsContent>> _factories = new Dictionary<SelectionKind, Func<int, IDetailsContent>>();
        private readonly VisualElement _hud;

        public DetailsPanel(VisualElement hudRoot)
        {
            _hud = hudRoot;
            Container = hudRoot.Q(InstanceName);
            Frame = Container.Q("details-frame");
            Panel = Container.Q("details-panel");
            Title = Container.Q<Label>("details-title");
            CloseButton = Container.Q<Button>("details-close");
            Body = Container.Q<ScrollView>("details-body");
            Confirm = new ConfirmDialog(Container.Q("details-confirm"));
            Container.pickingMode = PickingMode.Ignore;
            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Hide();
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Label Title { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public ConfirmDialog Confirm { get; }

        /// <summary>The content shown; null when closed.</summary>
        public IDetailsContent Content { get; private set; }

        public bool IsOpen => Content != null;

        public event Action Opened;

        public event Action Closed;

        /// <summary>Makes selecting an object of <paramref name="kind"/> open the content <paramref name="factory"/> makes for its id (null: nothing).</summary>
        public void Register(SelectionKind kind, Func<int, IDetailsContent> factory) => _factories[kind] = factory;

        /// <summary>Shows the content for <paramref name="target"/>; false when no factory makes one.</summary>
        public bool ShowFor(SelectionTarget target)
        {
            var content = _factories.TryGetValue(target.Kind, out var factory) ? factory(target.Id) : null;
            if (content == null)
            {
                return false;
            }

            Show(content);
            return true;
        }

        /// <summary>Shows <paramref name="content"/>, replacing what was shown.</summary>
        public void Show(IDetailsContent content)
        {
            Confirm.Cancel();
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Body.Clear();
            Body.Add(content.Root);
            content.Refresh();
            Title.text = content.Title;
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Layout();
            Panel.Focus();
            Opened?.Invoke();
        }

        /// <summary>Closes the panel and clears the selection.</summary>
        public void Close()
        {
            if (Content == null)
            {
                return;
            }

            Hide();
            WorldSelectionHub.Clear();
            Closed?.Invoke();
        }

        /// <summary>Refreshes the open content (every frame); closes when its object is gone.</summary>
        public void Tick()
        {
            if (Content == null)
            {
                return;
            }

            if (!Content.IsValid)
            {
                Close();
                return;
            }

            Content.Refresh();
            Title.text = Content.Title;
        }

        private void Hide()
        {
            Confirm.Cancel();
            Content = null;
            Body.Clear();
            Container.style.display = DisplayStyle.None;
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            if (Confirm.IsOpen)
            {
                Confirm.Cancel();
            }
            else
            {
                Close();
            }
        }

        /// <summary>
        /// Keeps the panel below the top HUD row (pills and notification line), above the bottom bar and the debug
        /// toggles, and left of the camera controls, at any window shape and UI scale.
        /// </summary>
        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = area.yMin + 24f;
            var bottom = area.yMax - 24f;
            var right = area.xMax - 24f;
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"));
            bottom = Mathf.Min(bottom, Top("build"), Top("debug-stack"));
            // The camera controls' row: the compass toggle, plus the panel to its left while it is open (game-ui-hud-updates).
            var strip = _hud.Q(Mogul.UI.Game.CameraControlsPanel.StripName);
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            // The panel takes its height from its content up to the free space (game-ui-details-panel-design §2): only
            // the top is anchored, so the close button never moves when a block appears, and the body scrolls past the
            // maximum. Each value is assigned only when it changes, since this runs on every geometry change.
            var width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
            SetIfChanged(Frame.style.top, top - area.yMin, v => Frame.style.top = v);
            SetIfChanged(Frame.style.right, area.xMax - right, v => Frame.style.right = v);
            SetIfChanged(Frame.style.width, width, v => Frame.style.width = v);
            SetIfChanged(Frame.style.maxHeight, Mathf.Max(0f, bottom - top), v => Frame.style.maxHeight = v);
        }

        /// <summary>The panel's maximum height now: the free space between the top HUD row and the bottom bar.</summary>
        public float MaxHeight => Frame.style.maxHeight.keyword == StyleKeyword.Undefined ? Frame.style.maxHeight.value.value : float.NaN;

        private static void SetIfChanged(StyleLength current, float value, System.Action<float> set)
        {
            if (current.keyword != StyleKeyword.Undefined || !Mathf.Approximately(current.value.value, value))
            {
                set(value);
            }
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }
    }
}
