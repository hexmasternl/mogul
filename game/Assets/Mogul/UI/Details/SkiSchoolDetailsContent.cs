using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A ski school's details (game-play-ski-school-lessons design §8): instructors N of 10 with Hire instructor
    /// (disabled at 10) and Dismiss (disabled at 3, confirmed through the panel's <see cref="ConfirmDialog"/>), the wage
    /// per instructor per day, the three lesson prices with − / field / + (step Tl 5, clamped 0–999, one price for every
    /// ski school), today's sessions with their busy instructors, pupils, refusals and the lesson income today and this
    /// season. The facts block shows the running cost, wages included. Refreshes while open.
    /// </summary>
    public sealed class SkiSchoolDetailsContent : IDetailsContent
    {
        private static readonly LessonType[] Types = { LessonType.KidsGroup, LessonType.AdultGroup, LessonType.Private };

        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;
        private readonly Dictionary<LessonType, PriceRow> _prices = new Dictionary<LessonType, PriceRow>();

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public SkiSchoolDetailsContent(Func<GameSession> session, int schoolId, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            SchoolId = schoolId;
            Root = new VisualElement { name = "ski-school-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.SkiSchool, schoolId), true);
            Facts = new StructureFactsBlock(Root, new StructureRef(StructureKind.SkiSchool, schoolId));
            InstructorsLabel = DetailsRows.Row(Root, "Instructors", "ski-school-instructors");
            WageLabel = DetailsRows.Row(Root, "Wage per instructor", "ski-school-wage");
            HireButton = DetailsRows.WideButton(Root, "Hire instructor", "ski-school-hire", Hire);
            DismissButton = DetailsRows.WideButton(Root, "Dismiss instructor", "ski-school-dismiss", AskDismiss);
            foreach (var b in new[] { HireButton, DismissButton })
            {
                b.style.minHeight = 48;
            }

            DetailsRows.Section(Root, "Lesson prices");
            foreach (var type in Types)
            {
                _prices[type] = new PriceRow(this, type);
            }

            var note = new Label("Lesson prices apply to every ski school.") { name = "ski-school-price-note", pickingMode = PickingMode.Ignore };
            note.AddToClassList("body");
            Root.Add(note);

            DetailsRows.Section(Root, "Today");
            SessionsLabel = DetailsRows.Row(Root, "Sessions", "ski-school-sessions");
            PupilsLabel = DetailsRows.Row(Root, "Pupils", "ski-school-pupils");
            RefusalsLabel = DetailsRows.Row(Root, "Refused", "ski-school-refusals");
            IncomeTodayLabel = DetailsRows.Row(Root, "Lesson income today", "ski-school-income-today");
            IncomeSeasonLabel = DetailsRows.Row(Root, "Lesson income this season", "ski-school-income-season");
        }

        public int SchoolId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label InstructorsLabel { get; }

        public Label WageLabel { get; }

        public Button HireButton { get; }

        public Button DismissButton { get; }

        public Label SessionsLabel { get; }

        public Label PupilsLabel { get; }

        public Label RefusalsLabel { get; }

        public Label IncomeTodayLabel { get; }

        public Label IncomeSeasonLabel { get; }

        public string Title => "Ski school";

        public bool IsValid => School != null;

        private BuiltSkiSchool School => _session()?.SkiSchools.Find(SchoolId);

        public Button MinusOf(LessonType type) => _prices[type].Minus;

        public Button PlusOf(LessonType type) => _prices[type].Plus;

        public TextField FieldOf(LessonType type) => _prices[type].Field;

        /// <summary>The price shown for <paramref name="type"/>.</summary>
        public int PriceOf(LessonType type) => _prices[type].Shown;

        public void Refresh()
        {
            var session = _session();
            var school = School;
            if (school == null)
            {
                return;
            }

            Facts.Refresh(session);
            var visitors = session.Visitors;
            InstructorsLabel.text = school.Instructors + " of " + SkiSchoolCatalogue.MaxInstructors;
            WageLabel.text = HudFormat.Taler(visitors.InstructorWagePerDayTaler) + " per day in the season";
            HireButton.SetEnabled(school.Instructors < SkiSchoolCatalogue.MaxInstructors);
            DismissButton.SetEnabled(school.Instructors > SkiSchoolCatalogue.MinInstructors);

            var sessions = new StringBuilder();
            foreach (var s in visitors.LessonSessions)
            {
                if (s.SchoolId != SchoolId)
                {
                    continue;
                }

                if (sessions.Length > 0)
                {
                    sessions.Append(", ");
                }

                sessions.Append(s.Slot == 0 ? "Morning" : "Afternoon").Append(' ')
                    .Append(s.Groups.Count).Append(" of ").Append(school.Instructors).Append(" busy");
                if (s.Ended)
                {
                    sessions.Append(" (done)");
                }
            }

            SessionsLabel.text = sessions.Length > 0 ? sessions.ToString() : "None";
            var figures = visitors.LessonFiguresOf(SchoolId);
            PupilsLabel.text = (figures?.Pupils ?? 0).ToString(CultureInfo.InvariantCulture);
            RefusalsLabel.text = (figures?.RefusedPrice ?? 0) + " on price, " + (figures?.RefusedFull ?? 0) + " full";
            var key = new StructureRef(StructureKind.SkiSchool, SchoolId);
            visitors.Income.BySchoolToday.TryGetValue(key, out var today);
            visitors.Income.BySchoolSeason.TryGetValue(key, out var season);
            IncomeTodayLabel.text = HudFormat.Taler(today);
            IncomeSeasonLabel.text = HudFormat.Taler(season);

            foreach (var row in _prices.Values)
            {
                if (row.Field.focusController?.focusedElement != row.Field)
                {
                    row.Show(visitors.LessonPrices[row.Type]);
                }
            }
        }

        /// <summary>Sets the price of <paramref name="type"/> (clamped to 0–999) for every ski school and shows it.</summary>
        public void SetPrice(LessonType type, int price)
        {
            var prices = _session()?.Visitors.LessonPrices;
            if (prices != null)
            {
                prices[type] = price;
                _prices[type].Show(prices[type]);
            }
            else
            {
                _prices[type].Show(Math.Max(0, Math.Min(LessonPrices.MaxPrice, price)));
            }
        }

        /// <summary>What a tap on Hire instructor does.</summary>
        public void Hire()
        {
            var session = _session();
            if (session != null)
            {
                new HireInstructorCommand(SchoolId).Execute(session);
                Refresh();
            }
        }

        /// <summary>What a tap on Dismiss instructor does: asks first.</summary>
        public void AskDismiss()
        {
            if (_confirm == null)
            {
                Dismiss();
                return;
            }

            _confirm.Ask("Dismiss an instructor? The school can then teach one group fewer per session.", "Dismiss", Dismiss);
        }

        private void Dismiss()
        {
            var session = _session();
            if (session != null)
            {
                new DismissInstructorCommand(SchoolId).Execute(session);
                Refresh();
            }
        }

        private static Button StepButton(string name, string text, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.width = 48;
            button.style.minWidth = 48;
            button.style.height = 48;
            button.style.minHeight = 48;
            return button;
        }

        /// <summary>One lesson type's price: name, − / field / +.</summary>
        private sealed class PriceRow
        {
            private readonly SkiSchoolDetailsContent _owner;

            public PriceRow(SkiSchoolDetailsContent owner, LessonType type)
            {
                _owner = owner;
                Type = type;
                var slug = type.ToString().ToLowerInvariant();
                var row = new VisualElement { name = "ski-school-price-" + slug, pickingMode = PickingMode.Ignore };
                row.AddToClassList(DetailsRows.RowClass);
                var key = new Label(LessonTypes.NameOf(type)) { pickingMode = PickingMode.Ignore };
                key.AddToClassList("body");
                key.AddToClassList("details-panel__key");
                var controls = new VisualElement { pickingMode = PickingMode.Ignore };
                controls.style.flexDirection = FlexDirection.Row;
                controls.style.alignItems = Align.Center;
                Minus = StepButton("ski-school-price-" + slug + "-minus", HudFormat.Minus, () => owner.SetPrice(type, Shown - LessonPrices.Step));
                Plus = StepButton("ski-school-price-" + slug + "-plus", "+", () => owner.SetPrice(type, Shown + LessonPrices.Step));
                Field = new TextField { name = "ski-school-price-" + slug + "-field", maxLength = 3 };
                Field.style.width = 64;
                Field.RegisterValueChangedCallback(evt => Typed(evt.newValue));
                controls.Add(Minus);
                controls.Add(Field);
                controls.Add(Plus);
                row.Add(key);
                row.Add(controls);
                owner.Root.Add(row);
                var prices = owner._session()?.Visitors.LessonPrices;
                Show(prices != null ? prices[type] : DefaultOf(type));
            }

            public LessonType Type { get; }

            public Button Minus { get; }

            public Button Plus { get; }

            public TextField Field { get; }

            public int Shown { get; private set; }

            public void Show(int price)
            {
                Shown = price;
                Field.SetValueWithoutNotify(price.ToString(CultureInfo.InvariantCulture));
            }

            private static int DefaultOf(LessonType type) => type switch
            {
                LessonType.KidsGroup => LessonPrices.DefaultKidsGroup,
                LessonType.Private => LessonPrices.DefaultPrivate,
                _ => LessonPrices.DefaultAdultGroup,
            };

            /// <summary>Typed text: digits only (up to 999); an empty field is Tl 0 until more is typed.</summary>
            private void Typed(string text)
            {
                var digits = new StringBuilder();
                foreach (var ch in text ?? string.Empty)
                {
                    if (ch >= '0' && ch <= '9')
                    {
                        digits.Append(ch);
                    }
                }

                _owner.SetPrice(Type, digits.Length == 0 ? 0 : int.Parse(digits.ToString(), CultureInfo.InvariantCulture));
                if (digits.ToString() != text)
                {
                    Field.SetValueWithoutNotify(digits.Length == 0 ? string.Empty : Shown.ToString(CultureInfo.InvariantCulture));
                }
            }
        }
    }
}
