using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Saving;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Saving roads, stops, lines and cars (format 35, game-play-parking-roads-shuttle task 7.1).</summary>
    public sealed partial class GameSession
    {
        private InfrastructureSnapshot CaptureInfrastructure()
        {
            var s = new InfrastructureSnapshot { NextRoadId = Roads.NextId };
            foreach (var r in Roads.Roads)
            {
                if (!r.Fixed)
                {
                    s.Roads.Add(new RoadSnapshot { Id = r.Id, Points = r.Points.Select(p => new Vec2 { X = p.x, Y = p.y }).ToList() });
                }
            }

            return s;
        }

        private void RestoreInfrastructure(InfrastructureSnapshot s)
        {
            var valley = Roads.Roads.FirstOrDefault(r => r.Fixed)?.Points.ToArray() ?? Mogul.Simulation.Infrastructure.InfrastructureTuning.ValleyRoad;
            Roads.Clear();
            Roads.SetFixed(valley);
            if (s != null)
            {
                foreach (var r in s.Roads ?? new List<RoadSnapshot>())
                {
                    Roads.Restore(r.Id, r.Points.Select(p => new float2(p.X, p.Y)).ToList());
                }

                Roads.NextId = math.max(Roads.NextId, s.NextRoadId);
            }
        }
    }
}
