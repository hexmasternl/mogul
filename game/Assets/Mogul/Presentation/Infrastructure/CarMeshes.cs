using System.Collections.Generic;
using Mogul.Simulation.Infrastructure;
using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// Placeholder low-poly car meshes (game-play-main-road-cars D5): one per <see cref="CarModel"/>, built from boxes, origin
    /// on the ground at the car's centre, facing +Z. Submesh 0 is the body (drawn in the car's colour), submesh 1 the dark
    /// parts (wheels, windows, bumpers).
    /// </summary>
    public static class CarMeshes
    {
        private static Mesh[] _meshes;

        /// <summary>The mesh of <paramref name="model"/>, built once.</summary>
        public static Mesh Of(CarModel model)
        {
            _meshes ??= new Mesh[3];
            var i = (int)model;
            if (_meshes[i] == null)
            {
                _meshes[i] = Build(model);
            }

            return _meshes[i];
        }

        /// <summary>Length, width and roof height of <paramref name="model"/> in metres.</summary>
        public static Vector3 SizeOf(CarModel model) => model switch
        {
            CarModel.Hatchback => new Vector3(1.75f, 1.5f, 3.9f),
            CarModel.Estate => new Vector3(1.8f, 1.5f, 4.7f),
            _ => new Vector3(2.0f, 2.4f, 5.4f),
        };

        private static Mesh Build(CarModel model)
        {
            var size = SizeOf(model);
            var w = size.x;
            var l = size.z;
            var body = new List<int>();
            var dark = new List<int>();
            var verts = new List<Vector3>();
            const float wheelR = 0.33f;

            // Wheels: four dark blocks under the body.
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1f, 1f })
                {
                    Box(verts, dark, new Vector3(x * (w * 0.5f - 0.12f), wheelR, z * (l * 0.5f - 0.75f)), new Vector3(0.26f, wheelR * 2f, wheelR * 2f));
                }
            }

            if (model == CarModel.Van)
            {
                // One tall box with a dark windscreen band at the front and bumpers.
                Box(verts, body, new Vector3(0f, 0.3f + (size.y - 0.3f) * 0.5f, 0f), new Vector3(w, size.y - 0.3f, l));
                Box(verts, dark, new Vector3(0f, size.y - 0.65f, l * 0.5f + 0.01f), new Vector3(w * 0.9f, 0.6f, 0.04f));
                Box(verts, dark, new Vector3(w * 0.5f + 0.01f, size.y - 0.65f, l * 0.3f), new Vector3(0.04f, 0.6f, 1.2f));
                Box(verts, dark, new Vector3(-w * 0.5f - 0.01f, size.y - 0.65f, l * 0.3f), new Vector3(0.04f, 0.6f, 1.2f));
            }
            else
            {
                // A lower body and a cabin set back (hatchback) or running to the tail (estate).
                const float sill = 0.3f;
                const float shoulder = 0.95f;
                Box(verts, body, new Vector3(0f, (sill + shoulder) * 0.5f, 0f), new Vector3(w, shoulder - sill, l));
                var cabinLength = model == CarModel.Estate ? l * 0.62f : l * 0.5f;
                var cabinCentre = model == CarModel.Estate ? -l * 0.5f + cabinLength * 0.5f + 0.15f : -l * 0.08f;
                var cabinHeight = size.y - shoulder;
                Box(verts, body, new Vector3(0f, shoulder + cabinHeight * 0.5f, cabinCentre), new Vector3(w * 0.88f, cabinHeight, cabinLength));
                // Windows: a dark band slightly proud of the cabin on every side.
                Box(verts, dark, new Vector3(0f, shoulder + cabinHeight * 0.45f, cabinCentre), new Vector3(w * 0.9f, cabinHeight * 0.6f, cabinLength + 0.04f));
            }

            Box(verts, dark, new Vector3(0f, 0.38f, l * 0.5f), new Vector3(w * 0.96f, 0.16f, 0.1f));
            Box(verts, dark, new Vector3(0f, 0.38f, -l * 0.5f), new Vector3(w * 0.96f, 0.16f, 0.1f));

            var mesh = new Mesh { name = "Car " + model };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(body, 0);
            mesh.SetTriangles(dark, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds an axis-aligned box with its own vertices per face (flat shading), faces outward.</summary>
        private static void Box(List<Vector3> verts, List<int> tris, Vector3 centre, Vector3 size)
        {
            var h = size * 0.5f;
            Vector3 C(float x, float y, float z) => centre + new Vector3(x * h.x, y * h.y, z * h.z);
            Face(verts, tris, C(-1, -1, 1), C(-1, 1, 1), C(1, 1, 1), C(1, -1, 1));       // +Z
            Face(verts, tris, C(1, -1, -1), C(1, 1, -1), C(-1, 1, -1), C(-1, -1, -1));   // -Z
            Face(verts, tris, C(1, -1, 1), C(1, 1, 1), C(1, 1, -1), C(1, -1, -1));       // +X
            Face(verts, tris, C(-1, -1, -1), C(-1, 1, -1), C(-1, 1, 1), C(-1, -1, 1));   // -X
            Face(verts, tris, C(-1, 1, -1), C(1, 1, -1), C(1, 1, 1), C(-1, 1, 1));       // +Y
            Face(verts, tris, C(-1, -1, 1), C(1, -1, 1), C(1, -1, -1), C(-1, -1, -1));   // -Y
        }

        /// <summary>A quad a-b-c-d (listed counter-clockwise from outside), added with front faces outward.</summary>
        private static void Face(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var k = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            tris.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
        }
    }
}
