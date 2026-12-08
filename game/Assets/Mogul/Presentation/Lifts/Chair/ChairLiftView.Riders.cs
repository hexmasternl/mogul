using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>Riders sit on the chairs as the chair drawer placed them this frame (game-play-real-time-motion design §3).</summary>
    public sealed partial class ChairLiftView : ILiftRiderAnchor
    {
        public string RidePose => "Ride_Chair";

        public bool TryPlace(int carrier, int place, VisitorSport sport, float heightScale, out RiderPlacement placement)
        {
            placement = default;
            if (Chairs == null || Lift == null || carrier < 0 || carrier >= Lift.ChairCount || Lift.RidersOn(carrier) == 0)
            {
                return false;
            }

            placement = LiftRiderAnchors.OnChair(Chairs.ChairMatrix(carrier), Lift.Type.Seats, place, sport, heightScale);
            return true;
        }
    }
}
