using System.Collections.Generic;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// A replacement checked on the existing line (lift-replacement "Preview on the existing line"): the new type's line
    /// plan on the old stations with its supports filled in, its price and its work time. Exactly one of the plans is
    /// set, by the target's family. Changes nothing.
    /// </summary>
    public sealed class LiftReplacePreview
    {
        internal LiftReplacePreview(int liftId, string targetTypeId, float2 basePosition, float2 topPosition)
        {
            LiftId = liftId;
            TargetTypeId = targetTypeId;
            Base = basePosition;
            Top = topPosition;
        }

        /// <summary>The lift being replaced.</summary>
        public int LiftId { get; }

        public string TargetTypeId { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        /// <summary>The tow line, when the target is a tow lift.</summary>
        public TowLinePlan TowPlan { get; internal set; }

        /// <summary>The gondola line, when the target is a gondola.</summary>
        public GondolaLinePlan GondolaPlan { get; internal set; }

        /// <summary>The cable car line, when the target is a cable car.</summary>
        public CableCarLinePlan CableCarPlan { get; internal set; }

        /// <summary>Whether the target type is researched; a locked type can't be chosen.</summary>
        public bool IsUnlocked { get; internal set; }

        /// <summary>Whether the new type's line passes every check on the existing stations.</summary>
        public bool IsLineValid => TowPlan?.IsValid ?? GondolaPlan?.IsValid ?? CableCarPlan?.IsValid ?? false;

        /// <summary>Whether the replacement can be confirmed (money aside): unlocked and a valid line.</summary>
        public bool IsValid => IsUnlocked && IsLineValid;

        /// <summary>The new type's line price on this line (stations and length, no trees).</summary>
        public long LinePrice { get; internal set; }

        /// <summary>The old lift's line price, 20 % of which is credited.</summary>
        public long OldLinePrice { get; internal set; }

        /// <summary>What the replacement costs (Tl): the new line price minus the salvage credit, never below zero.</summary>
        public long Price { get; internal set; }

        /// <summary>How many game days the lift is closed for the replacement.</summary>
        public int WorkDays { get; internal set; }

        /// <summary>The new lift's capacity at full speed on this line (people per hour).</summary>
        public float Capacity { get; internal set; }

        /// <summary>The towers' distances along the line (gondola, cable car); empty for a tow lift.</summary>
        public IReadOnlyList<float> Towers { get; internal set; } = new List<float>();

        /// <summary>The plan the works store and build from when they finish.</summary>
        public LiftReplacePlan ToPlan() => new LiftReplacePlan(TargetTypeId, Base, Top, Towers, float.NaN, Price);
    }
}
