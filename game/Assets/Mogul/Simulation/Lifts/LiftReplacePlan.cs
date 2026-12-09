using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// What a confirmed replacement builds when its works finish (game-play-lift-upgrades design §4, §7): the target type,
    /// the station positions and the supports, stored so loading does not solve the line again.
    /// </summary>
    public sealed class LiftReplacePlan
    {
        public LiftReplacePlan(string targetTypeId, float2 basePosition, float2 topPosition, IReadOnlyList<float> towers = null,
            float midAlong = float.NaN, long price = 0)
        {
            TargetTypeId = targetTypeId ?? throw new ArgumentNullException(nameof(targetTypeId));
            Base = basePosition;
            Top = topPosition;
            Towers = towers != null ? new List<float>(towers) : new List<float>();
            MidAlong = midAlong;
            Price = price;
        }

        /// <summary>The lift type the old lift is replaced by.</summary>
        public string TargetTypeId { get; }

        /// <summary>The base station on the map (x, z): the old lift's.</summary>
        public float2 Base { get; }

        /// <summary>The top station on the map (x, z): the old lift's.</summary>
        public float2 Top { get; }

        /// <summary>
        /// The towers' distances along the line (m) for a gondola or cable car; empty for a tow lift, whose poles are
        /// placed automatically.
        /// </summary>
        public IReadOnlyList<float> Towers { get; }

        /// <summary>A gondola's mid-station distance along the line (m); NaN for none.</summary>
        public float MidAlong { get; }

        /// <summary>What the replacement cost (Tl), for the panel; charged when it was confirmed.</summary>
        public long Price { get; }
    }
}
