using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The visitors pill (spec game-hud): everyone in the resort (Resort) and those skiing, queueing or riding a
    /// lift (Slopes), each with its visible label.
    /// </summary>
    public sealed class VisitorsPillController
    {
        private static readonly System.Func<int, string> Format = HudFormat.Count;

        public VisitorsPillController(VisualElement pill)
        {
            Root = pill;
            Resort = HudLabel.Reserving(pill.Q<Label>("visitors-resort"), HudFormat.CountTemplate);
            Slopes = HudLabel.Reserving(pill.Q<Label>("visitors-slopes"), HudFormat.CountTemplate);
        }

        public VisualElement Root { get; }

        public HudLabel Resort { get; }

        public HudLabel Slopes { get; }

        public void Show(int inResort, int onSlopes)
        {
            Resort.Show(inResort, inResort, Format);
            Slopes.Show(onSlopes, onSlopes, Format);
        }
    }
}
