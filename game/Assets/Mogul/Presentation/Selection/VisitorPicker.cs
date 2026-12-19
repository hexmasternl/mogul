using System.Collections.Generic;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Selection
{
    /// <summary>
    /// Projects the drawn visitors to the screen and hands them to <see cref="VisitorPicking"/> (visitor-inspection
    /// "Selecting a visitor"). Only visitors in the render source are candidates, so those inside buildings, who are
    /// not drawn, can never be picked. Runs on a tap only.
    /// </summary>
    public static class VisitorPicker
    {
        /// <summary>Height of the body centre above the feet (m) for a visitor of height scale 1.</summary>
        public const float BodyCentreM = 0.9f;

        private static readonly List<PickCandidate> Scratch = new List<PickCandidate>(512);

        /// <summary>The visitor id under a tap at <paramref name="screen"/>; 0 when none.</summary>
        public static int Pick(Camera camera, IVisitorRenderSource source, Vector2 screen)
        {
            if (camera == null || source == null || source.Count == 0)
            {
                return 0;
            }

            Scratch.Clear();
            var instances = source.Instances;
            for (var i = 0; i < instances.Length; i++)
            {
                var item = instances[i];
                if (item.Id <= 0)
                {
                    continue; // staff (game-art-detail-staff-uniforms) are not visitors
                }

                var p = camera.WorldToScreenPoint(item.Position + Vector3.up * (BodyCentreM * Mathf.Max(0.1f, item.HeightScale)));
                if (p.z <= 0f)
                {
                    continue;
                }

                Scratch.Add(new PickCandidate(item.Id, new Unity.Mathematics.float2(p.x, p.y), p.z));
            }

            return VisitorPicking.Pick(Scratch, new Unity.Mathematics.float2(screen.x, screen.y), VisitorPicking.HalfTarget(camera.pixelHeight));
        }
    }
}
