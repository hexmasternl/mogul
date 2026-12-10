using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Slopes;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// The session's food and drink venues (game-visitor-park-evaluation design §6): seats are the indoor and terrace
    /// places of every built venue; mountain seats those of venues whose design stands on the mountain.
    /// </summary>
    public sealed class SessionSeatSource : ISeatSource
    {
        private readonly VenueRegistry _venues;

        public SessionSeatSource(VenueRegistry venues) => _venues = venues;

        public SeatSupply Seats()
        {
            var seats = 0;
            var mountain = 0;
            foreach (var venue in _venues.All)
            {
                var design = venue.Design;
                var places = design.IndoorPlaces + design.TerracePlaces;
                seats += places;
                if (design.PlacementClass == VenuePlacementClass.Mountain)
                {
                    mountain += places;
                }
            }

            return new SeatSupply(seats, mountain);
        }
    }

    /// <summary>
    /// The session's slopes (game-visitor-park-evaluation design §6): one open piste per built slope with its length
    /// and colour, groomed corduroy with the default conditions. Piste quality and Snow conditions are not registered
    /// in the live game, so the surface and conditions defaults never reach a score.
    /// </summary>
    public sealed class SessionPisteSource : IPisteSource
    {
        private readonly SlopeNetwork _slopes;
        private readonly List<PisteInfo> _pistes = new List<PisteInfo>();

        public SessionPisteSource(SlopeNetwork slopes) => _slopes = slopes;

        /// <summary>The pistes now; the list is refilled on every read and reused.</summary>
        public IReadOnlyList<PisteInfo> Pistes
        {
            get
            {
                _pistes.Clear();
                foreach (var slope in _slopes.Slopes)
                {
                    _pistes.Add(new PisteInfo(slope.Length, slope.Colour));
                }

                return _pistes;
            }
        }
    }
}
