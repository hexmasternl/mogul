using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Terrain
{
    /// <summary>
    /// The terrain editor's panel (spec terrain-editor, "Terrain editor with an options bar"): the options bar (one
    /// entry, Flatten surface), the size control (Smaller, "16 × 16 m", Larger) and Close. Every control is a
    /// button, so a click, a tap and keyboard Submit all work. The step bar is separate (<see cref="BuildStepBar"/>).
    /// </summary>
    public sealed class TerrainEditorPanel
    {
        public const string FlattenOptionId = "flatten";
        public const string SelectedClass = "terrain-option--selected";

        public TerrainEditorPanel(VisualTreeAsset asset)
        {
            Root = asset.Instantiate();
            Root.name = "terrain-editor-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Panel = Root.Q("terrain-editor");
            FlattenOption = Root.Q<Button>("terrain-option-flatten");
            FlattenCheck = Root.Q<Label>("terrain-option-flatten-check");
            SmallerButton = Root.Q<Button>("terrain-size-smaller");
            LargerButton = Root.Q<Button>("terrain-size-larger");
            SizeLabel = Root.Q<Label>("terrain-size-label");
            CloseButton = Root.Q<Button>("terrain-close");

            FlattenOption.clicked += () => OptionChosen?.Invoke(FlattenOptionId);
            SmallerButton.clicked += () => Smaller?.Invoke();
            LargerButton.clicked += () => Larger?.Invoke();
            CloseButton.clicked += () => Closed?.Invoke();
        }

        public VisualElement Root { get; }

        public VisualElement Panel { get; }

        public Button FlattenOption { get; }

        public Label FlattenCheck { get; }

        public Button SmallerButton { get; }

        public Button LargerButton { get; }

        public Label SizeLabel { get; }

        public Button CloseButton { get; }

        public string SelectedOption { get; private set; }

        public string SizeText => SizeLabel.text;

        public event Action<string> OptionChosen;

        public event Action Smaller;

        public event Action Larger;

        public event Action Closed;

        /// <summary>Marks the option with this id as selected (a ring and a check mark).</summary>
        public void Select(string optionId)
        {
            SelectedOption = optionId;
            FlattenOption.EnableInClassList(SelectedClass, optionId == FlattenOptionId);
        }

        public bool IsSelected(string optionId) => optionId == FlattenOptionId && FlattenOption.ClassListContains(SelectedClass);

        /// <summary>
        /// Shows the size. Smaller and Larger stay enabled at the ends of the size list: choosing them there keeps
        /// the size (spec "Size limits"), so a tap never lands on a dead button.
        /// </summary>
        public void SetSize(float side) => SizeLabel.text = TerrainEditText.SizeText(side);
    }
}
