using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// A built slope (slope-network spec): an edge of the slope network from its start zone to its end zone, with a
    /// centre line through its control points and one width. The centre line, segments and colour are derived from
    /// the control points and the ground; only the control points, width and zones are saved.
    /// </summary>
    public sealed class Slope
    {
        private readonly float2[] _controlPoints;

        public Slope(int id, int startZoneId, int endZoneId, IReadOnlyList<float2> controlPoints, float width, HeightField field)
        {
            if (controlPoints == null || controlPoints.Count < 2)
            {
                throw new ArgumentException("A slope needs at least its start and end points.", nameof(controlPoints));
            }

            Id = id;
            StartZoneId = startZoneId;
            EndZoneId = endZoneId;
            _controlPoints = new float2[controlPoints.Count];
            for (var i = 0; i < controlPoints.Count; i++)
            {
                _controlPoints[i] = controlPoints[i];
            }

            Width = width;
            Refresh(field);
        }

        public int Id { get; }

        public int StartZoneId { get; }

        public int EndZoneId { get; }

        /// <summary>Start zone centre, bend points, end zone centre (map X/Z).</summary>
        public IReadOnlyList<float2> ControlPoints => _controlPoints;

        /// <summary>The slope's one width (metres).</summary>
        public float Width { get; }

        public float HalfWidth => Width * 0.5f;

        /// <summary>The centre line sampled every metre and its heights on the ground; recomputed by <see cref="Refresh"/>.</summary>
        public SlopeProfile Profile { get; private set; }

        /// <summary>The slope's length along its centre line (metres, map space).</summary>
        public float Length => Profile.Length;

        /// <summary>The slope's steepness colour: the colour of its steepest segment. Groomer kinds follow this colour.</summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour SteepnessColour => Profile.Colour;

        /// <summary>
        /// The slope's colour (slope-network "Difficulty from the steepest stretch"): its steepness colour, raised to the
        /// way-on colour when it is merged into another slope (slope-junctions "Merged slope colour"). Derived by the
        /// network it belongs to, never stored.
        /// </summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour Colour => Network?.ColourOf(this) ?? SteepnessColour;

        /// <summary>The network the slope was added to (null before it is added or after it was removed).</summary>
        internal SlopeNetwork Network { get; set; }

        /// <summary>
        /// The local calendar day the slope was built (days since 1 November 2026, see <c>GameCalendar.DayIndexAt</c>);
        /// null when unknown (slopes from saves written before game-play-piste-grooming). Set once, never changed.
        /// </summary>
        public long? BuiltOnDay { get; private set; }

        /// <summary>Records the build day; ignored when one is already known (slope-grooming "Slopes record their build date").</summary>
        public void RecordBuiltOn(long day) => BuiltOnDay ??= day;

        /// <summary>The strip the slope covers (its centre line widened by half the width on each side).</summary>
        public SlopeOutline Outline { get; private set; }

        /// <summary>Recomputes the draped line, segments and colour after the ground changed.</summary>
        public void Refresh(HeightField field)
        {
            Profile = SlopeProfile.Measure(_controlPoints, field);
            Outline = new SlopeOutline(SlopePlanner.Decimate(Profile.Points, SlopePlanner.EdgeCheckStep), HalfWidth);
            Network?.ColoursChanged();
        }
    }
}
