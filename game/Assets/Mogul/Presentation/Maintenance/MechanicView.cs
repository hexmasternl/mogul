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

        /// <summary>The <i>resting sitting</i> clip's bench height: the figure's origin goes this far below the seat top.</summary>
        public const float ClipSeatHeight = 0.45f;

        /// <summary>
        /// Where the worker figure's origin goes on a snowmobile without a <c>Seat</c> marker (the plain stand-in of tests
        /// without a prefab set), local frame, +Z the nose: the model's Seat point (0, 0.80, -0.15) minus
        /// <see cref="ClipSeatHeight"/>. With the model, <see cref="SeatLocal"/> comes from its Seat marker
        /// (game-art-detail-service-vehicles 3.5, decision 7; review_staff.py SEAT_OFFSET).
        /// </summary>
        public static readonly Vector3 SeatOffset = new Vector3(0f, 0.35f, -0.15f);

        /// <summary>The worker clips: seated on the snowmobile, standing at the station (design §5).</summary>
        public const string SittingClip = "Rest_Sit";

        public const string StandingClip = "Rest_Stand";

        [SerializeField] private int _mechanicId;
        [SerializeField] private Transform _snowmobile;
        [SerializeField] private Transform _figure;

        private Mogul.Presentation.Staff.StaffFigure _staff;
        private Mogul.Presentation.Buildings.Services.ServiceVehicleView _vehicle;
        private Vector3 _seatLocal = SeatOffset;

        /// <summary>The figure's origin on the snowmobile (local frame): the Seat marker minus the clip's bench height.</summary>
        public Vector3 SeatLocal => _seatLocal;

        /// <summary>Whether the snowmobile's headlight and tail light are lit (while it moves).</summary>
        public bool LampsLit => _vehicle != null && _vehicle.LampsLit;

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
            _vehicle = snowmobile != null ? snowmobile.GetComponent<Mogul.Presentation.Buildings.Services.ServiceVehicleView>() : null;
            _seatLocal = _vehicle != null && _vehicle.Seat != null
                ? _vehicle.Seat.localPosition - new Vector3(0f, ClipSeatHeight, 0f)
                : SeatOffset;
        }

        private void SetLamps(bool lit)
        {
            if (_vehicle != null && _vehicle.LampsLit != lit)
            {
                _vehicle.SetLamps(lit);
            }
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
            var seat = (Vector3)position + rotation * _seatLocal;
            SetLamps(mechanic.IsRiding); // lit while the snowmobile moves, dark while parked at the station
            var stand = (Vector3)position + upright * new Vector3(-StandAside, 0f, 0f);
            // Working: standing beside the snowmobile on the station side, facing the station (−X of the snowmobile).
            var facingStation = upright * Quaternion.Euler(0f, -90f, 0f);
            _figure.SetPositionAndRotation(Vector3.Lerp(seat, stand, Standing), Quaternion.Slerp(upright, facingStation, Standing));
            SetClip(Standing < 0.5f ? SittingClip : StandingClip);
        }

        private void SetClip(string clip)
        {
            if (_staff == null)
            {
                _staff = _figure.GetComponent<Mogul.Presentation.Staff.StaffFigure>();
            }

            if (_staff != null)
            {
                _staff.Clip = clip;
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

            _figure.SetPositionAndRotation(position + rotation * _seatLocal, rotation);
            SetLamps(place.Riding); // lit riding to or from another garage, dark parked beside the groomer's garage
            SetClip(SittingClip);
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
