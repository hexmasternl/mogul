using Mogul.Presentation.Slopes;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Slopes
{
    /// <summary>
    /// Drawing the direction signs (game-art-detail-infrastructure task 6.3): the marker view derives them on its refresh
    /// triggers, one post per start zone with the boards in number order, removes them with the slope, and draws on the
    /// Ignore Raycast layer with no colliders, so taps go through.
    /// </summary>
    public sealed class SlopeSignViewTests
    {
        private static (GameSession Session, HeightField Field) Network(int slopes)
        {
            const int size = 129;
            var heights = new float[size * size];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    heights[z * size + x] = 1500f + z * 8f * 0.4f;
                }
            }

            var field = new HeightField(size, size, 8f, heights);
            var session = GameSession.FromMap(field, new MapCover());
            var network = session.SlopeNetwork;
            var top = network.AddZone(new float2(512f, 800f), 60f);
            for (var i = 0; i < slopes; i++)
            {
                var a = math.radians(-90f + (i - (slopes - 1) * 0.5f) * 40f);
                var bottom = network.AddZone(top.Centre + new float2(math.cos(a), math.sin(a)) * 400f, 40f);
                network.AddSlope(new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field));
            }

            return (session, field);
        }

        [Test]
        public void ASharedStart_ShowsOneSign_WithBoardsInNumberOrder_AndRemovalTakesItAway()
        {
            var (session, field) = Network(3);
            var view = SlopeMarkerView.Create(null);
            try
            {
                view.BindNetwork(session.SlopeNetwork, field, Mogul.Simulation.Terrain.MapProfile.Base);
                foreach (var slope in session.SlopeNetwork.Slopes)
                {
                    view.Set(slope, SlopeMarkers.Place(session.SlopeNetwork, slope, field), Mogul.Simulation.Terrain.MapProfile.Base);
                }

                view.Draw();
                Assert.AreEqual(1, view.Signs.Count, "one sign per start zone");
                Assert.AreEqual(3, view.Signs[0].Boards.Count);
                Assert.Less(view.Signs[0].Boards[0].Number, view.Signs[0].Boards[2].Number);
                Assert.AreEqual(2, view.gameObject.layer, "Ignore Raycast: taps go through");
                Assert.IsEmpty(view.GetComponentsInChildren<Collider>(), "no colliders");

                foreach (var slope in session.SlopeNetwork.Slopes)
                {
                    view.Remove(slope.Id);
                }

                view.Draw();
                Assert.IsEmpty(view.Signs, "no sign without its slopes");
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void TheBoard_HasANumberSquareAndTheArrowIsWhite()
        {
            var board = SlopeMarkerView.SignBoardMesh();
            var arrow = SlopeMarkerView.ArrowMesh();
            try
            {
                Assert.IsTrue(System.Array.Exists(board.uv, u => u.x >= 0f), "the number square takes the digits");
                Assert.IsTrue(System.Array.TrueForAll(arrow.uv, u => u.x < -1.5f), "the arrow draws in the ink colour");
                Assert.LessOrEqual(board.triangles.Length / 3 + arrow.triangles.Length / 3, 30, "a board within D7's 120 per board");
            }
            finally
            {
                Object.DestroyImmediate(board);
                Object.DestroyImmediate(arrow);
            }
        }
    }
}
