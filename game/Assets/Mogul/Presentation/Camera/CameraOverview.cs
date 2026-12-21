using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// The fixed overview pose the Game scene used before the camera rig (game-play-scene design §12): 300 m south of
    /// the map, 250 m above the valley floor (1,450 m on the base map), looking north with a 60° field of view, tilted so the summit sits just below the top
    /// of the picture. The frame-budget profiler and Mogul ▸ Capture overview still use it, with Ignore limits on, so
    /// their numbers stay comparable (navigation design §14).
    /// </summary>
    public static class CameraOverview
    {
        /// <summary>World position of the overview camera: world Y is metres above the map's valley floor.</summary>
        public static readonly Vector3 Position = new Vector3(MapAltitude.MapSize * 0.5f, 250f, -300f);

        public const float FieldOfView = 60f;

        /// <summary>The overview's pitch (° below the horizon; positive = down, as Unity's X rotation).</summary>
        public static float Pitch(HeightField field, MapProfile profile)
        {
            var summit = Vector3.zero;
            var best = float.MinValue;
            for (var z = 0; z < field.SizeZ; z += 4)
            {
                for (var x = 0; x < field.SizeX; x += 4)
                {
                    var altitude = field.Heights[z * field.SizeX + x];
                    if (altitude > best)
                    {
                        best = altitude;
                        summit = new Vector3(x * field.Spacing, profile.ToWorldY(altitude), z * field.Spacing);
                    }
                }
            }

            var toSummit = summit - Position;
            var up = Mathf.Atan2(toSummit.y, new Vector2(toSummit.x, toSummit.z).magnitude) * Mathf.Rad2Deg;
            return -(up - (FieldOfView * 0.5f - 5f));
        }

        /// <summary>The overview as a camera view: its centre ray meets the terrain at the focus point.</summary>
        public static CameraView View(HeightField field, MapProfile profile)
        {
            var pitch = Pitch(field, profile);
            float Ground(float2 p) => profile.ToWorldY(field.AltitudeAt(p.x, p.y));
            var origin = (float3)Position;
            if (!CameraRigMath.RaycastGround(origin, CameraRigMath.Forward(0f, pitch), Ground, out var hit, 20000f))
            {
                hit = origin + CameraRigMath.Forward(0f, pitch) * 3000f;
            }

            return new CameraView(hit.xz, 0f, pitch, math.distance(origin, hit));
        }

        /// <summary>Turns on Ignore limits, widens the lens to 60° and jumps the rig to the overview.</summary>
        public static void Apply(CameraRig rig, HeightField field, MapProfile profile)
        {
            rig.IgnoreLimits = true;
            if (rig.VirtualCamera != null)
            {
                var lens = rig.VirtualCamera.Lens;
                lens.FieldOfView = FieldOfView;
                rig.VirtualCamera.Lens = lens;
            }

            rig.SetView(View(field, profile));
        }
    }
}
