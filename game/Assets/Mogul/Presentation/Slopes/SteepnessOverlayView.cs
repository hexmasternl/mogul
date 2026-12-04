using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// The steepness overlay shown while drawing a slope (slope-creator "Steepness overlay while drawing"): a
    /// translucent tint over the ground around the point of interest, green, blue, red or black by the colour a
    /// slope there would get (steepness over 30 m). It is redrawn when the point moves far enough. No colliders,
    /// Ignore Raycast layer, never part of the world.
    /// </summary>
    public sealed class SteepnessOverlayView : MonoBehaviour
    {
        /// <summary>Half the side of the tinted square (m).</summary>
        public const float HalfExtent = 600f;

        /// <summary>Cell size of the tint (m).</summary>
        public const float Cell = 8f;

        /// <summary>The tint is redrawn once the point of interest moved this far from its centre (m).</summary>
        public const float RecentreDistance = 250f;

        public const float Raise = 0.08f;
        public const float Alpha = 0.22f;

        private readonly MeshFilter[] _classes = new MeshFilter[4];
        private float2 _centre = new float2(float.NaN, float.NaN);

        public bool IsShowing => gameObject.activeSelf;

        public float2 Centre => _centre;

        public static SteepnessOverlayView Create(Transform parent, Material translucent)
        {
            var go = new GameObject("Steepness overlay");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<SteepnessOverlayView>();
            for (var i = 0; i < 4; i++)
            {
                var tint = SlopePreviewView.PisteTint((PisteColour)i);
                tint.a = Alpha;
                view._classes[i] = SlopeMeshes.Part(go.transform, "Steepness " + (PisteColour)i, translucent, tint, 0);
            }

            go.SetActive(false);
            return view;
        }

        /// <summary>Shows the tint around <paramref name="around"/>, rebuilding only when it moved far from the last centre.</summary>
        public void Show(float2 around, HeightField field)
        {
            gameObject.SetActive(true);
            if (field == null || (!math.any(math.isnan(_centre)) && math.distance(around, _centre) < RecentreDistance))
            {
                return;
            }

            _centre = around;
            var vertices = new List<Vector3>[4];
            var indices = new List<int>[4];
            for (var i = 0; i < 4; i++)
            {
                vertices[i] = new List<Vector3>();
                indices[i] = new List<int>();
            }

            var x0 = math.max(0f, around.x - HalfExtent);
            var z0 = math.max(0f, around.y - HalfExtent);
            var x1 = math.min(field.WidthMetres, around.x + HalfExtent);
            var z1 = math.min(field.DepthMetres, around.y + HalfExtent);
            for (var z = z0; z + Cell <= z1; z += Cell)
            {
                for (var x = x0; x + Cell <= x1; x += Cell)
                {
                    var steep = field.SteepnessAt(x + Cell * 0.5f, z + Cell * 0.5f, SlopeLimits.SteepnessWindow);
                    var k = (int)SlopeProfile.Classify(steep);
                    var v = vertices[k];
                    var b = v.Count;
                    v.Add(SlopeMeshes.OnGround(field, new float2(x, z), Raise));
                    v.Add(SlopeMeshes.OnGround(field, new float2(x + Cell, z), Raise));
                    v.Add(SlopeMeshes.OnGround(field, new float2(x, z + Cell), Raise));
                    v.Add(SlopeMeshes.OnGround(field, new float2(x + Cell, z + Cell), Raise));
                    indices[k].AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                }
            }

            for (var i = 0; i < 4; i++)
            {
                var mesh = _classes[i].sharedMesh;
                mesh.Clear();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices[i]);
                mesh.SetTriangles(indices[i], 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                _classes[i].gameObject.SetActive(indices[i].Count > 0);
            }
        }

        /// <summary>Forgets the drawn centre so the next <see cref="Show"/> rebuilds (after the ground changed).</summary>
        public void Invalidate() => _centre = new float2(float.NaN, float.NaN);

        public void Hide() => gameObject.SetActive(false);

        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            foreach (var filter in _classes)
            {
                SlopeMeshes.DestroyMesh(filter);
            }
        }
    }
}
