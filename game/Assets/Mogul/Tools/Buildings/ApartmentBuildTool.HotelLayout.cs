using System;
using Mogul.Simulation.Accommodation.Hotels;
using UnityEngine.UIElements;

namespace Mogul.Tools.Buildings
{
    /// <summary>
    /// The hotel layout controls (hotel-build-tool "Editing the layout during placement"; design risks): a second step
    /// bar row above Back / Place / Cancel with the Shape control (Straight / Angled) and, per wing, − and + with the
    /// wing's sections between them. Every change goes through <see cref="SetLayout"/>, so the preview, the check, the
    /// figures (rooms and guests) and the price follow at once; − and + are disabled at the wing's limits.
    /// </summary>
    public sealed partial class ApartmentBuildTool
    {
        public const string ShapeText = "Shape";
        public const string StraightText = "Straight";
        public const string AngledText = "Angled";
        public const string LeftWingText = "Left wing";
        public const string RightWingText = "Right wing";
        public const string RemoveSectionText = "\u2212";
        public const string AddSectionText = "+";

        /// <summary>The step bar row with the hotel layout controls; null unless a hotel is being placed.</summary>
        public VisualElement LayoutRow { get; private set; }

        public Button StraightButton { get; private set; }

        public Button AngledButton { get; private set; }

        public Button LeftRemoveButton { get; private set; }

        public Button LeftAddButton { get; private set; }

        public Label LeftCountLabel { get; private set; }

        public Button RightRemoveButton { get; private set; }

        public Button RightAddButton { get; private set; }

        public Label RightCountLabel { get; private set; }

        /// <summary>Switches the hotel being placed to <paramref name="shape"/>, keeping its sections.</summary>
        public void SetShape(HotelShape shape)
        {
            if (State == ApartmentToolState.Place && Design.IsHotel)
            {
                SetLayout(Layout.WithShape(shape));
            }
        }

        /// <summary>Adds (<paramref name="delta"/> &gt; 0) or removes sections on one wing, within the size's limit.</summary>
        public void ChangeSections(HotelSide side, int delta)
        {
            if (State == ApartmentToolState.Place && Design.IsHotel)
            {
                SetLayout(Layout.WithSections(side, delta, out _));
            }
        }

        partial void AddLayoutControls()
        {
            ClearLayoutControls();
            var buttons = StepBar?.Root.Q("step-bar-buttons");
            if (buttons == null)
            {
                return;
            }

            LayoutRow = new VisualElement { name = "step-bar-hotel-layout" };
            LayoutRow.AddToClassList("step-bar__layout");

            var shape = new VisualElement { name = "step-bar-hotel-shape" };
            shape.AddToClassList("step-bar__layout-group");
            shape.AddToClassList("segmented");
            var shapeTitle = new Label(ShapeText) { name = "step-bar-hotel-shape-title" };
            shapeTitle.AddToClassList("step-bar__layout-title");
            shape.Add(shapeTitle);
            StraightButton = LayoutButton("step-bar-hotel-straight", StraightText, () => SetShape(HotelShape.Straight), "step-bar__layout-shape");
            AngledButton = LayoutButton("step-bar-hotel-angled", AngledText, () => SetShape(HotelShape.Angled), "step-bar__layout-shape");
            StraightButton.AddToClassList("segment");
            AngledButton.AddToClassList("segment");
            shape.Add(StraightButton);
            shape.Add(AngledButton);
            LayoutRow.Add(shape);

            LayoutRow.Add(Wing("left", LeftWingText, HotelSide.Left, out var leftRemove, out var leftCount, out var leftAdd));
            LeftRemoveButton = leftRemove;
            LeftCountLabel = leftCount;
            LeftAddButton = leftAdd;
            LayoutRow.Add(Wing("right", RightWingText, HotelSide.Right, out var rightRemove, out var rightCount, out var rightAdd));
            RightRemoveButton = rightRemove;
            RightCountLabel = rightCount;
            RightAddButton = rightAdd;

            var parent = buttons.parent;
            parent.Insert(parent.IndexOf(buttons), LayoutRow);
            UpdateLayoutControls();
        }

        private VisualElement Wing(string key, string title, HotelSide side, out Button remove, out Label count, out Button add)
        {
            var group = new VisualElement { name = $"step-bar-hotel-{key}-wing" };
            group.AddToClassList("step-bar__layout-group");
            var label = new Label(title) { name = $"step-bar-hotel-{key}-title" };
            label.AddToClassList("step-bar__layout-title");
            remove = LayoutButton($"step-bar-hotel-{key}-remove", RemoveSectionText, () => ChangeSections(side, -1), "step-bar__layout-step");
            count = new Label("0") { name = $"step-bar-hotel-{key}-count" };
            count.AddToClassList("step-bar__layout-count");
            add = LayoutButton($"step-bar-hotel-{key}-add", AddSectionText, () => ChangeSections(side, 1), "step-bar__layout-step");
            group.Add(label);
            group.Add(remove);
            group.Add(count);
            group.Add(add);
            return group;
        }

        private static Button LayoutButton(string name, string text, Action action, string modifier)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__layout-button");
            button.AddToClassList(modifier);
            return button;
        }

        partial void ClearLayoutControls()
        {
            LayoutRow?.RemoveFromHierarchy();
            LayoutRow = null;
            StraightButton = null;
            AngledButton = null;
            LeftRemoveButton = null;
            LeftAddButton = null;
            LeftCountLabel = null;
            RightRemoveButton = null;
            RightAddButton = null;
            RightCountLabel = null;
        }

        partial void UpdateLayoutControls()
        {
            if (LayoutRow == null || !Design.IsHotel)
            {
                return;
            }

            var layout = Layout;
            var max = layout.Design.MaxSectionsPerWing;
            var straight = layout.Shape == HotelShape.Straight;
            StraightButton.EnableInClassList("step-bar__layout-shape--selected", straight);
            StraightButton.EnableInClassList("segment--selected", straight);
            AngledButton.EnableInClassList("step-bar__layout-shape--selected", !straight);
            AngledButton.EnableInClassList("segment--selected", !straight);
            LeftCountLabel.text = layout.LeftSections.ToString();
            RightCountLabel.text = layout.RightSections.ToString();
            LeftRemoveButton.SetEnabled(layout.LeftSections > 0);
            LeftAddButton.SetEnabled(layout.LeftSections < max);
            RightRemoveButton.SetEnabled(layout.RightSections > 0);
            RightAddButton.SetEnabled(layout.RightSections < max);
        }
    }
}
