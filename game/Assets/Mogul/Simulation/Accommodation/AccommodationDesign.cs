using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation
{
    /// <summary>The catalogues the accommodation build tool offers (apartments, lodging and hotels).</summary>
    public enum AccommodationFamily
    {
        Apartment,
        Lodging,
        Hotel,
    }

    /// <summary>The accommodation types, in the order the picker groups them (apartment-build-tool spec).</summary>
    public enum AccommodationType
    {
        Apartment,
        Chalet,
        Guesthouse,
        Hostel,
        Hotel,
    }

    /// <summary>
    /// One design the accommodation build tool can place: an apartment, a lodging or a hotel design behind one face
    /// (game-play-chalets-guesthouses-hostels design §3, game-play-hotel-build-tool design D1), so the picker, preview,
    /// rotation, tree marks and keyboard rules are shared. Converts implicitly from <see cref="ApartmentDesign"/>,
    /// <see cref="LodgingDesign"/> and <see cref="HotelDesign"/>. A hotel's guests, footprint and levels are those of its
    /// smallest layout (Straight, no sections); the hotel tool places it through its own layout path.
    /// </summary>
    public readonly struct AccommodationDesign : IEquatable<AccommodationDesign>
    {
        private readonly ApartmentDesign _apartment;
        private readonly LodgingDesign _lodging;
        private readonly HotelDesign _hotel;

        private AccommodationDesign(AccommodationFamily family, in ApartmentDesign apartment, in LodgingDesign lodging, in HotelDesign hotel)
        {
            Family = family;
            _apartment = apartment;
            _lodging = lodging;
            _hotel = hotel;
        }

        public static AccommodationDesign Of(in ApartmentDesign design) => new AccommodationDesign(AccommodationFamily.Apartment, design, default, default);

        public static AccommodationDesign Of(in LodgingDesign design) => new AccommodationDesign(AccommodationFamily.Lodging, default, design, default);

        public static AccommodationDesign Of(in HotelDesign design) => new AccommodationDesign(AccommodationFamily.Hotel, default, default, design);

        public static implicit operator AccommodationDesign(ApartmentDesign design) => Of(design);

        public static implicit operator AccommodationDesign(LodgingDesign design) => Of(design);

        public static implicit operator AccommodationDesign(HotelDesign design) => Of(design);

        public AccommodationFamily Family { get; }

        public bool IsApartment => Family == AccommodationFamily.Apartment;

        public bool IsLodging => Family == AccommodationFamily.Lodging;

        public bool IsHotel => Family == AccommodationFamily.Hotel;

        /// <summary>The apartment design; throws for any other design.</summary>
        public ApartmentDesign Apartment => IsApartment ? _apartment : throw new InvalidOperationException($"{Id} is not an apartment.");

        /// <summary>The lodging design; throws for any other design.</summary>
        public LodgingDesign Lodging => IsLodging ? _lodging : throw new InvalidOperationException($"{Id} is not a lodging design.");

        /// <summary>The hotel design; throws for any other design.</summary>
        public HotelDesign Hotel => IsHotel ? _hotel : throw new InvalidOperationException($"{Id} is not a hotel.");

        /// <summary>The stable catalogue id (price list, research, saves).</summary>
        public string Id => IsApartment ? _apartment.Id : IsLodging ? _lodging.Id : _hotel.Id;

        public AccommodationType Type => IsApartment ? AccommodationType.Apartment
            : IsHotel ? AccommodationType.Hotel
            : _lodging.Type == LodgingType.Chalet ? AccommodationType.Chalet
            : _lodging.Type == LodgingType.Guesthouse ? AccommodationType.Guesthouse
            : AccommodationType.Hostel;

        /// <summary>The lower-case type noun of the step bar texts: apartment, chalet, guesthouse, hostel or hotel.</summary>
        public string TypeNoun => NounOf(Type);

        /// <summary>The smallest layout of a hotel design (Straight, no sections); throws for any other design.</summary>
        public HotelLayout SmallestHotelLayout => new HotelLayout(Hotel, HotelShape.Straight);

        /// <summary>Wall footprint in metres: width along X × depth along Z (a hotel: its smallest layout).</summary>
        public float2 FootprintM => IsApartment ? _apartment.FootprintM
            : IsLodging ? _lodging.FootprintM
            : new float2(2f * HotelGeometry.EndCapWidth + HotelGeometry.EntranceWidth, HotelGeometry.Depth);

        /// <summary>Every accommodation design follows the accommodation night-light rule (building-night-lights spec).</summary>
        public Lighting.NightLightClass LightClass => Lighting.NightLightClass.Accommodation;

        /// <summary>Maximum guests (a hotel: its smallest layout's guests).</summary>
        public int MaxGuests => IsApartment ? _apartment.MaxGuests : IsLodging ? _lodging.Guests : HotelCapacity.Guests(SmallestHotelLayout);

        /// <summary>Every level (an apartment's garage included; a hotel's stories).</summary>
        public int Levels => IsApartment ? _apartment.TotalLevels : IsLodging ? _lodging.Levels : _hotel.Stories;

        public static string NounOf(AccommodationType type) => type.ToString().ToLowerInvariant();

        /// <summary>Every design the build tool offers: the 8 apartments, the 9 lodging designs and the 6 hotels, in catalogue order.</summary>
        public static IReadOnlyList<AccommodationDesign> All => AllDesigns;

        private static readonly AccommodationDesign[] AllDesigns = BuildAll();

        private static AccommodationDesign[] BuildAll()
        {
            var list = new List<AccommodationDesign>(ApartmentCatalogue.All.Count + LodgingCatalogue.All.Count + HotelCatalogue.All.Count);
            foreach (var a in ApartmentCatalogue.All)
            {
                list.Add(Of(a));
            }

            foreach (var l in LodgingCatalogue.All)
            {
                list.Add(Of(l));
            }

            foreach (var h in HotelCatalogue.All)
            {
                list.Add(Of(h));
            }

            return list.ToArray();
        }

        public bool Equals(AccommodationDesign other) => Family == other.Family && Id == other.Id;

        public override bool Equals(object obj) => obj is AccommodationDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
