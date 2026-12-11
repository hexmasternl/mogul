using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>The screen a view is projected to: its size in pixels and the camera's vertical field of view.</summary>
    public readonly struct ScreenFrame
    {
        public ScreenFrame(float2 size, float verticalFieldOfView)
        {
            Size = size;
            VerticalFieldOfView = verticalFieldOfView;
        }

        public float2 Size { get; }

        /// <summary>Vertical field of view (°).</summary>
        public float VerticalFieldOfView { get; }

        public float Aspect => Size.x / math.max(Size.y, 1f);
    }

    /// <summary>
    /// The pure maths of the focus-point orbit camera (navigation design §1, §4–7). World space is the Game scene's:
    /// x east, y up (m above the valley floor), z north. A <see cref="CameraView"/> plus the world Y of its focus point
    /// gives the camera's pose. Terrain comes in as a delegate that returns the ground's world Y at a map x/z.
    /// </summary>
    public static class CameraRigMath
    {
        /// <summary>A drag ray that meets its plane further away than this is skipped (design §4).</summary>
        public const float MaxRayDistance = 6000f;

        /// <summary>Step of the clearance raise (design §7).</summary>
        public const float ClearanceStep = 0.5f;

        public const int ClearanceIterations = 40;

        /// <summary>Step of the clearance raise after the 40 fine steps.</summary>
        public const float CoarseClearanceStep = 2f;

        /// <summary>The camera–focus midpoint must stay at least this far above the ground (m).</summary>
        public const float MidpointClearance = 1f;

        public static float WrapHeading(float heading)
        {
            var h = heading % 360f;
            return h < 0f ? h + 360f : h;
        }

        /// <summary>
        /// The focus kept on the map (camera-navigation "The focus stays on the map"): clamped per axis to
        /// [margin, size − margin], so a move towards the outside slides along the edge. A margin wider than half the
        /// map clamps that axis to the map's centre line.
        /// </summary>
        public static float2 ClampToMap(float2 focus, float2 mapSize, float margin)
        {
            var m = math.max(margin, 0f);
            var min = math.min(new float2(m), mapSize * 0.5f);
            var max = math.max(mapSize - m, mapSize * 0.5f);
            return math.clamp(focus, min, max);
        }

        /// <summary>Signed shortest turn from <paramref name="from"/> to <paramref name="to"/> (°, −180..180).</summary>
        public static float DeltaHeading(float from, float to)
        {
            var d = WrapHeading(to - from);
            return d > 180f ? d - 360f : d;
        }

        /// <summary>Unit vector from the focus point to the camera.</summary>
        public static float3 Offset(float heading, float pitch)
        {
            var h = math.radians(heading);
            var p = math.radians(pitch);
            return new float3(-math.sin(h) * math.cos(p), math.sin(p), -math.cos(h) * math.cos(p));
        }

        public static float3 Forward(float heading, float pitch) => -Offset(heading, pitch);

        public static float3 Right(float heading)
        {
            var h = math.radians(heading);
            return new float3(math.cos(h), 0f, -math.sin(h));
        }

        public static float3 Up(float heading, float pitch) => math.cross(Forward(heading, pitch), Right(heading));

        public static float3 FocusPoint(CameraView view, float focusY) => new float3(view.Focus.x, focusY, view.Focus.y);

        public static float3 CameraPosition(CameraView view, float focusY) =>
            FocusPoint(view, focusY) + view.Distance * Offset(view.Heading, view.Pitch);

        public static CameraView Orbit(CameraView view, float degrees)
        {
            view.Heading = WrapHeading(view.Heading + degrees);
            return view;
        }

        // --- zoom and pitch ---------------------------------------------------------------------------------------

        /// <summary>Normalised zoom on a log scale: 0 at the minimum distance, 1 at the maximum.</summary>
        public static float NormalisedZoom(float distance, CameraLimits limits)
        {
            var span = math.log(limits.MaxDistance / limits.MinDistance);
            return span <= 0f ? 0f : math.saturate(math.log(math.max(distance, 1e-3f) / limits.MinDistance) / span);
        }

        /// <summary>The read-out's zoom level: 0 at the maximum distance, 1 at the minimum.</summary>
        public static float ZoomLevel(float distance, CameraLimits limits) => 1f - NormalisedZoom(distance, limits);

        public static float ClampDistance(float distance, CameraLimits limits, bool free = false) => free
            ? math.clamp(distance, CameraLimits.FreeMinDistance, CameraLimits.FreeMaxDistance)
            : math.clamp(distance, limits.MinDistance, limits.MaxDistance);

        /// <summary>The pitch before the player's tilt: from the zoom when pitch-follows-zoom is on, else 0.</summary>
        public static float BasePitch(float distance, CameraLimits limits) => limits.PitchFollowsZoom
            ? math.lerp(limits.PitchAtMinDistance, limits.PitchAtMaxDistance, NormalisedZoom(distance, limits))
            : 0f;

        public static float ClampPitch(float pitch, CameraLimits limits, bool free = false) => free
            ? math.clamp(pitch, CameraLimits.FreeMinPitch, CameraLimits.FreeMaxPitch)
            : math.clamp(pitch, limits.MinPitch, limits.MaxPitch);

        /// <summary>Base pitch plus the tilt offset, within the pitch range (design §6).</summary>
        public static float EffectivePitch(float distance, float tiltOffset, CameraLimits limits, bool free = false) =>
            ClampPitch(BasePitch(distance, limits) + tiltOffset, limits, free);

        /// <summary>The tilt offset that gives <paramref name="pitch"/> at this distance.</summary>
        public static float TiltOffsetFor(float pitch, float distance, CameraLimits limits) => pitch - BasePitch(distance, limits);

        /// <summary>
        /// Tilts by <paramref name="degrees"/> (positive = steeper). The offset is kept so the effective pitch stays
        /// inside the range, so tilting past a limit and back responds at once.
        /// </summary>
        public static float Tilt(float tiltOffset, float degrees, float distance, CameraLimits limits, bool free = false)
        {
            var pitch = ClampPitch(BasePitch(distance, limits) + tiltOffset + degrees, limits, free);
            return TiltOffsetFor(pitch, distance, limits);
        }

        /// <summary>Clamps a zoom factor so <c>distance · k</c> stays within the limits.</summary>
        public static float ClampZoomFactor(float distance, float k, CameraLimits limits, bool free = false) =>
            ClampDistance(distance * k, limits, free) / math.max(distance, 1e-3f);

        // --- screen rays ------------------------------------------------------------------------------------------

        /// <summary>The ray through a screen point (pixels, origin bottom-left).</summary>
        public static void ScreenRay(CameraView view, float focusY, float2 screen, ScreenFrame frame, out float3 origin, out float3 direction)
        {
            origin = CameraPosition(view, focusY);
            var ndc = screen / frame.Size * 2f - 1f;
            var tan = math.tan(math.radians(frame.VerticalFieldOfView) * 0.5f);
            direction = math.normalize(Forward(view.Heading, view.Pitch)
                                       + Right(view.Heading) * (ndc.x * tan * frame.Aspect)
                                       + Up(view.Heading, view.Pitch) * (ndc.y * tan));
        }

        /// <summary>Projects a world point to the screen; false when it is behind the camera.</summary>
        public static bool WorldToScreen(CameraView view, float focusY, float3 world, ScreenFrame frame, out float2 screen)
        {
            var d = world - CameraPosition(view, focusY);
            var depth = math.dot(d, Forward(view.Heading, view.Pitch));
            if (depth <= 1e-4f)
            {
                screen = default;
                return false;
            }

            var tan = math.tan(math.radians(frame.VerticalFieldOfView) * 0.5f);
            var ndc = new float2(math.dot(d, Right(view.Heading)) / (depth * tan * frame.Aspect), math.dot(d, Up(view.Heading, view.Pitch)) / (depth * tan));
            screen = (ndc + 1f) * 0.5f * frame.Size;
            return true;
        }

        /// <summary>Where a downward ray meets the horizontal plane at <paramref name="planeY"/>; false above the horizon or too far.</summary>
        public static bool RayPlane(float3 origin, float3 direction, float planeY, out float3 hit)
        {
            hit = default;
            if (direction.y > -1e-4f)
            {
                return false;
            }

            var t = (planeY - origin.y) / direction.y;
            if (t < 0f || t > MaxRayDistance)
            {
                return false;
            }

            hit = origin + direction * t;
            return true;
        }

        /// <summary>
        /// Marches a ray over the terrain in 2 m steps and refines the crossing by bisection. False when it does not
        /// reach the ground within <paramref name="maxDistance"/>.
        /// </summary>
        public static bool RaycastGround(float3 origin, float3 direction, Func<float2, float> groundY, out float3 hit, float maxDistance = MaxRayDistance)
        {
            const float step = 2f;
            hit = default;
            var previous = 0f;
            if (origin.y - groundY(origin.xz) < 0f)
            {
                return false;
            }

            for (var t = step; t <= maxDistance; t += step)
            {
                var p = origin + direction * t;
                if (p.y - groundY(p.xz) <= 0f)
                {
                    float lo = previous, hi = t;
                    for (var i = 0; i < 12; i++)
                    {
                        var mid = (lo + hi) * 0.5f;
                        var m = origin + direction * mid;
                        if (m.y - groundY(m.xz) > 0f)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }

                    hit = origin + direction * hi;
                    return true;
                }

                previous = t;
            }

            return false;
        }

        // --- pan and zoom about a point ---------------------------------------------------------------------------

        /// <summary>
        /// Moves the focus so the grabbed ground point <paramref name="anchor"/> lies under <paramref name="pointer"/>
        /// (design §4): the pointer ray meets the plane at the anchor's altitude at P, and the focus moves by A − P.
        /// The focus altitude stays <paramref name="focusY"/>. A ray above the horizon leaves the view unchanged.
        /// </summary>
        public static CameraView Pan(CameraView view, float focusY, float3 anchor, float2 pointer, ScreenFrame frame)
        {
            ScreenRay(view, focusY, pointer, frame, out var origin, out var direction);
            if (!RayPlane(origin, direction, anchor.y, out var p))
            {
                return view;
            }

            view.Focus += anchor.xz - p.xz;
            return view;
        }

        /// <summary>
        /// Zooms by <paramref name="k"/> (&lt; 1 = closer) about the ground point <paramref name="anchor"/> under
        /// <paramref name="pointer"/> (design §5). The camera scales around the anchor (the focus altitude too, so the
        /// anchor stays exactly in place), the pitch follows the new distance with a pan correction at that altitude,
        /// and then <see cref="Reground"/> slides the focus along the view ray onto the ground without moving the
        /// camera. The returned pitch is the effective pitch; its distance can differ a little from k · distance.
        /// </summary>
        public static CameraView ZoomAbout(CameraView view, float focusY, float tiltOffset, Func<float2, float> groundY, float3 anchor,
            float2 pointer, ScreenFrame frame, float k, CameraLimits limits, bool free = false)
        {
            k = ClampZoomFactor(view.Distance, k, limits, free);
            var result = view;
            result.Distance = view.Distance * k;
            result.Focus = anchor.xz + k * (view.Focus - anchor.xz);
            var y = anchor.y + k * (focusY - anchor.y);
            result.Pitch = EffectivePitch(result.Distance, tiltOffset, limits, free);
            result = Pan(result, y, anchor, pointer, frame);
            Reground(ref result, ref y, groundY);
            return result;
        }

        /// <summary>
        /// Moves the focus along the camera's centre ray onto the ground, keeping the camera's position and
        /// orientation, so nothing moves on screen. False (and no change) when the ray does not reach the ground.
        /// </summary>
        public static bool Reground(ref CameraView view, ref float focusY, Func<float2, float> groundY)
        {
            var camera = CameraPosition(view, focusY);
            if (!RaycastGround(camera, Forward(view.Heading, view.Pitch), groundY, out var hit))
            {
                return false;
            }

            view.Focus = hit.xz;
            view.Distance = math.distance(camera, hit);
            focusY = hit.y;
            return true;
        }

        // --- terrain clearance ------------------------------------------------------------------------------------

        /// <summary>
        /// The pitch, raised in 0.5° steps (40 of them, then 2° steps), at which the camera is at least <paramref name="clearance"/>
        /// above the ground below it and the camera–focus midpoint is above the ground (design §7). Distance, focus
        /// and heading stay; the caller keeps its tilt offset.
        /// </summary>
        public static float ApplyClearance(CameraView view, float focusY, Func<float2, float> groundY, float clearance, float maxPitch = CameraLimits.FreeMaxPitch)
        {
            var pitch = view.Pitch;
            for (var i = 0; pitch < maxPitch; i++)
            {
                view.Pitch = pitch;
                if (IsClear(view, focusY, groundY, clearance))
                {
                    return pitch;
                }

                // Fine steps first; past them (a slope steeper than 20° above the view) coarse ones, so the camera
                // never ends inside the terrain.
                pitch = math.min(pitch + (i < ClearanceIterations ? ClearanceStep : CoarseClearanceStep), maxPitch);
            }

            return pitch;
        }

        public static bool IsClear(CameraView view, float focusY, Func<float2, float> groundY, float clearance)
        {
            var camera = CameraPosition(view, focusY);
            var middle = (camera + FocusPoint(view, focusY)) * 0.5f;
            return camera.y - groundY(camera.xz) >= clearance && middle.y - groundY(middle.xz) >= MidpointClearance;
        }
    }
}
