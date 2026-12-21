using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.UI.Build.Apartment;
using Unity.Mathematics;

namespace Mogul.Tools.Buildings
{
    /// <summary>
    /// The hotel branch of the accommodation tool (game-play-hotel-build-tool design D1–D2): the tool holds the current
    /// <see cref="HotelLayout"/>, checks it with <see cref="GameSession.CheckHotel"/> at the entrance position and yaw,
    /// shows it in a <see cref="Mogul.Presentation.Buildings.Hotels.HotelView"/> preview and builds it with
    /// <see cref="BuildHotelCommand"/>. Moving, rotating, trees, Place and Cancel are the accommodation tool's own.
    /// </summary>
    public sealed partial class ApartmentBuildTool
    {
        private HotelLayout _checkedLayout;

        /// <summary>The hotel layout being placed (design, shape, sections per wing); meaningful while a hotel is chosen.</summary>
        public HotelLayout Layout { get; private set; }

        /// <summary>The hotel check for the current layout, entrance position and yaw.</summary>
        public HotelPlacementResult HotelCheck { get; private set; }

        /// <summary>What the last hotel Place did (built, or refused with the reason).</summary>
        public BuildHotelResult? LastHotelResult { get; private set; }

        /// <summary>The hotel the last Place built, if any.</summary>
        public BuiltHotel BuiltHotel { get; private set; }

        /// <summary>
        /// Changes the hotel layout being placed: the preview is assembled again and the spot checked again at once; the
        /// entrance block stays where it is (hotel-build-tool "Editing the layout during placement").
        /// </summary>
        public void SetLayout(in HotelLayout layout)
        {
            if (State != ApartmentToolState.Place || !Design.IsHotel || layout.DesignId != Design.Id || layout.Equals(Layout))
            {
                return;
            }

            Layout = layout;
            Preview?.SetHotelLayout(layout);
            Recheck();
        }

        private void ShowHotel(GameSession session)
        {
            Preview.SetHotelLayout(Layout);
            Preview.ShowHotel(HotelCheck, Centre, YawDegrees, session.Field, session.Profile, session.Regions, session.Trees);
            StepBar.SetStep(ApartmentIssueText.StepTitleFor(Design), true);
            StepBar.SetFigures(HotelFigures(HotelCheck.IsValid ? HotelCheck.Trees.Length : 0));
            StepBar.SetState(HotelCheck.IsValid, ApartmentIssueText.Format(HotelCheck.Issue));
            Quote = HotelCheck.IsValid ? session.QuoteHotel(Layout, HotelCheck) : null;
            StepBar.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
            UpdateLayoutControls();
        }

        /// <summary>
        /// The step bar's figures line for a hotel: its name, the layout's rooms and guests (live as the layout changes)
        /// and the trees placing removes, e.g. "Small Regular hotel · 42 rooms · 84 guests · 3 trees removed".
        /// </summary>
        private string HotelFigures(int treesRemoved) => ApartmentIssueText.HotelFigures(Design, Layout, treesRemoved);

        /// <summary>
        /// Whether a press at this screen point lands on the hotel preview: on the terrain under any of its modules (the
        /// hotel's real footprint, wings included), so a touch drag on a wide hotel moves it rather than the camera.
        /// </summary>
        private bool IsOnHotel(UnityEngine.Vector2 screen)
        {
            if (!ScreenToMap(screen, out var hit))
            {
                return false;
            }

            foreach (var rect in HotelFootprint.For(Layout, Centre, YawDegrees))
            {
                if (rect.Contains(hit))
                {
                    return true;
                }
            }

            return false;
        }

        partial void AddLayoutControls();

        partial void ClearLayoutControls();

        partial void UpdateLayoutControls();
    }
}
