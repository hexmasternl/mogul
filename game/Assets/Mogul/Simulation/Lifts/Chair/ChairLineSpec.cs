using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Detachable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>
    /// The limits and geometry a chairlift line is checked and built with (chair-lift-build-tool "Limits of the chosen
    /// type"): one shape for both chairlift families, so the line checker and the build tool serve fixed-grip and
    /// detachable chairlifts alike. Prices come from the price list by <see cref="TypeId"/>.
    /// </summary>
    public interface IChairLineSpec
    {
        string TypeId { get; }

        string DisplayName { get; }

        /// <summary>True for a detachable chairlift (level terminals, chairs slow down in the stations).</summary>
        bool IsDetachable { get; }

        /// <summary>Length between the bullwheels (m).</summary>
        float MinLength { get; }

        float MaxLength { get; }

        /// <summary>Steepest gradient of any part between two supports (degrees).</summary>
        float MaxGradientDeg { get; }

        /// <summary>Longest span between two supports (m).</summary>
        float MaxSpan { get; }

        /// <summary>Distance between the up and down cables (m).</summary>
        float Gauge { get; }

        int Seats { get; }

        /// <summary>Nominal distance between chairs on the cable (m).</summary>
        float Spacing { get; }

        float MaxSpeed { get; }

        /// <summary>Cable height above the station ground (m).</summary>
        float StationCableHeight { get; }

        /// <summary>From the grip on the cable down to the seat (m).</summary>
        float GripToSeat { get; }

        /// <summary>A seat stays this high above the ground outside the station zones (m).</summary>
        float SeatClearance { get; }

        /// <summary>No seat clearance is needed this close to either bullwheel (m).</summary>
        float StationZone { get; }

        /// <summary>Where Fill in towers puts the tower nearest a station (m from its bullwheel).</summary>
        float EndTowerDistance { get; }

        /// <summary>The level stretch through each station a tower cannot stand in (m; 0 for a fixed-grip station).</summary>
        float TerminalLength { get; }

        int MinTowerHeight { get; }

        int MaxTowerHeight { get; }

        /// <summary>Sag of every line span, as a fraction of its length.</summary>
        float SagFraction { get; }

        /// <summary>The station hall behind the bullwheel, beyond it up the line, and either side of the cables (m).</summary>
        float HallBehind { get; }

        float HallBeyond { get; }

        float HallSide { get; }

        /// <summary>Capacity at full speed with the nominal spacing (skiers per hour).</summary>
        float NominalCapacity { get; }

        /// <summary>The line record of this type.</summary>
        CableLiftLine Line(float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers);
    }

    /// <summary>The <see cref="IChairLineSpec"/> of a fixed-grip or a detachable chairlift type.</summary>
    public sealed class ChairLineSpec : IChairLineSpec
    {
        private ChairLineSpec()
        {
        }

        public string TypeId { get; private set; }

        public string DisplayName { get; private set; }

        public bool IsDetachable { get; private set; }

        public float MinLength { get; private set; }

        public float MaxLength { get; private set; }

        public float MaxGradientDeg { get; private set; }

        public float MaxSpan { get; private set; }

        public float Gauge { get; private set; }

        public int Seats { get; private set; }

        public float Spacing { get; private set; }

        public float MaxSpeed { get; private set; }

        public float StationCableHeight { get; private set; }

        public float GripToSeat { get; private set; }

        public float SeatClearance { get; private set; }

        public float StationZone { get; private set; }

        public float EndTowerDistance { get; private set; }

        public float TerminalLength { get; private set; }

        public int MinTowerHeight { get; private set; }

        public int MaxTowerHeight { get; private set; }

        public float SagFraction { get; private set; }

        public float HallBehind { get; private set; }

        public float HallBeyond { get; private set; }

        public float HallSide { get; private set; }

        public float NominalCapacity { get; private set; }

        public static ChairLineSpec From(in ChairLiftType type) => new ChairLineSpec
        {
            TypeId = type.Id,
            DisplayName = type.DisplayName,
            IsDetachable = false,
            MinLength = type.MinLength,
            MaxLength = type.MaxLength,
            MaxGradientDeg = type.MaxGradientDeg,
            MaxSpan = type.MaxSpan,
            Gauge = type.Gauge,
            Seats = type.Seats,
            Spacing = type.NominalSpacing,
            MaxSpeed = type.MaxSpeed,
            StationCableHeight = ChairLiftCatalogue.StationCableHeight,
            GripToSeat = ChairLiftCatalogue.GripToSeat,
            SeatClearance = ChairLineDesigner.SeatClearance,
            StationZone = ChairLineDesigner.StationZone,
            TerminalLength = 0f,
            EndTowerDistance = ChairLineDesigner.EndTowerDistance,
            MinTowerHeight = ChairTower.MinHeight,
            MaxTowerHeight = ChairTower.MaxHeight,
            SagFraction = ChairCablePath.SagFraction,
            HallBehind = 6f,
            HallBeyond = 10f,
            HallSide = 3f,
            NominalCapacity = ChairLiftFigures.NominalCapacity(type),
        };

        public static ChairLineSpec From(in DetachableLiftType type) => new ChairLineSpec
        {
            TypeId = type.Id,
            DisplayName = type.DisplayName,
            IsDetachable = true,
            MinLength = type.MinLength,
            MaxLength = type.MaxLength,
            MaxGradientDeg = type.MaxGradientDeg,
            MaxSpan = type.MaxSpan,
            Gauge = type.Gauge,
            Seats = type.Seats,
            Spacing = type.NominalSpacing,
            MaxSpeed = type.MaxSpeed,
            StationCableHeight = DetachableLiftCatalogue.StationCableHeight,
            GripToSeat = DetachableLiftCatalogue.GripToSeat,
            SeatClearance = DetachableLineDesigner.SeatClearance,
            StationZone = DetachableLineDesigner.TerminalZone,
            TerminalLength = DetachableTrack.TerminalLength,
            EndTowerDistance = DetachableLineDesigner.EndTowerDistance,
            MinTowerHeight = DetachableLiftCatalogue.MinTowerHeight,
            MaxTowerHeight = DetachableLiftCatalogue.MaxTowerHeight,
            SagFraction = DetachableCablePath.SagFraction,
            HallBehind = 8f,
            HallBeyond = DetachableTrack.TerminalLength + 4f,
            HallSide = 4f,
            NominalCapacity = DetachableLiftFigures.NominalCapacity(type),
        };

        /// <summary>The spec of a chairlift or detachable type id, or null when the id is neither.</summary>
        public static ChairLineSpec Of(string typeId)
        {
            if (ChairLiftCatalogue.TryGet(typeId, out var chair))
            {
                return From(chair);
            }

            return DetachableLiftCatalogue.TryGet(typeId, out var detachable) ? From(detachable) : null;
        }

        /// <summary>Every chairlift type, fixed-grip first, then the detachables.</summary>
        public static IEnumerable<ChairLineSpec> All()
        {
            foreach (var t in ChairLiftCatalogue.All)
            {
                yield return From(t);
            }

            foreach (var t in DetachableLiftCatalogue.All)
            {
                yield return From(t);
            }
        }

        public CableLiftLine Line(float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers) =>
            IsDetachable
                ? new DetachableLiftLine(TypeId, baseGround, topGround, towers)
                : new ChairLiftLine(TypeId, baseGround, topGround, towers);

        public override string ToString() => TypeId;
    }
}
