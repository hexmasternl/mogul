using System.Collections.Generic;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Session
{
    /// <summary>The network warnings of a lift or slope demolition (game-play-demolish-move-structures design §4).</summary>
    public sealed partial class GameSession
    {
        partial void AddNetworkWarnings(DemolitionQuote quote)
        {
            var target = quote.Structure;
            if (target.Kind != StructureKind.Lift && target.Kind != StructureKind.Slope)
            {
                return; // structure-demolition "Nothing disconnected"
            }

            var lifts = new List<ImpactLift>();
            var exits = new Dictionary<int, List<int>>();
            var entrances = new Dictionary<int, List<int>>();
            foreach (var zone in SlopeNetwork.Zones)
            {
                foreach (var id in zone.ExitLifts)
                {
                    (exits.TryGetValue(id, out var l) ? l : exits[id] = new List<int>()).Add(zone.Id);
                }

                foreach (var id in zone.EntranceLifts)
                {
                    (entrances.TryGetValue(id, out var l) ? l : entrances[id] = new List<int>()).Add(zone.Id);
                }
            }

            foreach (var end in LiftEnds())
            {
                exits.TryGetValue(end.LiftId, out var ex);
                entrances.TryGetValue(end.LiftId, out var en);
                lifts.Add(new ImpactLift(end.LiftId, Facts.For(new StructureRef(StructureKind.Lift, end.LiftId))?.Name ?? end.Name, ex, en));
            }

            var slopes = new List<ImpactSlope>();
            foreach (var s in SlopeNetwork.Slopes)
            {
                if (!IsSlopeClosing(s.Id) || s.Id == target.Id && target.Kind == StructureKind.Slope)
                {
                    slopes.Add(new ImpactSlope(s.Id, Facts.For(new StructureRef(StructureKind.Slope, s.Id))?.Name ?? "Slope " + s.Id, s.StartZoneId, s.EndZoneId));
                }
            }

            quote.Warnings.AddRange(DemolitionImpact.Warnings(lifts, slopes,
                target.Kind == StructureKind.Lift ? target.Id : -1, target.Kind == StructureKind.Slope ? target.Id : -1));
        }
    }
}
