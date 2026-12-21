using Mogul.Editor.Scenes;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Viewing
{
    /// <summary>
    /// The overview through the camera rig frames the map as the fixed overview camera of game-play-scene did
    /// (navigation task 4.2): same position, heading, pitch and field of view, and no clearance raise.
    /// </summary>
    public sealed class CameraOverviewTests
    {
        [Test]
        public void TheOverviewViewPutsTheCameraAtTheOldOverviewPose()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>("Assets/Mogul/Content/Maps/Base/BaseMap.asset");
            Assert.IsNotNull(definition);
            var field = definition.LoadHeightField();
            float Ground(float2 p) => Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(p.x, p.y));

            var view = CameraOverview.View(field, Mogul.Simulation.Terrain.MapProfile.Base);
            var focusY = Ground(view.Focus);
            var camera = CameraRigMath.CameraPosition(view, focusY);
            Assert.That(math.distance(camera, (float3)GameSceneSetup.OverviewPosition), Is.LessThan(0.05f), $"camera at {camera}");
            Assert.That(view.Heading, Is.EqualTo(0f));
            Assert.That(view.Pitch, Is.EqualTo(GameSceneSetup.OverviewPitch(definition)).Within(1e-4f));
            Assert.That(CameraOverview.FieldOfView, Is.EqualTo(60f));
            Assert.IsTrue(CameraRigMath.IsClear(view, focusY, Ground, CameraLimits.Default.Clearance), "no clearance raise changes the pitch");

            // Unity's camera rotation for that pose is the old Euler(pitch, 0, 0).
            var rotation = Quaternion.Euler(view.Pitch, view.Heading, 0f);
            Assert.That(Vector3.Angle(rotation * Vector3.forward, (Vector3)CameraRigMath.Forward(view.Heading, view.Pitch)), Is.LessThan(0.01f));
        }
    }
}
