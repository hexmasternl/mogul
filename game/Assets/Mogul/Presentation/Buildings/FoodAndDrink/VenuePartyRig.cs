using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// The party show of a slopeside venue (game-play-food-drink-catalogue-expansion design §7, task 7.3): one combined
    /// mesh with disco lamps and an animated DJ figure at the stage or booth (Mogul/PartyLights), and a coloured glow disc
    /// over the terrace for the distant level (Mogul/PartyGlow). Both shaders run on one global value,
    /// <see cref="TimeProperty"/>, that <see cref="VenuePresenter"/> sets once a frame; the rig is switched on and off
    /// only when the party starts or ends. No real-time lights and no per-venue work per frame.
    /// </summary>
    public static class VenuePartyRig
    {
        public const string LightsMaterialResource = "MogulPartyLights";
        public const string GlowMaterialResource = "MogulPartyGlow";
        public const string RigName = "Party rig";
        public const string GlowName = "Party glow";

        /// <summary>The child holding the model's party empties (PartyAnchor_*, PartyArea_*, PartyString_*).</summary>
        public const string AnchorsName = "PartyAnchors";
        public const string AnchorPrefix = "PartyAnchor_";
        public const string LampPrefix = "PartyAnchor_Lamp_";
        public const string AreaPrefix = "PartyArea_";
        public const string StringPrefix = "PartyString_";

        public static readonly int TimeProperty = Shader.PropertyToID("_MogulPartyTime");

        private const float Lamp = 0, Figure = 1, Static = 2;

        private static Material _lights;
        private static Material _glow;

        /// <summary>True when <paramref name="design"/> shows its party at <paramref name="hour"/>: slopeside, 16:00–19:00, connected to the valley.</summary>
        public static bool IsOn(in VenueDesign design, double hour, bool connected) => connected && VenueHours.IsPartyTime(design, hour);

        /// <summary>Sets the one global time value both party shaders read.</summary>
        public static void SetTime(float seconds) => Shader.SetGlobalFloat(TimeProperty, seconds);

        /// <summary>Builds the rig and glow under <paramref name="view"/> (inactive) and adds them to its levels of detail.</summary>
        public static (GameObject Rig, GameObject Glow) Build(VenueView view)
        {
            var design = view.Design;
            var rig = new GameObject(RigName);
            rig.transform.SetParent(view.transform, false);
            rig.AddComponent<MeshFilter>().sharedMesh = RigMesh(design, AnchorsOf(view.transform));
            var rigRenderer = rig.AddComponent<MeshRenderer>();
            rigRenderer.sharedMaterial = LightsMaterial();
            rigRenderer.shadowCastingMode = ShadowCastingMode.Off;
            rigRenderer.receiveShadows = false;

            var glow = new GameObject(GlowName);
            glow.transform.SetParent(view.transform, false);
            glow.AddComponent<MeshFilter>().sharedMesh = GlowMesh(design);
            var glowRenderer = glow.AddComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = GlowMaterial();
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;

            if (view.TryGetComponent<LODGroup>(out var group))
            {
                var lods = group.GetLODs();
                if (lods.Length >= 2)
                {
                    for (var i = 0; i < lods.Length - 1; i++)
                    {
                        lods[i].renderers = Append(lods[i].renderers, rigRenderer);
                    }

                    lods[lods.Length - 1].renderers = Append(lods[lods.Length - 1].renderers, glowRenderer);
                    group.SetLODs(lods);
                }
            }

            rig.SetActive(false);
            glow.SetActive(false);
            return (rig, glow);
        }

        private static Renderer[] Append(Renderer[] list, Renderer item)
        {
            var result = new Renderer[(list?.Length ?? 0) + 1];
            list?.CopyTo(result, 0);
            result[result.Length - 1] = item;
            return result;
        }

        private static Material LightsMaterial() => _lights != null ? _lights : _lights = Load(LightsMaterialResource, "Mogul/PartyLights");

        private static Material GlowMaterial() => _glow != null ? _glow : _glow = Load(GlowMaterialResource, "Mogul/PartyGlow");

        private static Material Load(string resource, string shader)
        {
            var m = Resources.Load<Material>(resource);
            if (m != null)
            {
                return m;
            }

            var s = Shader.Find(shader);
            return new Material(s != null ? s : Shader.Find("Universal Render Pipeline/Unlit"));
        }

        // --- meshes (venue local frame: origin at the full footprint centre on the floor, front +Z) --------------------

        private sealed class Builder
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colours = new List<Color>();
            public readonly List<Vector2> Uv0 = new List<Vector2>();
            public readonly List<Vector2> Uv1 = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>An axis-aligned box from <paramref name="min"/> to <paramref name="max"/>; a figure part is weighted by its height above <paramref name="baseY"/>.</summary>
            public void Box(Vector3 min, Vector3 max, float mode, Color colour, float phase, float baseY = 0f, float figureHeight = 1f)
            {
                var faces = new (Vector3 N, Vector3 U, Vector3 V)[]
                {
                    (Vector3.right, Vector3.forward, Vector3.up), (Vector3.left, Vector3.back, Vector3.up),
                    (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.back),
                    (Vector3.forward, Vector3.left, Vector3.up), (Vector3.back, Vector3.right, Vector3.up),
                };
                var centre = (min + max) * 0.5f;
                var half = (max - min) * 0.5f;
                foreach (var (n, u, v) in faces)
                {
                    var start = Positions.Count;
                    for (var i = 0; i < 4; i++)
                    {
                        var su = i == 1 || i == 2 ? 1f : -1f;
                        var sv = i >= 2 ? 1f : -1f;
                        var p = centre + Vector3.Scale(n + u * su + v * sv, half);
                        Positions.Add(p);
                        Normals.Add(n);
                        Colours.Add(colour);
                        Uv0.Add(new Vector2(mode, mode == Figure ? Mathf.Clamp01((p.y - baseY) / figureHeight) : 0f));
                        Uv1.Add(new Vector2(phase, 0f));
                    }

                    Triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            }

            public Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Positions);
                mesh.SetNormals(Normals);
                mesh.SetColors(Colours);
                mesh.SetUVs(0, Uv0);
                mesh.SetUVs(1, Uv1);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();
                var b = mesh.bounds;
                b.Expand(0.4f); // the figure sways in the shader
                mesh.bounds = b;
                return mesh;
            }
        }

        /// <summary>The DJ: legs, body, raised arms, head with headphones, standing at <paramref name="at"/> facing −Z.</summary>
        private static void Dj(Builder b, Vector3 at)
        {
            var jacket = new Color(0.55f, 0.12f, 0.45f);
            var trousers = new Color(0.12f, 0.12f, 0.16f);
            var skin = new Color(0.86f, 0.67f, 0.54f);
            var phones = new Color(0.08f, 0.08f, 0.08f);
            const float h = 1.8f;
            var y = at.y;
            b.Box(at + new Vector3(-0.2f, 0f, -0.11f), at + new Vector3(0.2f, 0.85f, 0.11f), Figure, trousers, 0f, y, h);
            b.Box(at + new Vector3(-0.24f, 0.85f, -0.14f), at + new Vector3(0.24f, 1.45f, 0.14f), Figure, jacket, 0f, y, h);
            b.Box(at + new Vector3(-0.38f, 1.25f, -0.08f), at + new Vector3(-0.26f, 1.95f, 0.06f), Figure, jacket, 0f, y, h);
            b.Box(at + new Vector3(0.26f, 1.05f, -0.30f), at + new Vector3(0.38f, 1.40f, -0.04f), Figure, jacket, 0f, y, h);
            b.Box(at + new Vector3(-0.12f, 1.48f, -0.12f), at + new Vector3(0.12f, 1.76f, 0.12f), Figure, skin, 0f, y, h);
            b.Box(at + new Vector3(-0.15f, 1.56f, -0.05f), at + new Vector3(0.15f, 1.68f, 0.05f), Figure, phones, 0f, y, h);
        }

        private static void LampAt(Builder b, Vector3 centre, float size, float phase) =>
            b.Box(centre - Vector3.one * (size * 0.5f), centre + Vector3.one * (size * 0.5f), Lamp, Color.white, phase);

        /// <summary>The rig of <paramref name="design"/>: tuned to the Party Alm stage and the Snow Lounge booth, generic otherwise.</summary>
        /// <summary>
        /// The rig built on the model's party anchors (game-art-detail-food-and-drink design 5, 6): a lamp on every
        /// PartyAnchor_Lamp_*, the DJ on PartyAnchor_DJ, and a party bulb every 0.9 m along every PartyString_n run (to
        /// PartyString_n_End, sagging by the start empty's X scale), so the slopeside string lights glow with the party
        /// from 16:00 on the same global time value as the lamps. Falls back to <see cref="RigMesh(in VenueDesign)"/>
        /// when the model has no anchors.
        /// </summary>
        public static Mesh RigMesh(in VenueDesign design, Transform anchors)
        {
            var dj = anchors != null ? anchors.Find(AnchorPrefix + "DJ") : null;
            if (dj == null)
            {
                return RigMesh(design);
            }

            var b = new Builder();
            var root = anchors.parent;
            var phase = 0f;
            foreach (Transform t in anchors)
            {
                if (t.name.StartsWith(LampPrefix))
                {
                    LampAt(b, Local(root, t), 0.5f, phase++);
                }
            }

            for (var n = 0; ; n++)
            {
                var start = anchors.Find($"{StringPrefix}{n}");
                var end = anchors.Find($"{StringPrefix}{n}_End");
                if (start == null || end == null)
                {
                    break;
                }

                var p0 = Local(root, start);
                var p1 = Local(root, end);
                var sag = Mathf.Abs(start.localScale.x);
                var count = Mathf.Max(2, Mathf.FloorToInt(Vector3.Distance(p0, p1) / 0.9f));
                for (var i = 1; i < count; i++)
                {
                    var t = i / (float)count;
                    var p = Vector3.Lerp(p0, p1, t) - Vector3.up * (4f * sag * t * (1f - t) + 0.08f);
                    LampAt(b, p, 0.14f, phase + i * 0.37f);
                }
            }

            Dj(b, Local(root, dj));
            return b.Mesh("PartyRig " + design.Id);
        }

        /// <summary>The anchors child of a venue model (moved there by the prefab builder), or null.</summary>
        public static Transform AnchorsOf(Transform venue) => venue != null ? venue.Find(AnchorsName) : null;

        private static Vector3 Local(Transform root, Transform t) => root != null ? root.InverseTransformPoint(t.position) : t.localPosition;

        public static Mesh RigMesh(in VenueDesign design)
        {
            var b = new Builder();
            var half = design.FullFootprint * 0.5f;
            var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) };
            var steel = new Color(0.55f, 0.57f, 0.6f);
            if (design.Id == VenueCatalogue.PartyAlmId)
            {
                // Spots on the truss over the stage (front and back bars), lamps on the four corner light posts.
                var xs = new[] { -2.4f, -1.2f, 0f, 1.2f, 2.4f };
                for (var i = 0; i < xs.Length; i++)
                {
                    LampAt(b, new Vector3(xs[i], 4.62f, half.y - 0.9f), 0.52f, i);
                    LampAt(b, new Vector3(xs[i], 4.62f, half.y - 3.2f), 0.52f, i + 2.5f);
                }

                for (var i = 0; i < corners.Length; i++)
                {
                    LampAt(b, new Vector3(corners[i].x * (half.x - 0.8f), 5.7f, corners[i].y * (half.y - 0.8f)), 0.6f, 7f + i);
                }

                Dj(b, new Vector3(0f, 0.8f, half.y - 1.7f));
            }
            else
            {
                // A lamp pole either side of the booth at the front, with two lamps each, and lamps on the ring corners.
                var front = half.y - 1.0f;
                for (var s = -1; s <= 1; s += 2)
                {
                    b.Box(new Vector3(s * 3.0f - 0.07f, 0f, front - 0.07f), new Vector3(s * 3.0f + 0.07f, 3.2f, front + 0.07f), Static, steel, 0f);
                    LampAt(b, new Vector3(s * 3.0f, 3.35f, front), 0.5f, s + 1f);
                    LampAt(b, new Vector3(s * 3.0f, 2.4f, front - 0.1f), 0.4f, s + 4f);
                }

                for (var i = 0; i < corners.Length; i++)
                {
                    var p = new Vector3(corners[i].x * (half.x - 0.8f), 0f, corners[i].y * (half.y - 0.8f));
                    b.Box(p + new Vector3(-0.06f, 0f, -0.06f), p + new Vector3(0.06f, 1.2f, 0.06f), Static, steel, 0f);
                    LampAt(b, p + Vector3.up * 1.4f, 0.45f, 7f + i);
                }

                Dj(b, new Vector3(0f, design.Id == VenueCatalogue.SnowLoungeId ? 0.4f : 0f, half.y - 1.2f));
            }

            return b.Mesh("PartyRig " + design.Id);
        }

        /// <summary>A horizontal glow disc (a quad with uv 0–1) over the terrace, 1.4 times the footprint across, 3 m up.</summary>
        public static Mesh GlowMesh(in VenueDesign design)
        {
            var size = Mathf.Max(design.FullFootprint.x, design.FullFootprint.y) * 0.7f;
            var mesh = new Mesh { name = "PartyGlow " + design.Id };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-size, 3f, -size), new Vector3(size, 3f, -size), new Vector3(size, 3f, size), new Vector3(-size, 3f, size),
            });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
