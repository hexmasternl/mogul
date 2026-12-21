#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The marker view (game-play-slope-snow-markers task 3.2): a red slope's poles and discs are red and show its
    /// number, and a tap aimed at a pole goes through to whatever stands behind it (a lift station stand-in).
    /// </summary>
    public sealed class SlopeMarkerViewTests
    {
        private const int Pixels = 256;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        /// <summary>A 1 km square rising <paramref name="degrees"/> to the north.</summary>
        private static HeightField Field(float degrees)
        {
            const int size = 257;
            const float spacing = 4f;
            var rise = math.tan(math.radians(degrees));
            var heights = new float[size * size];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    heights[z * size + x] = 1500f + z * spacing * rise;
                }
            }

            return new HeightField(size, size, spacing, heights);
        }

        private static (GameSession Session, Slope Slope) RedSlope()
        {
            var field = Field(24f);
            var session = GameSession.FromMap(field, new Mogul.Simulation.Terrain.Generation.MapCover());
            var network = session.SlopeNetwork;
            var top = network.AddZone(new float2(512f, 800f), 60f);
            var bottom = network.AddZone(new float2(512f, 380f), 60f);
            var slope = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(slope);
            return (session, slope);
        }

        [UnityTest]
        public IEnumerator RedSlope_HasRedPolesShowingItsNumber_AndTapsGoThroughToTheStationBehind()
        {
            var (session, slope) = RedSlope();
            Assert.AreEqual(PisteColour.Red, slope.Colour, "a 24° run is red");

            var view = Track(SlopeMarkerView.Create(null).gameObject).GetComponent<SlopeMarkerView>();
            Assert.IsNotNull(view.Material, "the marker material is in Resources");
            var markers = SlopeMarkers.Place(session.SlopeNetwork, slope, session.Field);
            view.Set(slope, markers, Mogul.Simulation.Terrain.MapProfile.Base);

            Assert.IsTrue(view.Sets.TryGetValue(slope.Id, out var set));
            Assert.AreEqual(slope.Id, set.Number, "the marker shows the slope's number");
            Assert.AreEqual(SlopePreviewView.PisteTint(PisteColour.Red), set.Colour, "poles and discs are red");
            Assert.AreEqual(markers.Count, set.Poles.Count);
            Assert.AreEqual(markers.Count, set.Discs.Count, "a disc on every pole");
            Assert.AreEqual(2, view.gameObject.layer, "Ignore Raycast");
            Assert.IsEmpty(view.GetComponentsInChildren<Collider>(true), "markers have no colliders");

            // A light and a camera looking at the first disc from up the slope.
            var sun = Track(new GameObject("Test sun")).AddComponent<Light>();
            sun.type = LightType.Directional;
            var marker = markers[0];
            var foot = new Vector3(marker.Position.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(marker.Altitude), marker.Position.y);
            var disc = foot + Vector3.up * SlopeMarkers.PoleHeight;
            var facing = new Vector3(marker.Facing.x, 0f, marker.Facing.y);
            var cam = Track(new GameObject("Test camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = SlopeMarkers.DiscDiameter * 0.6f;
            cam.transform.SetPositionAndRotation(disc + facing * 4f, Quaternion.LookRotation(-facing));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.green;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.enabled = false;
            sun.transform.rotation = Quaternion.LookRotation(-facing + Vector3.down * 0.7f); // lit from the camera's side

            // A lift station stand-in just behind the pole, on the default layer with a collider.
            var station = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            station.name = "Lift station";
            station.transform.position = disc - facing * 2f;
            station.transform.localScale = new Vector3(3f, 3f, 0.5f);
            station.GetComponent<Renderer>().enabled = false;
            yield return null;

            var pixels = Render(view, cam);
            int red = 0, ink = 0;
            foreach (var c in pixels)
            {
                if (c.r > 0.15f && c.r > c.g * 2f && c.r > c.b * 2f)
                {
                    red++;
                }
                else if (c.r > 0.5f && math.abs(c.r - c.g) < 0.1f && math.abs(c.r - c.b) < 0.1f)
                {
                    ink++;
                }
            }

            Assert.Greater(red, pixels.Length / 6, "the disc is red");
            Assert.Greater(ink, 20, "the disc shows a light number");

            Physics.SyncTransforms();
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            Assert.IsTrue(Physics.Raycast(ray, out var hit, 50f), "the tap ray reaches something");
            Assert.AreEqual("Lift station", hit.collider.name, "a tap on the pole selects what stands behind it");
        }

        [Test]
        public void Remove_LeavesNoPoles()
        {
            var (session, slope) = RedSlope();
            var view = Track(SlopeMarkerView.Create(null).gameObject).GetComponent<SlopeMarkerView>();
            view.Set(slope, SlopeMarkers.Place(session.SlopeNetwork, slope, session.Field), session.Profile);
            Assert.Greater(view.PoleCount, 0);
            view.Remove(slope.Id);
            Assert.AreEqual(0, view.PoleCount);
            view.Draw();
            Assert.AreEqual(0, view.LastDrawCalls, "nothing is drawn");
        }

        private Color[] Render(SlopeMarkerView view, Camera cam)
        {
            var rt = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            view.Draw();
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "slope-marker-red.png"), texture.EncodeToPNG());
            return texture.GetPixels();
        }
    }
}
#endif
