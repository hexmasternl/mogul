using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Research;
using Unity.Mathematics;

namespace Mogul.Editor.Balance
{
    /// <summary>What a part of the reference starter resort is (starter-resort-economy "Reference starter resort").</summary>
    public enum StarterPartKind
    {
        ButtonLift,
        TBar,
        Slope,
        ParkingLot,
        Road,
        PassOffice,
        Apartment,

        /// <summary>The maintenance garage the mechanic is hired at: the game only hires mechanics at a garage (it is free to build and run).</summary>
        Garage,
    }

    /// <summary>
    /// One structure of the reference starter resort at a fixed spot on the shipped map (game-economy-early-game-balance
    /// design D2). Lifts give the base and top station; slopes the start zone centre, any bend points and the end zone
    /// centre; roads their points (the first on the main road); buildings their centre.
    /// </summary>
    public sealed class StarterPart
    {
        public StarterPart(string name, StarterPartKind kind, float lengthM, float yawDegrees, params float2[] points)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            LengthM = lengthM;
            YawDegrees = yawDegrees;
            Points = points ?? Array.Empty<float2>();
        }

        /// <summary>The name a refused placement is reported under, e.g. "T-bar".</summary>
        public string Name { get; }

        public StarterPartKind Kind { get; }

        /// <summary>The nominal length of a lift or slope (m); 0 for buildings and roads.</summary>
        public float LengthM { get; }

        /// <summary>The yaw of a building (degrees); unused for lifts, slopes and roads.</summary>
        public float YawDegrees { get; }

        /// <summary>The map points (x, z) of the part; see the class summary.</summary>
        public IReadOnlyList<float2> Points { get; }

        /// <summary>The diameter of a slope's start and end zones (m).</summary>
        public float ZoneDiameterM { get; set; } = 120f;

        /// <summary>A copy of this part at other points (the "map changed" check moves one station).</summary>
        public StarterPart At(params float2[] points) => new StarterPart(Name, Kind, LengthM, YawDegrees, points) { ZoneDiameterM = ZoneDiameterM };

        public bool IsLift => Kind == StarterPartKind.ButtonLift || Kind == StarterPartKind.TBar;
    }

    /// <summary>
    /// The reference starter resort (starter-resort-economy "Reference starter resort", design D2): two 400 m Button
    /// lifts and a 640 m T-bar side by side on the lower slopes above the main road, four 600 m slopes served by them,
    /// a default Parking lot on a short road off the main road, a Lift pass office, a Small Regular apartment and one
    /// mechanic (at the maintenance garage the game needs to hire one), with default prices and research None. The one
    /// place that defines it: the season run, its tests and the paper target read it from here.
    /// </summary>
    public sealed class StarterResort
    {
        public const string ButtonWestName = "Button lift (west)";
        public const string ButtonEastName = "Button lift (east)";
        public const string TBarName = "T-bar";
        public const string ParkingLotName = "Parking lot";
        public const string RoadName = "Road to the parking lot";
        public const string PassOfficeName = "Lift pass office";
        public const string ApartmentName = "Small Regular apartment";
        public const string GarageName = "Maintenance garage";

        public StarterResort(IEnumerable<StarterPart> parts, int mechanics = 1, ResearchBudget research = ResearchBudget.None)
        {
            Parts = (parts ?? throw new ArgumentNullException(nameof(parts))).ToList();
            Mechanics = mechanics;
            Research = research;
        }

        /// <summary>The structures in build order: lifts first, then slopes, then the road, lot and buildings.</summary>
        public IReadOnlyList<StarterPart> Parts { get; }

        /// <summary>Mechanics hired after building.</summary>
        public int Mechanics { get; }

        public ResearchBudget Research { get; }

        public IEnumerable<StarterPart> OfKind(StarterPartKind kind) => Parts.Where(p => p.Kind == kind);

        public StarterPart Part(string name) => Parts.First(p => p.Name == name);

        /// <summary>A copy with the part named <paramref name="replacement"/>.Name replaced.</summary>
        public StarterResort With(StarterPart replacement) =>
            new StarterResort(Parts.Select(p => p.Name == replacement.Name ? replacement : p), Mechanics, Research);

        // The spots on the shipped map (found by a search over the start area). The valley floor lies at about 1,200 m
        // below z = 500 m; above it the lower slopes rise northwards at about 18°, crossed by the mountain road's
        // switchbacks, so the three lifts run north-west (40° west of north) between them. The main road runs west-east
        // along z = 465 m; the road, the lot and the buildings stand on the valley floor south of it.
        /// <summary>The shipped reference starter resort.</summary>
        public static StarterResort Reference => new StarterResort(new[]
        {
            new StarterPart(ButtonWestName, StarterPartKind.ButtonLift, 400f, 0f, new float2(1840f, 540f), new float2(1595.7f, 831.1f)),
            new StarterPart(TBarName, StarterPartKind.TBar, 640f, 0f, new float2(2000f, 560f), new float2(1598.3f, 1038.8f)),
            new StarterPart(ButtonEastName, StarterPartKind.ButtonLift, 400f, 0f, new float2(2200f, 540f), new float2(1955.7f, 831.1f)),
            new StarterPart("Slope 1 (T-bar to its base)", StarterPartKind.Slope, 600f, 0f,
                new float2(1612.4f, 1077.0f), new float2(2041.3f, 565.8f)),
            new StarterPart("Slope 2 (T-bar to the west Button lift)", StarterPartKind.Slope, 600f, 0f,
                new float2(1556.4f, 1040.4f), new float2(1685.2f, 886.2f), new float2(1883.1f, 536.9f)),
            new StarterPart("Slope 3 (west Button lift loop)", StarterPartKind.Slope, 600f, 0f,
                new float2(1555.7f, 830.1f), new float2(1597.1f, 733.7f), new float2(1541.4f, 664.5f), new float2(1833.3f, 499.2f)),
            new StarterPart("Slope 4 (east Button lift loop)", StarterPartKind.Slope, 600f, 0f,
                new float2(1955.1f, 875.9f), new float2(2193.5f, 723.2f), new float2(2328.5f, 723.8f), new float2(2245.3f, 530.1f)),
            new StarterPart(RoadName, StarterPartKind.Road, 0f, 0f, new float2(2050f, 465f), new float2(2050f, 420f)),
            new StarterPart(ParkingLotName, StarterPartKind.ParkingLot, 0f, 0f, new float2(2050f, 399.5f)),
            new StarterPart(PassOfficeName, StarterPartKind.PassOffice, 0f, 0f, new float2(2150f, 430f)),
            new StarterPart(ApartmentName, StarterPartKind.Apartment, 0f, 0f, new float2(1950f, 430f)),
            new StarterPart(GarageName, StarterPartKind.Garage, 0f, 0f, new float2(2350f, 420f)),
        });
    }
}
