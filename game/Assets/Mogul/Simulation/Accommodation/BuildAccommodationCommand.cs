using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation
{
    /// <summary>What building an accommodation design did, whichever catalogue it came from.</summary>
    public readonly struct BuildAccommodationResult
    {
        public BuildAccommodationResult(BuiltApartment apartment, BuiltLodging lodging, ApartmentPlacementResult placement, Quote quote,
            Affordability affordability)
        {
            Apartment = apartment;
            Lodging = lodging;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        /// <summary>The apartment built, or null.</summary>
        public BuiltApartment Apartment { get; }

        /// <summary>The chalet, guesthouse or hostel built, or null.</summary>
        public BuiltLodging Lodging { get; }

        public ApartmentPlacementResult Placement { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Apartment != null || Lodging != null;

        /// <summary>The structure built (for facts, options and details); null when nothing was built.</summary>
        public StructureRef? Structure => Apartment != null ? new StructureRef(StructureKind.Apartment, Apartment.Id)
            : Lodging != null ? new StructureRef(StructureKind.Lodging, Lodging.Id)
            : (StructureRef?)null;
    }

    /// <summary>
    /// "Build this accommodation" for the build tool: an apartment through <see cref="BuildApartmentCommand"/>, a chalet,
    /// guesthouse or hostel through <see cref="BuildLodgingCommand"/> (game-play-chalets-guesthouses-hostels design §3).
    /// </summary>
    public sealed class BuildAccommodationCommand
    {
        public BuildAccommodationCommand(AccommodationDesign design, float2 centre, float yawDegrees, Quote quote = null)
        {
            Design = design;
            Centre = centre;
            YawDegrees = yawDegrees;
            Quote = quote;
        }

        public AccommodationDesign Design { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public Quote Quote { get; }

        public BuildAccommodationResult Execute(GameSession session)
        {
            if (Design.IsApartment)
            {
                var a = new BuildApartmentCommand(Design.Id, Centre, YawDegrees, Quote).Execute(session);
                return new BuildAccommodationResult(a.Apartment, null, a.Placement, a.Quote, a.Affordability);
            }

            var l = new BuildLodgingCommand(Design.Id, Centre, YawDegrees, Quote).Execute(session);
            return new BuildAccommodationResult(null, l.Lodging, l.Placement, l.Quote, l.Affordability);
        }
    }
}
