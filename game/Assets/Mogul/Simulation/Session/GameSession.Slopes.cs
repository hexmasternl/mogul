using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>The slope network of a game (game-play-slope-creator design §2–§4).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The built slopes and their zones, with the lifts each zone connects to.</summary>
        public SlopeNetwork SlopeNetwork { get; } = new SlopeNetwork();

        /// <summary>The top exits and base entrances of every built lift, with their names (design §4).</summary>
        public List<LiftEnds> LiftEnds() => Mogul.Simulation.Slopes.LiftEnds.Of(Lifts);

        /// <summary>
        /// Connects every slope zone to the lifts whose exit or entrance lies inside it. Runs when a lift or slope is
        /// built and after loading, so a lift built after a slope connects too.
        /// </summary>
        public void ConnectSlopeZones() => SlopeNetwork.Connect(LiftEnds());

        /// <summary>Whether a rectangle overlaps any built slope (slope-network "Slopes block other buildings").</summary>
        public bool OnSlope(in OrientedRect rect)
        {
            foreach (var slope in SlopeNetwork.Slopes)
            {
                if (slope.Outline.FirstOverlap(rect) >= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a building footprint overlaps any built slope.</summary>
        public bool OnSlope(in BuildingFootprint footprint)
        {
            foreach (var slope in SlopeNetwork.Slopes)
            {
                if (slope.Outline.FirstOverlap(footprint) >= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a rectangle given by its four corners in order overlaps any built slope.</summary>
        public bool OnSlope(float2[] corners)
        {
            if (corners == null || corners.Length < 4 || SlopeNetwork.Slopes.Count == 0)
            {
                return false;
            }

            var centre = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;
            var along = corners[3] - corners[0];
            var across = corners[1] - corners[0];
            return OnSlope(new OrientedRect(centre, along, math.length(along) * 0.5f, math.length(across) * 0.5f));
        }
    }
}
