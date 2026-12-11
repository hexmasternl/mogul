using System;
using Mogul.Simulation.Structures;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The bridge from the details panel (UI) to the move tool (Tools), which UI cannot see
    /// (game-play-demolish-move-structures design §8): the tool sets <see cref="MoveStarter"/>, the Move button calls
    /// <see cref="StartMove"/>.
    /// </summary>
    public static class StructureActions
    {
        /// <summary>Starts the move preview for a structure; false when it cannot start. Set by the move tool.</summary>
        public static Func<StructureRef, bool> MoveStarter { get; set; }

        /// <summary>Starts moving <paramref name="structure"/>; false when no move tool is there or another tool runs.</summary>
        public static bool StartMove(StructureRef structure) => MoveStarter != null && MoveStarter(structure);

        /// <summary>Raised after a demolition was confirmed from a details panel: the panel closes (structure-demolition "Panel closes").</summary>
        public static event Action<StructureRef> Demolished;

        public static void RaiseDemolished(StructureRef structure) => Demolished?.Invoke(structure);
    }
}
