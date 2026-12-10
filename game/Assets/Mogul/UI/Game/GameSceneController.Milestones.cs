using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>The Goals pill and the Milestones panel (game-play-milestones design §6).</summary>
    public sealed partial class GameSceneController
    {
        /// <summary>
        /// The Goals pill toggles the Milestones panel; it shares the left panel slot with the Resort value panel, so
        /// opening one closes the other. A tap on the Goals pill while the Resort value panel's tap-outside layer covers
        /// it switches panels instead of only closing.
        /// </summary>
        private void SetUpMilestones()
        {
            Hud.Goals.Clicked += Milestones.Toggle;
            Milestones.Opened += () =>
            {
                ResortValue?.Close();
                Hud.Goals.SetOpen(true);
            };
            Milestones.Closed += () => Hud.Goals.SetOpen(false);
            if (ResortValue != null)
            {
                ResortValue.Opened += Milestones.Close;
                ResortValue.Container.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (ResortValue.IsOpen && evt.target == ResortValue.Container && Hud.GoalsPill.worldBound.Contains(evt.position))
                    {
                        evt.StopPropagation();
                        Milestones.Open(); // closes the Resort value panel
                    }
                }, TrickleDown.TrickleDown);
            }
        }
    }
}
