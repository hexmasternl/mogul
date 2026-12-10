using System.Globalization;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>Beds in the resort, by the budgets they fit: regular beds suit economy and standard guests, luxurious beds premium and luxury.</summary>
    public readonly struct BedSupply
    {
        public BedSupply(int regular, int luxurious)
        {
            Regular = regular;
            Luxurious = luxurious;
        }

        public int Regular { get; }

        public int Luxurious { get; }

        public int Total => Regular + Luxurious;
    }

    /// <summary>Where Accommodation and the peak demand read the beds.</summary>
    public interface IBedSource
    {
        BedSupply Beds();
    }

    /// <summary>
    /// The session's apartments, lodging and hotels: each apartment counts its maximum guests, as regular or luxurious
    /// beds by its variant; hostel and guesthouse beds are regular and chalet beds luxurious (game-play-chalets-guesthouses-hostels
    /// design §6); each hotel counts rooms × <see cref="BuiltHotel.GuestsPerRoom"/> guests, luxurious when its design's
    /// variant is luxurious (game-visitor-park-evaluation design §6). Accommodation and the peak demand D both read it.
    /// </summary>
    public sealed class SessionBedSource : IBedSource
    {
        private readonly ApartmentRegistry _apartments;
        private readonly LodgingRegistry _lodging;
        private readonly HotelRegistry _hotels;

        public SessionBedSource(ApartmentRegistry apartments, LodgingRegistry lodging = null, HotelRegistry hotels = null)
        {
            _apartments = apartments;
            _lodging = lodging;
            _hotels = hotels;
        }

        public BedSupply Beds()
        {
            var regular = 0;
            var luxurious = 0;
            foreach (var apartment in _apartments.All)
            {
                var design = apartment.Design;
                if (design.Variant == ApartmentVariant.Luxurious)
                {
                    luxurious += design.MaxGuests;
                }
                else
                {
                    regular += design.MaxGuests;
                }
            }

            if (_lodging != null)
            {
                foreach (var lodging in _lodging.All)
                {
                    var design = lodging.Design;
                    if (IsLuxurious(design.Type))
                    {
                        luxurious += design.Guests;
                    }
                    else
                    {
                        regular += design.Guests;
                    }
                }
            }

            if (_hotels != null)
            {
                foreach (var hotel in _hotels.All)
                {
                    if (hotel.Design.Variant == HotelVariant.Luxurious)
                    {
                        luxurious += hotel.MaxGuests;
                    }
                    else
                    {
                        regular += hotel.MaxGuests;
                    }
                }
            }

            return new BedSupply(regular, luxurious);
        }

        /// <summary>Chalet beds suit premium and luxury guests; hostel and guesthouse beds economy and standard.</summary>
        public static bool IsLuxurious(LodgingType type) => type == LodgingType.Chalet;
    }

    /// <summary>
    /// Accommodation (resort-value.md §3), per budget: 0.6 × ratio curve(beds ÷ stay demand) + 0.4 × budget match,
    /// with stay demand = D × stay share and budget match = 100 × min(1, fitting beds ÷ the class's share of the stay
    /// demand). Economy and standard form the regular class, premium and luxury the luxurious class. When no
    /// luxurious accommodation feature is available (luxurious apartments and hotels, chalets), the class split is
    /// dropped: every bed fits every budget, budget match = 100 × min(1, beds ÷ stay demand) (design §5).
    /// </summary>
    public sealed class AccommodationProvider : IResortFactorProvider
    {
        private readonly IBedSource _source;
        private BedSupply _beds;
        private float _stayDemand;
        private float _ratioScore;
        private float _regularMatch;
        private float _luxuriousMatch;
        private float _bedShare;

        private readonly IFeatureAvailability _features;

        /// <param name="features">The game's available features; null treats every feature as available.</param>
        public AccommodationProvider(IBedSource source, IFeatureAvailability features = null)
        {
            _source = source;
            _features = features;
        }

        public ResortFactor Factor => ResortFactor.Accommodation;

        /// <summary>The beds exist and at least one accommodation feature is available.</summary>
        public bool IsAvailable => _source != null && FeatureGate.Any(_features, FeatureGroup.Accommodation);

        /// <summary>Whether a luxurious accommodation feature is available, so premium and luxury guests expect luxurious beds.</summary>
        public bool LuxuriousAvailable => FeatureGate.Any(_features, Features.LuxuriousAccommodation);

        /// <summary>Beds ÷ stay demand, after <see cref="Prepare"/>.</summary>
        public float BedRatio { get; private set; }

        public void Prepare(in FactorContext context)
        {
            var t = context.Tuning;
            _beds = _source.Beds();
            _bedShare = t.BedRatioShare;
            _stayDemand = context.PeakDemand * t.StayShare;
            BedRatio = _stayDemand > 0f ? _beds.Total / _stayDemand : _beds.Total > 0 ? float.MaxValue : 0f;
            _ratioScore = PiecewiseLinear.Score(t.RatioCurve, BedRatio);
            if (!LuxuriousAvailable)
            {
                _regularMatch = Match(_beds.Total, _stayDemand);
                _luxuriousMatch = _regularMatch;
                return;
            }

            var regularShare = t.BudgetShares[(int)VisitorBudget.Economy] + t.BudgetShares[(int)VisitorBudget.Standard];
            var luxuriousShare = t.BudgetShares[(int)VisitorBudget.Premium] + t.BudgetShares[(int)VisitorBudget.Luxury];
            _regularMatch = Match(_beds.Regular, _stayDemand * regularShare);
            _luxuriousMatch = Match(_beds.Luxurious, _stayDemand * luxuriousShare);
        }

        public float Score(in VisitorSegment segment)
        {
            var match = segment.Budget == VisitorBudget.Premium || segment.Budget == VisitorBudget.Luxury ? _luxuriousMatch : _regularMatch;
            return PiecewiseLinear.ClampScore(_bedShare * _ratioScore + (1f - _bedShare) * match);
        }

        public string Describe() => _beds.Total == 0
            ? "There are no beds, so nobody can stay overnight. Build " + BuildableText() + " to raise this score."
            : string.Format(CultureInfo.InvariantCulture,
                "{0} beds ({1} regular, {2} luxurious) for an expected {3:0} staying guests at the peak ({4:0.00}×). {5}",
                _beds.Total, _beds.Regular, _beds.Luxurious, _stayDemand, BedRatio,
                LuxuriousAvailable ? "More beds, and beds that fit each budget, raise the score." : "More beds raise the score.");

        /// <summary>"apartments, chalets, guesthouses or hostels": only the accommodation the player can build (design §8).</summary>
        private string BuildableText()
        {
            var names = new System.Collections.Generic.List<string>(5);
            if (FeatureGate.Any(_features, Features.RegularApartment, Features.LuxuriousApartment))
            {
                names.Add("apartments");
            }

            if (FeatureGate.Any(_features, Features.RegularHotel, Features.LuxuriousHotel))
            {
                names.Add("hotels");
            }

            if (FeatureGate.Is(_features, Features.Chalet))
            {
                names.Add("chalets");
            }

            if (FeatureGate.Is(_features, Features.Guesthouse))
            {
                names.Add("guesthouses");
            }

            if (FeatureGate.Is(_features, Features.Hostel))
            {
                names.Add("hostels");
            }

            return names.Count <= 1
                ? (names.Count == 1 ? names[0] : "accommodation")
                : string.Join(", ", names.GetRange(0, names.Count - 1)) + " or " + names[names.Count - 1];
        }

        private static float Match(int beds, float demand) => demand <= 0f ? 100f : 100f * System.Math.Min(1f, beds / demand);
    }
}
