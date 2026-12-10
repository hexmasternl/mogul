using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>The two groomer kinds (slope-grooming "Groomer kinds").</summary>
    public enum GroomerKind
    {
        /// <summary>Grooms green, blue and red slopes at 3 ha/h.</summary>
        Standard,

        /// <summary>Grooms slopes of every colour at 1.5 ha/h.</summary>
        Winch,
    }

    /// <summary>What a groomer is doing, for the garage panel (object-details-panel "Groomers in the garage panel").</summary>
    public enum GroomerActivity
    {
        AtGarage,
        Driving,
        Grooming,
        Returning,
    }

    /// <summary>The rules of a groomer kind: what it can groom and how fast.</summary>
    public static class GroomerKinds
    {
        /// <summary>Whether <paramref name="kind"/> can groom a slope whose colour from the steepest stretch is <paramref name="colour"/>.</summary>
        public static bool CanGroom(GroomerKind kind, PisteColour colour) => kind == GroomerKind.Winch || colour != PisteColour.Black;

        /// <summary>Hectares per hour before the groomer speed effect.</summary>
        public static double HectaresPerHour(GroomerKind kind) =>
            kind == GroomerKind.Winch ? GroomingRules.WinchHectaresPerHour : GroomingRules.StandardHectaresPerHour;

        /// <summary>"Standard groomer" or "Winch groomer".</summary>
        public static string NameOf(GroomerKind kind) => kind == GroomerKind.Winch ? "Winch groomer" : "Standard groomer";
    }

    /// <summary>
    /// One groomer of the fleet (design §3): groomer <see cref="Index"/> (0 or 1) of maintenance garage
    /// <see cref="GarageId"/>, its kind and its home spot on the garage's forecourt.
    /// </summary>
    public sealed class Groomer
    {
        public Groomer(int garageId, int index, int vehicleId, GroomerKind kind, float2 home)
        {
            GarageId = garageId;
            Index = index;
            VehicleId = vehicleId;
            Kind = kind;
            Home = home;
        }

        public int GarageId { get; }

        /// <summary>0 or 1: the groomer's place among its garage's groomers.</summary>
        public int Index { get; }

        /// <summary>The garage vehicle (parked piste groomer) this groomer is.</summary>
        public int VehicleId { get; }

        public GroomerKind Kind { get; }

        /// <summary>Its forecourt spot (map X/Z), where every run starts and ends.</summary>
        public float2 Home { get; }

        /// <summary>Its grooming speed with the groomer speed effect <paramref name="speedMultiplier"/>.</summary>
        public double HectaresPerHour(double speedMultiplier) => GroomerKinds.HectaresPerHour(Kind) * speedMultiplier;

        public bool CanGroom(PisteColour colour) => GroomerKinds.CanGroom(Kind, colour);
    }
}
