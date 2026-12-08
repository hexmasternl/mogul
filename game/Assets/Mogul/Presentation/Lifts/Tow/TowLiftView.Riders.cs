using Mogul.Presentation.Visitors;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Visitors.Appearance;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// Riders on the tow carriers (game-play-real-time-motion design §3): each rider holds the disc or bar of their
    /// carrier where the carrier drawer put it this frame, so rider and carrier share one interpolated cable offset.
    /// </summary>
    public sealed partial class TowLiftView : ILiftRiderAnchor
    {
        private bool IsButton => Plan != null && Plan.Type.Id == TowLiftCatalogue.ButtonId;

        public string RidePose => IsButton ? "Ride_Button" : "Ride_TBar";

        public bool TryPlace(int carrier, int place, VisitorSport sport, float heightScale, out RiderPlacement placement)
        {
            placement = default;
            if (Carriers == null || Lift == null || carrier < 0 || carrier >= Lift.CarrierCount
                || !Carriers.TryRidingPoint(carrier, out var point, out var forward))
            {
                return false;
            }

            placement = IsButton
                ? LiftRiderAnchors.OnRidingPoint(point, forward, VisitorAttachPoints.ButtonPoint, false, heightScale)
                : LiftRiderAnchors.OnRidingPoint(point, forward,
                    sport == VisitorSport.Snowboard ? VisitorAttachPoints.TBarPointBoard : VisitorAttachPoints.TBarPointSki, place % 2 == 1, heightScale);
            return true;
        }
    }
}
