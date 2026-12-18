using System;
using System.Collections.Generic;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.UI.Details;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Staff panel (staff-panel spec, game-play-mechanic-pool design §4), opened from Staff in the Resort menu, a
    /// mogul warning's Open Staff and a garage's Manage mechanics. Its Mechanics section shows "3 / 8 mechanics", the
    /// wage per mechanic and in total, "Groomers: 4 · drivers last night: 3" and every mechanic with home garage and
    /// activity, a Hire mechanic button (disabled with its reason) and a Dismiss per mechanic asking for Confirm or
    /// Cancel. Anchored to the left screen edge; built in code inside its HUD instance, closed by its Close button, a
    /// tap outside it or Escape. While open it refreshes twice a second.
    /// </summary>
    public sealed class StaffPanel
    {
        public const string EntryId = "staff";
        public const string EntryLabel = "Staff";

        /// <summary>A person figure: the HUD has no separate staff icon yet.</summary>
        public const string IconClass = "hud-icon--skier";

        public const string InstanceName = "staff-instance";
        public const string HiddenClass = "hud--hidden";
        public const int RefreshIntervalMs = 500;
        public const float MaxWidth = 440f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _list;
        private readonly List<(int Id, Label Home, Label Activity, Button Dismiss, Label Note)> _rows = new List<(int, Label, Label, Button, Label)>();
        private IVisualElementScheduledItem _timer;

        /// <param name="container">The panel's HUD instance (<see cref="InstanceName"/>), filling the popup layer.</param>
        /// <param name="session">The running game.</param>
        public StaffPanel(VisualElement container, Func<GameSession> session)
        {
            _session = session;
            Container = container;
            Frame = new VisualElement { name = "staff-frame" };
            Frame.AddToClassList("panel-frame");
            Frame.AddToClassList("staff");
            Panel = new VisualElement { name = "staff-panel", focusable = true };
            Panel.AddToClassList("panel");
            Panel.AddToClassList("staff__panel");
            var header = new VisualElement();
            header.AddToClassList("panel__title-bar");
            header.AddToClassList("staff__header");
            var title = new Label("Staff") { name = "staff-title", pickingMode = PickingMode.Ignore };
            title.AddToClassList("h2");
            title.AddToClassList("panel__title");
            title.AddToClassList("staff__title");
            CloseButton = new Button(Close) { name = "staff-close", text = "✕" };
            CloseButton.AddToClassList("mogul-button");
            CloseButton.AddToClassList("details-panel__close");
            header.Add(title);
            header.Add(CloseButton);
            Body = new ScrollView { name = "staff-body" };
            Body.AddToClassList("panel__body");
            Body.AddToClassList("staff__body");
            DetailsRows.Section(Body, "Mechanics");
            CountLabel = DetailsRows.Row(Body, "Mechanics", "staff-mechanic-count");
            WageLabel = DetailsRows.Row(Body, "Wage", "staff-wage");
            GroomersLabel = new Label { name = "staff-groomers", pickingMode = PickingMode.Ignore };
            GroomersLabel.AddToClassList("body");
            GroomersLabel.AddToClassList("staff__line");
            Body.Add(GroomersLabel);
            _list = new VisualElement { name = "staff-mechanics" };
            Body.Add(_list);
            EmptyLabel = new Label("No mechanics yet") { name = "staff-no-mechanics", pickingMode = PickingMode.Ignore };
            EmptyLabel.AddToClassList("label");
            EmptyLabel.AddToClassList("details-panel__key");
            HireButton = DetailsRows.WideButton(Body, "Hire mechanic", "staff-hire", Hire);
            HireButton.AddToClassList("details-panel__control");
            HireNote = new Label { name = "staff-hire-note", pickingMode = PickingMode.Ignore };
            HireNote.AddToClassList("caption");
            HireNote.AddToClassList("staff__note");
            Body.Add(HireNote);
            var confirmRoot = new VisualElement { name = "staff-confirm" };
            confirmRoot.AddToClassList("details-confirm");
            var message = new Label { name = "details-confirm-message", pickingMode = PickingMode.Ignore };
            message.AddToClassList("body");
            message.AddToClassList("details-confirm__message");
            var buttons = new VisualElement();
            buttons.AddToClassList("details-confirm__buttons");
            var cancel = new Button { name = "details-confirm-cancel", text = "Cancel" };
            var ok = new Button { name = "details-confirm-ok", text = "Confirm" };
            foreach (var b in new[] { cancel, ok })
            {
                b.AddToClassList("mogul-button");
                b.AddToClassList("details-panel__control");
                buttons.Add(b);
            }

            confirmRoot.Add(message);
            confirmRoot.Add(buttons);
            Panel.Add(header);
            Panel.Add(Body);
            Panel.Add(confirmRoot);
            Frame.Add(Panel);
            Container.Add(Frame);
            Confirm = new ConfirmDialog(confirmRoot);
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        /// <summary>"3 / 8 mechanics".</summary>
        public Label CountLabel { get; }

        /// <summary>"Tl 230 per mechanic per day · Tl 690 per day".</summary>
        public Label WageLabel { get; }

        /// <summary>"Groomers: 4 · drivers last night: 3".</summary>
        public Label GroomersLabel { get; }

        public Label EmptyLabel { get; }

        public Button HireButton { get; }

        /// <summary>Why Hire mechanic is disabled; empty and hidden when it is enabled.</summary>
        public Label HireNote { get; }

        /// <summary>The Confirm / Cancel question for Dismiss.</summary>
        public ConfirmDialog Confirm { get; }

        public bool IsOpen { get; private set; }

        public event Action Opened;

        public event Action Closed;

        public int RowCount => _rows.Count;

        /// <summary>The mechanic ids listed, in order.</summary>
        public IEnumerable<int> MechanicIds
        {
            get
            {
                foreach (var r in _rows)
                {
                    yield return r.Id;
                }
            }
        }

        public Label ActivityOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Activity;

        public Label HomeOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Home;

        public Button DismissOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Dismiss;

        /// <summary>"Driving tonight" under a disabled Dismiss; empty otherwise.</summary>
        public Label DismissNoteOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Note;

        public static string CountText(int count, int cap) => count + " / " + cap + " mechanics";

        public static string WageText(long perMechanic, long total) =>
            HudFormat.Taler(perMechanic) + " per mechanic per day · " + HudFormat.Taler(total) + " per day";

        public static string GroomersText(int groomers, int drivers) => "Groomers: " + groomers + " · drivers last night: " + drivers;

        public void Open()
        {
            if (IsOpen || _session() == null)
            {
                return;
            }

            IsOpen = true;
            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Layout();
            Panel.Focus();
            _timer = Container.schedule.Execute(Refresh).Every(RefreshIntervalMs);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Confirm.Cancel();
            _timer?.Pause();
            _timer = null;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Shows the pool as it is now.</summary>
        public void Refresh()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            var pool = session.Mechanics;
            CountLabel.text = CountText(pool.Count, pool.Cap);
            WageLabel.text = WageText(pool.WagePerDayTaler, pool.TotalWagePerDayTaler);
            GroomersLabel.text = GroomersText(session.Grooming.Fleet().Count, session.Grooming.DriversLastNight);
            var blocked = pool.HireBlockedText;
            HireButton.SetEnabled(blocked == null);
            HireNote.text = blocked ?? string.Empty;
            HireNote.style.display = blocked == null ? DisplayStyle.None : DisplayStyle.Flex;
            SyncRows(pool);
            foreach (var (id, home, activity, dismiss, note) in _rows)
            {
                var m = pool.Find(id);
                if (m == null)
                {
                    continue;
                }

                home.text = session.ServiceBuildings.Find(m.GarageId)?.Design.Name + " " + m.GarageId;
                activity.text = GarageDetailsContent.ActivityText(session, m);
                var why = pool.DismissBlockedText(id);
                dismiss.SetEnabled(why == null);
                note.text = why ?? string.Empty;
                note.style.display = why == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>What Hire mechanic does.</summary>
        public void Hire()
        {
            var session = _session();
            if (session != null)
            {
                new HireMechanicCommand().Execute(session);
                Refresh();
            }
        }

        /// <summary>What a Dismiss button does: asks for Confirm or Cancel.</summary>
        public void AskDismiss(int mechanicId) =>
            Confirm.Ask("Dismiss mechanic " + mechanicId + "? They leave at once with their snowmobile.", "Dismiss", () =>
            {
                var session = _session();
                if (session != null)
                {
                    new DismissMechanicCommand(mechanicId).Execute(session);
                    Refresh();
                }
            });

        private void SyncRows(MechanicPool pool)
        {
            var mechanics = pool.All;
            var same = mechanics.Count == _rows.Count;
            for (var i = 0; same && i < mechanics.Count; i++)
            {
                same = mechanics[i].Id == _rows[i].Id;
            }

            if (same && (mechanics.Count > 0 || EmptyLabel.parent == _list))
            {
                return;
            }

            _list.Clear();
            _rows.Clear();
            if (mechanics.Count == 0)
            {
                _list.Add(EmptyLabel);
            }

            foreach (var m in mechanics)
            {
                var id = m.Id;
                var row = new VisualElement { name = "staff-mechanic-" + id, pickingMode = PickingMode.Ignore };
                row.AddToClassList(DetailsRows.RowClass);
                row.AddToClassList(DetailsRows.ControlRowClass); // holds the Dismiss button
                row.AddToClassList("staff__row");
                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.style.flexShrink = 1;
                text.style.flexGrow = 1;
                var name = new Label(MechanicPool.NameOf(m)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("details-panel__value");
                var home = new Label { name = "staff-mechanic-home-" + id, pickingMode = PickingMode.Ignore };
                home.AddToClassList("caption");
                home.AddToClassList("details-panel__key");
                var activity = new Label { name = "staff-mechanic-activity-" + id, pickingMode = PickingMode.Ignore };
                activity.AddToClassList("caption");
                activity.AddToClassList("details-panel__key");
                text.Add(name);
                text.Add(home);
                text.Add(activity);
                var side = new VisualElement { pickingMode = PickingMode.Ignore };
                var dismiss = new Button(() => AskDismiss(id)) { text = "Dismiss", name = "staff-mechanic-dismiss-" + id };
                dismiss.AddToClassList("mogul-button");
                dismiss.AddToClassList("details-panel__control");
                var note = new Label { name = "staff-mechanic-note-" + id, pickingMode = PickingMode.Ignore };
                note.AddToClassList("caption");
                note.AddToClassList("staff__note");
                side.Add(dismiss);
                side.Add(note);
                row.Add(text);
                row.Add(side);
                _list.Add(row);
                _rows.Add((id, home, activity, dismiss, note));
            }
        }

        private void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, area.width - 48f));
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }
    }
}
