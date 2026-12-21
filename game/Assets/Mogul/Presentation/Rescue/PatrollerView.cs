using Mogul.Simulation.Rescue;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Rescue
{
    /// <summary>
    /// One ski patroller out on a rescue (game-play-ski-patrol-rescue design §7): the medic figure on their snowmobile
    /// with rescue sled. Riding, the figure sits on the snowmobile, which follows the ground with the slope's pitch.
    /// At the injured skier the snowmobile stays where it stopped and the figure stands beside it, bent over the
    /// patient while treating. Hidden while the patroller is at the station: the station draws the parked vehicle.
    /// </summary>
    public sealed class PatrollerView : MonoBehaviour
    {
        /// <summary>How far beside the stopped snowmobile the figure stands, metres (to the patient's side).</summary>
        public const float StandAside = 1.2f;

        /// <summary>The <i>resting sitting</i> clip's bench height: the figure's origin goes this far below the seat top.</summary>
        public const float ClipSeatHeight = 0.45f;

        /// <summary>Where the figure's origin goes on a snowmobile without a <c>Seat</c> marker (the stand-in of tests).</summary>
        public static readonly Vector3 SeatOffset = new Vector3(0f, 0.35f, -0.15f);

        /// <summary>
        /// The medic clips: seated on the snowmobile, standing over the patient. The figure library has no kneeling
        /// clip; the treating pose is the standing hold clip with the figure leaning in (<see cref="TreatLean"/>).
        /// </summary>
        public const string SittingClip = "Rest_Sit";

        public const string TreatingClip = "Stand_Hold";

        /// <summary>How far the figure leans in towards the patient while treating, degrees.</summary>
        public const float TreatLean = 25f;

        [SerializeField] private int _patrollerId;
        [SerializeField] private Transform _snowmobile;
        [SerializeField] private Transform _figure;

        private Mogul.Presentation.Staff.StaffFigure _staff;
        private Mogul.Presentation.Buildings.Services.ServiceVehicleView _vehicle;
        private Vector3 _seatLocal = SeatOffset;

        public int PatrollerId => _patrollerId;

        public Transform Snowmobile => _snowmobile;

        public Transform Figure => _figure;

        /// <summary>How far the figure is from seated (0) to standing at the patient (1).</summary>
        public float Standing { get; private set; }

        /// <summary>Whether the snowmobile's headlight and tail light are lit (while it moves).</summary>
        public bool LampsLit => _vehicle != null && _vehicle.LampsLit;

        public void Configure(int patrollerId, Transform snowmobile, Transform figure)
        {
            _patrollerId = patrollerId;
            _snowmobile = snowmobile;
            _figure = figure;
            _vehicle = snowmobile != null ? snowmobile.GetComponent<Mogul.Presentation.Buildings.Services.ServiceVehicleView>() : null;
            _seatLocal = _vehicle != null && _vehicle.Seat != null
                ? _vehicle.Seat.localPosition - new Vector3(0f, ClipSeatHeight, 0f)
                : SeatOffset;
        }

        /// <summary>
        /// Places the view for <paramref name="patroller"/> at <paramref name="position"/> (the interpolated ground
        /// point, scene height) heading <paramref name="heading"/> degrees, pitched <paramref name="pitch"/> nose-up.
        /// </summary>
        public void Apply(Patroller patroller, float3 position, float heading, float pitch)
        {
            var shown = patroller.Activity != PatrollerActivity.Idle;
            if (gameObject.activeSelf != shown)
            {
                gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            var rotation = Quaternion.Euler(-pitch, heading, 0f);
            _snowmobile.SetPositionAndRotation(position, rotation);
            Standing = StandingOf(patroller);
            var upright = Quaternion.Euler(0f, heading, 0f);
            var seat = (Vector3)position + rotation * _seatLocal;
            // Treating: the snowmobile stops short and to the left of the patient (RescueSystem.StopNear), so the
            // patient lies ahead on its right; the medic stands between the two, facing the patient, leaning in.
            var standLocal = new Vector3(StandAside, 0f, RescueSystem.StopShort * 0.45f);
            var stand = (Vector3)position + upright * standLocal;
            var toPatient = new Vector3(RescueSystem.StopLeft, 0f, RescueSystem.StopShort) - standLocal;
            var yaw = Mathf.Atan2(toPatient.x, toPatient.z) * Mathf.Rad2Deg;
            var facing = upright * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(TreatLean * Standing, 0f, 0f);
            _figure.SetPositionAndRotation(Vector3.Lerp(seat, stand, Standing), Quaternion.Slerp(upright, facing, Standing));
            if (_vehicle != null && _vehicle.LampsLit != patroller.IsRiding)
            {
                _vehicle.SetLamps(patroller.IsRiding);
            }

            SetClip(Standing < 0.5f ? SittingClip : TreatingClip);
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

        /// <summary>0 while riding, 1 while treating or handing over, blending over the step-off and step-on seconds.</summary>
        public static float StandingOf(Patroller patroller)
        {
            var blend = (float)math.saturate(patroller.RemainingSeconds / RescueSystem.StepOffSeconds);
            switch (patroller.Activity)
            {
                case PatrollerActivity.SteppingOff:
                    return 1f - blend;
                case PatrollerActivity.Treating:
                case PatrollerActivity.HandingOver:
                    return 1f;
                case PatrollerActivity.SteppingOn:
                    return blend;
                default:
                    return 0f;
            }
        }
    }
}
