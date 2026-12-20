using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation
{
    /// <summary>The catalogues the accommodation build tool offers (apartments, lodging and hotels).</summary>
    public enum AccommodationFamily
    {
        Apartment,
        Lodging,
    }

    /// <summary>The accommodation types, in the order the picker groups them (apartment-build-tool spec).</summary>
    public enum AccommodationType
    {
        Apartment,
        Chalet,
        Guesthouse,
        Hostel,
    }

    /// <summary>
    /// One design the accommodation build tool can place: an apartment or a lodging design behind one face
    /// (game-play-chalets-guesthouses-hostels design §3), so the picker, preview, rotation, tree marks and keyboard rules
    /// are shared. Converts implicitly from <see cref="ApartmentDesign"/> and <see cref="LodgingDesign"/>; the
    /// session's <c>CheckAccommodation</c> / <c>QuoteAccommodation</c> and <see cref="BuildAccommodationCommand"/> work on it.
    /// </summary>
    public readonly struct AccommodationDesign : IEquatable<AccommodationDesign>
    {
        private readonly ApartmentDesign _apartment;
        private readonly LodgingDesign _lodging;

        private AccommodationDesign(AccommodationFamily family, in ApartmentDesign apartment, in LodgingDesign lodging)
        {
            Family = family;
            _apartment = apartment;
            _lodging = lodging;
        }

        public static AccommodationDesign Of(in ApartmentDesign design) => new AccommodationDesign(AccommodationFamily.Apartment, design, default);

        public static AccommodationDesign Of(in LodgingDesign design) => new AccommodationDesign(AccommodationFamily.Lodging, default, design);

        public static implicit operator AccommodationDesign(ApartmentDesign design) => Of(design);

        public static implicit operator AccommodationDesign(LodgingDesign design) => Of(design);

        public AccommodationFamily Family { get; }

        public bool IsApartment => Family == AccommodationFamily.Apartment;

        public bool IsLodging => Family == AccommodationFamily.Lodging;

        /// <summary>The apartment design; throws for a lodging design.</summary>
        public ApartmentDesign Apartment => IsApartment ? _apartment : throw new InvalidOperationException($"{Id} is not an apartment.");

        /// <summary>The lodging design; throws for an apartment design.</summary>
        public LodgingDesign Lodging => IsLodging ? _lodging : throw new InvalidOperationException($"{Id} is not a lodging design.");

        /// <summary>The stable catalogue id (price list, research, saves).</summary>
        public string Id => IsApartment ? _apartment.Id : _lodging.Id;

        public AccommodationType Type => IsApartment ? AccommodationType.Apartment
            : _lodging.Type == LodgingType.Chalet ? AccommodationType.Chalet
            : _lodging.Type == LodgingType.Guesthouse ? AccommodationType.Guesthouse
            : AccommodationType.Hostel;

        /// <summary>The lower-case type noun of the step bar texts: apartment, chalet, guesthouse or hostel.</summary>
        public string TypeNoun => NounOf(Type);

        /// <summary>Wall footprint in metres: width along X × depth along Z.</summary>
        public float2 FootprintM => IsApartment ? _apartment.FootprintM : _lodging.FootprintM;

        /// <summary>Every accommodation design follows the accommodation night-light rule (building-night-lights spec).</summary>
        public Lighting.NightLightClass LightClass => Lighting.NightLightClass.Accommodation;

        public int MaxGuests =>IsApartment ? _apartment.MaxGuests : _lodging.Guests;

        /// <summary>Every level (an apartment's garage included).</summary>
        public int Levels => IsApartment ? _apartment.TotalLevels : _lodging.Levels;

        public static string NounOf(AccommodationType type) => type.ToString().ToLowerInvariant();

        /// <summary>Every design the build tool offers: the 8 apartments, then the 9 lodging designs, in catalogue order.</summary>
        public static IReadOnlyList<AccommodationDesign> All => AllDesigns;

        private static readonly AccommodationDesign[] AllDesigns = BuildAll();

        private static AccommodationDesign[] BuildAll()
        {
            var list = new List<AccommodationDesign>(ApartmentCatalogue.All.Count + LodgingCatalogue.All.Count);
            foreach (var a in ApartmentCatalogue.All)
            {
                list.Add(Of(a));
            }

            foreach (var l in LodgingCatalogue.All)
            {
                list.Add(Of(l));
            }

            return list.ToArray();
        }

        public bool Equals(AccommodationDesign other) => Family == other.Family && Id == other.Id;

        public override bool Equals(object obj) => obj is AccommodationDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
