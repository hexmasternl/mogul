using Mogul.Presentation.Staff;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// The staff figures in the model galleries (game-art-detail-staff-uniforms 2.3): a lineup of all six staff
    /// characters (instructor on skis and on a board, worker, medic, both sexes) as <see cref="StaffFigure"/> anchors,
    /// and the edit-mode draw that puts every enabled staff anchor in a capture through the visitor renderer (in play
    /// mode the game's <see cref="VisitorRenderSource"/> does this).
    /// </summary>
    public static class StaffGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const float StepM = 1.4f;

        private static readonly (StaffKind Kind, VisitorSex Sex, string Clip)[] Lineup =
        {
            (StaffKind.Instructor, VisitorSex.Male, "Ready_Ski"),
            (StaffKind.Instructor, VisitorSex.Female, "Ready_Board"),
            (StaffKind.Worker, VisitorSex.Male, "Rest_Stand"),
            (StaffKind.Worker, VisitorSex.Female, "Rest_Stand"),
            (StaffKind.Medic, VisitorSex.Male, "Ready_Ski"),
            (StaffKind.Medic, VisitorSex.Female, "Stand_Hold_Ski"),
        };

        /// <summary>Stands the six staff figures in a row from <paramref name="at"/> along +X, facing <paramref name="yawDegrees"/>.</summary>
        public static Transform AddLineup(HeightField field, float2 at, float yawDegrees, Transform parent = null)
        {
            var root = new GameObject("Staff figures").transform;
            root.SetParent(parent, false);
            for (var i = 0; i < Lineup.Length; i++)
            {
                var (kind, sex, clip) = Lineup[i];
                var p = at + new float2(i * StepM, 0f);
                var go = new GameObject($"{kind} {sex}");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(new Vector3(p.x, BaseProfile.ToWorldY(field.AltitudeAt(p.x, p.y)), p.y),
                    Quaternion.Euler(0f, yawDegrees, 0f));
                StaffFigure.On(go, kind, 900 + i, clip, sex);
            }

            return root;
        }

        /// <summary>A visitor renderer on the game's render assets (dispose it after the captures), or null without them.</summary>
        public static VisitorRenderer CreateRenderer()
        {
            var assets = VisitorRenderAssets.Load();
            return assets != null && SystemInfo.supportsComputeShaders ? assets.CreateRenderer() : null;
        }

        /// <summary>Queues every enabled staff anchor for <paramref name="camera"/>'s next render.</summary>
        public static void Draw(VisitorRenderer renderer, Camera camera)
        {
            if (renderer == null)
            {
                return;
            }

            var source = new StaffRenderSource();
            source.Fill(VisitorRenderAssets.Load().CharacterSet);
            renderer.Source = source;
            renderer.Draw(camera, 1f);
        }
    }
}
