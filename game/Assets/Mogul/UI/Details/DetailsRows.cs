using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>Small builders for the key–value rows, section labels and buttons the details contents share.</summary>
    public static class DetailsRows
    {
        public const string RowClass = "details-panel__row";

        /// <summary>A row "key ... value"; returns the value label.</summary>
        public static Label Row(VisualElement parent, string key, string name = null)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList(RowClass);
            var k = new Label(key) { pickingMode = PickingMode.Ignore };
            k.AddToClassList("body");
            k.AddToClassList("details-panel__key");
            var v = new Label { name = name, pickingMode = PickingMode.Ignore };
            v.AddToClassList("body");
            v.AddToClassList("details-panel__value");
            row.Add(k);
            row.Add(v);
            parent.Add(row);
            return v;
        }

        /// <summary>The icon of a summit mark ("Summit station", "Summit view"): shown with its text, never by colour alone.</summary>
        public const string SummitIcon = "▲";

        /// <summary>
        /// A mark row: an icon and a text, hidden until <see cref="ShowMark"/> shows it (cable car "Summit station",
        /// "Summit view"). Returns the row; its text label is named <paramref name="name"/>.
        /// </summary>
        public static VisualElement Mark(VisualElement parent, string text, string name)
        {
            var row = new VisualElement { name = name + "-row", pickingMode = PickingMode.Ignore };
            row.AddToClassList(RowClass);
            row.style.justifyContent = Justify.FlexStart;
            var icon = new Label(SummitIcon) { name = name + "-icon", pickingMode = PickingMode.Ignore };
            icon.AddToClassList("body");
            icon.style.marginRight = 6;
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList("details-panel__value");
            row.Add(icon);
            row.Add(label);
            row.style.display = DisplayStyle.None;
            parent.Add(row);
            return row;
        }

        public static void ShowMark(VisualElement mark, bool shown) => mark.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        public static bool IsMarkShown(VisualElement mark) => mark.style.display != DisplayStyle.None;

        public static Label Section(VisualElement parent, string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList("details-panel__section");
            parent.Add(label);
            return label;
        }

        /// <summary>A full-width button.</summary>
        public static Button WideButton(VisualElement parent, string text, string name, System.Action clicked)
        {
            var button = new Button(clicked) { text = text, name = name };
            button.AddToClassList("mogul-button");
            button.AddToClassList("details-panel__wide-button");
            parent.Add(button);
            return button;
        }
    }
}
