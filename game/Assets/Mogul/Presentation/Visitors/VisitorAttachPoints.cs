using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>Where a rider's character origin goes, in the lift part's local space, and how it is turned.</summary>
    public readonly struct VisitorAttachment
    {
        public VisitorAttachment(Vector3 position, float yaw, bool mirror)
        {
            Position = position;
            Yaw = yaw;
            Mirror = mirror;
        }

        /// <summary>Character origin in the lift part's local space (chair: grip at the origin; T-bar: carrier mesh origin).</summary>
        public Vector3 Position { get; }

        /// <summary>Yaw about the part's +Y in radians, as <see cref="VisitorRenderInstance.Yaw"/> takes it.</summary>
        public float Yaw { get; }

        /// <summary>Use the clip mirrored in X (<see cref="VisitorRenderInstance.Mirror"/>): the right-hand T-bar place.</summary>
        public bool Mirror { get; }

        /// <summary>
        /// The attachment in world space for a lift part drawn with <paramref name="partToWorld"/> (no pitch or roll
        /// expected beyond a chair's swing; yaw is taken from the part's forward axis).
        /// </summary>
        public (Vector3 Position, float Yaw) ToWorld(Matrix4x4 partToWorld)
        {
            var forward = partToWorld.MultiplyVector(Vector3.forward);
            var partYaw = Mathf.Atan2(forward.x, forward.z);
            return (partToWorld.MultiplyPoint3x4(Position), partYaw + Yaw);
        }
    }

    /// <summary>
    /// Rider attach points on the lift models (assets-visitor-characters task 5.3), matching how the ride clips were
    /// fitted in Blender (art/blender/characters/visitors/animate_visitors.py, visitors_fit.txt). Positions are in the
    /// lift part's local space as Unity imports the FBX (Y up, +Z the chair's front / the tow's travel direction).
    /// The visitor character faces −Z in its own space, so every rider is yawed by π to face +Z.
    /// <list type="bullet">
    /// <item><c>Ride_Chair_*</c>: the origin is the place's sitting point, <see cref="ChairSeatBelowGrip"/> below the
    /// grip and <see cref="ChairSeatForward"/> forward, places <see cref="ChairSeatPitch"/> apart across the chair. The
    /// clip is authored with a rider of any height scale on this point; taller snowboarders ride at scale 1 (<see cref="ChairRideScale"/>).</item>
    /// <item><c>Ride_TBar_*</c>: the bar's riding point (the middle of the bar, <see cref="TBarRidingHeight"/> above the
    /// snow) is fixed relative to the rider origin (<see cref="TBarPointSki"/>, <see cref="TBarPointBoard"/>,
    /// character space); the clip is authored for the place left of the stem, the right place mirrors it in X. The
    /// rider scales about the bar point, so the contact holds for every height (feet within ±4.5 cm of the snow, which
    /// the T-bar's rope pull-out takes up in reality). The snowboarder's front thigh touches the end of the bar held between
    /// the legs (11-35 intersecting triangle pairs at scales 0.94-1.06; 22 in visitors_fit.txt); this is accepted.</item>
    /// <item><c>Ride_Button_*</c>: the disc is at <see cref="ButtonPoint"/> from the rider origin.</item>
    /// </list>
    /// </summary>
    public static class VisitorAttachPoints
    {
        /// <summary>Seat surface below the chair grip (Quad chair model, seat at grip − 2.70 m).</summary>
        public const float ChairSeatBelowGrip = 2.70f;

        /// <summary>Sitting point forward of the grip's vertical (seat middle).</summary>
        public const float ChairSeatForward = 0.02f;

        /// <summary>Distance between neighbouring places across a chair (2.3 m over the Quad's four places).</summary>
        public const float ChairSeatPitch = 0.575f;

        /// <summary>The ridden T-bar's riding point (bar middle) below the carrier origin: the bar underside 0.10 m lower.</summary>
        public const float TBarBarBelowOrigin = 5.27f;

        /// <summary>Height of the T-bar's riding point above the snow under the rider.</summary>
        public const float TBarRidingHeight = 0.75f;

        /// <summary>The T-bar riding point from a skier's origin (character space, left place): beside the stem, behind the thighs (the Blender fit point 0.16 m back plus 4 cm clearance: at height scale 0.94 the baked pose otherwise grazes the bar).</summary>
        public static readonly Vector3 TBarPointSki = new(-0.32f, TBarRidingHeight, 0.20f);

        /// <summary>The T-bar riding point from a snowboarder's origin (character space, left place): sideways, facing the stem.</summary>
        public static readonly Vector3 TBarPointBoard = new(-0.675f, TBarRidingHeight, 0f);

        /// <summary>The button disc from the rider origin (character space).</summary>
        public static readonly Vector3 ButtonPoint = new(0f, 0.75f, 0.02f);

        /// <summary>Riders face the part's +Z: the character faces −Z, so yaw by π.</summary>
        public const float RiderYaw = Mathf.PI;

        /// <summary>Place <paramref name="place"/> (0 = −X side) of a chair with <paramref name="seats"/> places; the rider scales about the sitting point.</summary>
        public static VisitorAttachment Chair(int seats, int place)
        {
            var x = (place - (seats - 1) * 0.5f) * ChairSeatPitch;
            return new VisitorAttachment(new Vector3(x, -ChairSeatBelowGrip, ChairSeatForward), RiderYaw, false);
        }

        /// <summary>
        /// The height scale to draw a seated rider with. Ride_Chair_Board rests the board on the footrest with its tail
        /// just clear of the footrest's middle strut at scale 1, so taller snowboarders ride at scale 1 (a seated 6%
        /// difference is not visible at game distance); skiers and shorter snowboarders keep their own scale.
        /// </summary>
        public static float ChairRideScale(VisitorSport sport, float heightScale)
            => sport == VisitorSport.Snowboard ? Mathf.Min(heightScale, 1f) : heightScale;

        /// <summary>
        /// Place on a ridden T-bar carrier: <paramref name="rightOfStem"/> false is the authored place (−X side),
        /// true mirrors the clip.
        /// </summary>
        public static VisitorAttachment TBar(VisitorSport sport, bool rightOfStem, float heightScale = 1f)
        {
            var bar = new Vector3(0f, -TBarBarBelowOrigin, 0f);
            return AtRidingPoint(bar, sport == VisitorSport.Snowboard ? TBarPointBoard : TBarPointSki, rightOfStem, heightScale);
        }

        /// <summary>A rider whose <paramref name="pointInRider"/> (character space) must sit on <paramref name="ridingPoint"/> (part space).</summary>
        public static VisitorAttachment AtRidingPoint(Vector3 ridingPoint, Vector3 pointInRider, bool mirror, float heightScale = 1f)
        {
            // Mirror X, then yaw by π: (x, y, z) → (∓x, y, −z), then the height scale: the rider scales about the riding point.
            var turned = new Vector3(mirror ? pointInRider.x : -pointInRider.x, pointInRider.y, -pointInRider.z);
            return new VisitorAttachment(ridingPoint - turned * heightScale, RiderYaw, mirror);
        }

        /// <summary>The character-space to part-space matrix of an attachment at <paramref name="heightScale"/>, as the shader applies it.</summary>
        public static Matrix4x4 CharacterToPart(VisitorAttachment attachment, float heightScale)
        {
            var mirror = attachment.Mirror ? new Vector3(-1f, 1f, 1f) : Vector3.one;
            return Matrix4x4.TRS(attachment.Position, Quaternion.Euler(0f, attachment.Yaw * Mathf.Rad2Deg, 0f), Vector3.one * heightScale)
                * Matrix4x4.Scale(mirror);
        }
    }
}
