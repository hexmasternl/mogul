using Mogul.Simulation.Maintenance;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Maintenance
{
    /// <summary>
    /// One mechanic out on a round (game-play-lift-maintenance design §7): the figure and their snowmobile. Riding, the
    /// figure sits on the snowmobile, which follows the ground with the slope's pitch. At the station the snowmobile
    /// stays parked where it stopped and the figure stands beside it, blending between seated and standing while
    /// stepping off and on, and leaning in to the work while working. Hidden while the mechanic is at the garage.
    /// </summary>
    public sealed class MechanicView : MonoBehaviour
    {
        /// <summary>How far beside the parked snowmobile the figure stands, metres (to the station side).</summary>
        public const float StandAside = 1.2f;

        /// <summary>The seat height above the snowmobile's ground point, metres.</summary>
        public const float SeatHeight = 0.45f;

        /// <summary>The forward lean of the working pose, degrees.</summary>
        public const float WorkLean = 20f;

        [SerializeField] private int _mechanicId;
        [SerializeField] private Transform _snowmobile;
        [SerializeField] private Transform _figure;

        public int MechanicId => _mechanicId;

        public Transform Snowmobile => _snowmobile;

        public Transform Figure => _figure;

        /// <summary>How far the figure is from seated (0) to standing (1).</summary>
        public float Standing { get; private set; }

        public void Configure(int mechanicId, Transform snowmobile, Transform figure)
        {
            _mechanicId = mechanicId;
            _snowmobile = snowmobile;
            _figure = figure;
        }

        /// <summary>
        /// Places the view for <paramref name="mechanic"/> at <paramref name="position"/> (the interpolated ground point)
        /// heading <paramref name="heading"/> degrees, pitched <paramref name="pitch"/> degrees nose-up.
        /// </summary>
        public void Apply(Mechanic mechanic, float3 position, float heading, float pitch)
        {
            var shown = mechanic.Activity != MechanicActivity.Idle;
            if (gameObject.activeSelf != shown)
            {
                gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            if (!_figure.gameObject.activeSelf)
            {
                _figure.gameObject.SetActive(true);
            }

            var rotation = Quaternion.Euler(-pitch, heading, 0f);
            _snowmobile.SetPositionAndRotation(position, rotation);
            Standing = StandingOf(mechanic);
            var upright = Quaternion.Euler(0f, heading, 0f);
            var seat = (Vector3)position + rotation * new Vector3(0f, SeatHeight - 0.45f, -0.3f);
            var stand = (Vector3)position + upright * new Vector3(-StandAside, 0f, 0f);
            _figure.SetPositionAndRotation(Vector3.Lerp(seat, stand, Standing), Quaternion.Slerp(rotation, upright, Standing));
            if (mechanic.Activity == MechanicActivity.Working)
            {
                _figure.rotation = upright * Quaternion.Euler(WorkLean, 0f, 0f);
            }
        }

        /// <summary>0 while riding, 1 while working, blending over the step-off and step-on seconds.</summary>
        /// <summary>
        /// Draws a groomer driver's snowmobile (game-play-mechanic-pool task 3.3): with the seated figure while riding to
        /// or from another garage, alone while parked beside the groomer's garage, hidden in its own spot (the garage
        /// draws the parked snowmobile then).
        /// </summary>
        public void ApplyDriver(Mogul.Simulation.Grooming.DriverPlace place, float altitude)
        {
            var shown = !place.AtHome;
            if (gameObject.activeSelf != shown)
            {
                gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            var position = new Vector3(place.Position.x, altitude, place.Position.y);
            var rotation = Quaternion.Euler(0f, place.Heading, 0f);
            _snowmobile.SetPositionAndRotation(position, rotation);
            Standing = 0f;
            if (_figure.gameObject.activeSelf != place.Riding)
            {
                _figure.gameObject.SetActive(place.Riding); // parked: the driver is in the groomer
            }

            _figure.SetPositionAndRotation(position + rotation * new Vector3(0f, SeatHeight - 0.45f, -0.3f), rotation);
        }

        public static float StandingOf(Mechanic mechanic)
        {
            var blend = (float)math.saturate(mechanic.RemainingSeconds / MaintenanceSystem.StepOffSeconds);
            switch (mechanic.Activity)
            {
                case MechanicActivity.SteppingOff:
                    return 1f - blend;
                case MechanicActivity.Working:
                    return 1f;
                case MechanicActivity.SteppingOn:
                    return blend;
                default:
                    return 0f;
            }
        }
    }
}
