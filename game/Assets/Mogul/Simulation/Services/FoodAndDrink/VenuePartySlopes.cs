using System;
using System.Collections.Generic;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// The party slopes of every slopeside venue (game-play-food-drink-catalogue-expansion design §6): the slopes that
    /// reach the valley and whose strip edge lies within <see cref="MaxDistanceM"/> of the venue's full footprint. A
    /// venue with at least one party slope is <i>connected</i>. Cached per venue and recomputed whenever a slope or a
    /// venue is added, removed, moved or reshaped (a cheap signature of the slope network and the venues is compared on
    /// every query). Never saved: it follows from the slopes and venues.
    /// </summary>
    public sealed class VenuePartySlopes
    {
        /// <summary>How far a party slope's edge may be from the venue's footprint.</summary>
        public const float MaxDistanceM = 30f;

        private readonly Func<SlopeNetwork> _network;
        private readonly Func<IMapRegions> _regions;
        private readonly VenueRegistry _venues;
        private readonly Dictionary<int, (float2 Centre, float Yaw, int[] Slopes)> _cache = new Dictionary<int, (float2, float, int[])>();
        private HashSet<int> _reaching;
        private long _signature = long.MinValue;

        public VenuePartySlopes(Func<SlopeNetwork> network, Func<IMapRegions> regions, VenueRegistry venues)
        {
            _network = network ?? throw new ArgumentNullException(nameof(network));
            _regions = regions ?? throw new ArgumentNullException(nameof(regions));
            _venues = venues ?? throw new ArgumentNullException(nameof(venues));
        }

        /// <summary>How often the cache was rebuilt (tests check that it is invalidated).</summary>
        public int Rebuilds { get; private set; }

        /// <summary>The ids of the party slopes of <paramref name="venue"/>; empty for a venue that is not slopeside or has no position.</summary>
        public IReadOnlyList<int> Of(BuiltVenue venue)
        {
            if (venue == null || venue.Design.PlacementClass != VenuePlacementClass.Slopeside || !venue.Position.HasValue)
            {
                return Array.Empty<int>();
            }

            Refresh();
            var centre = venue.Position.Value;
            if (_cache.TryGetValue(venue.Id, out var entry) && entry.Centre.Equals(centre) && entry.Yaw == venue.YawDegrees)
            {
                return entry.Slopes;
            }

            var network = _network();
            var rect = VenueFootprint.Rect(venue.Design, centre, venue.YawDegrees);
            var slopes = SlopeValleyConnection.SlopesNear(network, _regions(), rect, MaxDistanceM, _reaching).ConvertAll(s => s.Id).ToArray();
            _cache[venue.Id] = (centre, venue.YawDegrees, slopes);
            return slopes;
        }

        /// <summary>Whether <paramref name="venue"/> has at least one party slope.</summary>
        public bool IsConnected(BuiltVenue venue) => Of(venue).Count > 0;

        /// <summary>The party slopes a slopeside design would have at this spot (the build preview; not cached).</summary>
        public List<Slope> For(in VenueDesign design, float2 centre, float yawDegrees)
        {
            Refresh();
            return SlopeValleyConnection.SlopesNear(_network(), _regions(), VenueFootprint.Rect(design, centre, yawDegrees), MaxDistanceM, _reaching);
        }

        /// <summary>Drops every cached answer.</summary>
        public void Invalidate()
        {
            _signature = long.MinValue;
        }

        private void Refresh()
        {
            var signature = Signature();
            if (signature == _signature && _reaching != null)
            {
                return;
            }

            _signature = signature;
            _cache.Clear();
            _reaching = SlopeValleyConnection.SlopesReachingValley(_network(), _regions());
            Rebuilds++;
        }

        /// <summary>A hash of every slope (id, zones and its current outline) and every venue id.</summary>
        private long Signature()
        {
            unchecked
            {
                long h = 1469598103934665603L;
                var network = _network();
                if (network != null)
                {
                    foreach (var s in network.Slopes)
                    {
                        h = (h ^ s.Id) * 1099511628211L;
                        h = (h ^ s.StartZoneId) * 1099511628211L;
                        h = (h ^ s.EndZoneId) * 1099511628211L;
                        h = (h ^ System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s.Outline)) * 1099511628211L;
                    }

                    foreach (var z in network.Zones)
                    {
                        h = (h ^ z.Id) * 1099511628211L;
                    }
                }

                var regions = _regions();
                h = (h ^ (regions == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(regions))) * 1099511628211L;
                foreach (var v in _venues.All)
                {
                    h = (h ^ v.Id) * 1099511628211L;
                }

                return h;
            }
        }
    }
}
