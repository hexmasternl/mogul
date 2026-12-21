using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// The Draw slope preview (slope-creator "Slope preview look", design §7): zone rings (with a link mark when
    /// connected), the white strip with a translucent blue "not built" mask, the blue centre line, each 10 m
    /// segment's colour along both edges, the bend handles (the selected one with an outer ring, so not by colour
    /// alone), a marker on the steepest stretch and one on the first problem. Nothing has a collider and it lives
    /// on the Ignore Raycast layer, so it never blocks camera rays; it never touches the ground or the saves.
    /// </summary>
    public sealed class SlopePreviewView : MonoBehaviour
    {
        public const float StripRaise = 0.15f;
        public const float MaskRaise = 0.25f;
        public const float EdgeRaise = 0.3f;
        public const float LineRaise = 0.4f;
        public const float MarkRaise = 0.5f;
        public const float EdgeWidth = 1.5f;
        public const float LineWidth = 1.2f;

        public static readonly Color StripColour = new Color(1f, 1f, 1f, 0.85f);
        public static readonly Color MaskColour = new Color(0.16f, 0.45f, 0.95f, 0.35f);
        public static readonly Color LineColour = new Color(0.1f, 0.35f, 0.9f, 1f);
        public static readonly Color ZoneColour = new Color(0.1f, 0.35f, 0.9f, 1f);
        public static readonly Color ConnectedColour = new Color(0.12f, 0.6f, 0.3f, 1f);
        public static readonly Color InvalidColour = new Color32(0xc4, 0x2b, 0x1c, 0xff);
        public static readonly Color HandleColour = new Color(1f, 1f, 1f, 1f);

        /// <summary>End sections ("Lift crossing allowed"): amber stripes across the strip, so pattern as well as colour.</summary>
        public static readonly Color EndSectionColour = new Color(0.98f, 0.66f, 0.12f, 0.9f);

        /// <summary>The official start and end points: solid dark bars across the strip.</summary>
        public static readonly Color OfficialPointColour = new Color(0.08f, 0.1f, 0.18f, 1f);

        /// <summary>Stripes of the end-section pattern: this long, every <see cref="StripeEvery"/> metres along the line.</summary>
        public const float StripeLength = 3f;

        public const float StripeEvery = 7f;

        public const float SectionRaise = 0.28f;

        private Material _marker;
        private MeshFilter _strip;
        private MeshFilter _mask;
        private MeshFilter _line;
        private readonly MeshFilter[] _edges = new MeshFilter[8];
        private MeshFilter _startRing;
        private MeshFilter _endRing;
        private MeshFilter _startLink;
        private MeshFilter _endLink;
        private MeshFilter _steepest;
        private MeshFilter _problem;
        private MeshFilter _selectedRing;
        private MeshFilter _endSections;
        private MeshFilter _officialPoints;
        private MeshFilter _zoneHandle;
        private MeshFilter _zoneSelectedRing;
        private readonly List<MeshFilter> _handles = new List<MeshFilter>();

        /// <summary>Bend handles drawn (for tests).</summary>
        public int HandleCount { get; private set; }

        /// <summary>Whether the strip is on show (step 3).</summary>
        public bool StripShown => _strip != null && _strip.gameObject.activeSelf;

        /// <summary>Where the official start point is marked on the map (step 3; for tests).</summary>
        public float2 OfficialStartShown { get; private set; }

        /// <summary>Where the official end point is marked on the map (step 3; for tests).</summary>
        public float2 OfficialEndShown { get; private set; }

        /// <summary>Whether the end sections and official points are on show.</summary>
        public bool SectionsShown => _officialPoints != null && _officialPoints.gameObject.activeSelf;

        /// <summary>The selected zone's move handle, when shown: its centre (for tests).</summary>
        public float2? ZoneHandleShown { get; private set; }

        /// <summary>The colour each edge mesh draws, by colour index (green, blue, red, black).</summary>
        public static Color PisteTint(PisteColour colour) => colour switch
        {
            PisteColour.Green => new Color(0.18f, 0.66f, 0.3f, 1f),
            PisteColour.Blue => new Color(0.13f, 0.38f, 0.88f, 1f),
            PisteColour.Red => new Color(0.84f, 0.14f, 0.14f, 1f),
            _ => new Color(0.06f, 0.06f, 0.06f, 1f),
        };

        public static SlopePreviewView Create(Transform parent, Material marker, Material translucent)
        {
            var go = new GameObject("Slope preview");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<SlopePreviewView>();
            view._marker = marker;
            view._strip = SlopeMeshes.Part(go.transform, "Strip", translucent, StripColour, 1);
            view._mask = SlopeMeshes.Part(go.transform, "Mask", translucent, MaskColour, 2);
            view._line = SlopeMeshes.Part(go.transform, "Centre line", marker, LineColour, 4);
            for (var i = 0; i < view._edges.Length; i++)
            {
                view._edges[i] = SlopeMeshes.Part(go.transform, "Edge " + i, marker, PisteTint((PisteColour)(i % 4)), 3);
            }

            view._startRing = SlopeMeshes.Part(go.transform, "Start zone", marker, ZoneColour, 3);
            view._endRing = SlopeMeshes.Part(go.transform, "End zone", marker, ZoneColour, 3);
            view._startLink = SlopeMeshes.Part(go.transform, "Start link", marker, ConnectedColour, 5);
            view._endLink = SlopeMeshes.Part(go.transform, "End link", marker, ConnectedColour, 5);
            view._steepest = SlopeMeshes.Part(go.transform, "Steepest", marker, PisteTint(PisteColour.Black), 5);
            view._problem = SlopeMeshes.Part(go.transform, "Problem", marker, InvalidColour, 6);
            view._selectedRing = SlopeMeshes.Part(go.transform, "Selected bend", marker, LineColour, 6);
            view._endSections = SlopeMeshes.Part(go.transform, "End sections", marker, EndSectionColour, 3);
            view._officialPoints = SlopeMeshes.Part(go.transform, "Official points", marker, OfficialPointColour, 5);
            view._zoneHandle = SlopeMeshes.Part(go.transform, "Zone handle", marker, HandleColour, 7);
            view._zoneSelectedRing = SlopeMeshes.Part(go.transform, "Selected zone", marker, LineColour, 6);
            view.HideAll();
            return view;
        }

        public void HideAll()
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }

            HandleCount = 0;
            ZoneHandleShown = null;
            MergePointShown = null;
        }

        /// <summary>A zone preview or placed zone: a ring, red when invalid, with a link mark (an inner ring and dot) when connected.</summary>
        public void ShowZone(bool start, float2 centre, float diameter, bool connected, bool valid, HeightField field, MapProfile mapProfile)
        {
            var ring = start ? _startRing : _endRing;
            var link = start ? _startLink : _endLink;
            SlopeMeshes.Ring(ring.sharedMesh, centre, diameter * 0.5f, 1.5f, field, mapProfile, MarkRaise);
            SlopeMeshes.SetColour(ring.GetComponent<Renderer>(), valid ? ZoneColour : InvalidColour);
            ring.gameObject.SetActive(true);
            if (connected)
            {
                SlopeMeshes.Disc(link.sharedMesh, centre, 3f, field, mapProfile, MarkRaise);
            }

            link.gameObject.SetActive(connected);
        }

        public void HideZone(bool start)
        {
            (start ? _startRing : _endRing).gameObject.SetActive(false);
            (start ? _startLink : _endLink).gameObject.SetActive(false);
        }

        /// <summary>The strip, mask, centre line, segment edges, handles and markers of a planned slope.</summary>
        public void ShowSlope(SlopePlan plan, IReadOnlyList<float2> bends, int selected, float handleRadius, HeightField field, MapProfile mapProfile)
        {
            var profile = plan.Profile;
            var points = SlopeMeshes.Thin(profile.Points, 2);
            var half = plan.Width * 0.5f;
            SlopeMeshes.Ribbon(_strip.sharedMesh, points, 0, points.Length - 1, -half, half, field, mapProfile, StripRaise);
            SlopeMeshes.Ribbon(_mask.sharedMesh, points, 0, points.Length - 1, -half, half, field, mapProfile, MaskRaise);
            SlopeMeshes.Ribbon(_line.sharedMesh, points, 0, points.Length - 1, -LineWidth * 0.5f, LineWidth * 0.5f, field, mapProfile, LineRaise);
            _strip.gameObject.SetActive(true);
            _mask.gameObject.SetActive(true);
            _line.gameObject.SetActive(true);
            ShowEdges(profile, half, field, mapProfile);
            ShowSections(profile, plan.Sections, half, field, mapProfile);

            var steepest = profile.Steepest;
            SlopeMeshes.Ring(_steepest.sharedMesh, profile.PointAt(steepest.Middle), math.max(4f, half * 0.4f), 1.2f, field, mapProfile, MarkRaise);
            SlopeMeshes.SetColour(_steepest.GetComponent<Renderer>(), PisteTint(steepest.Colour));
            _steepest.gameObject.SetActive(true);

            if (plan.Issues.Count > 0)
            {
                SlopeMeshes.Ring(_problem.sharedMesh, profile.PointAt(plan.Issues[0].Along), half + 3f, 2f, field, mapProfile, MarkRaise + 0.05f);
                _problem.gameObject.SetActive(true);
            }
            else
            {
                _problem.gameObject.SetActive(false);
            }

            ShowHandles(bends, selected, handleRadius, field, mapProfile);
        }

        public void HideSlope()
        {
            _strip.gameObject.SetActive(false);
            _mask.gameObject.SetActive(false);
            _line.gameObject.SetActive(false);
            foreach (var e in _edges)
            {
                e.gameObject.SetActive(false);
            }

            _steepest.gameObject.SetActive(false);
            _problem.gameObject.SetActive(false);
            _selectedRing.gameObject.SetActive(false);
            _endSections.gameObject.SetActive(false);
            _officialPoints.gameObject.SetActive(false);
            _zoneSelectedRing.gameObject.SetActive(false);
            _zoneHandle.gameObject.SetActive(false);
            ZoneHandleShown = null;
            ShowMergePoint(null, 0f, null, null);
            foreach (var h in _handles)
            {
                h.gameObject.SetActive(false);
            }

            HandleCount = 0;
        }

        /// <summary>Where the merge point is marked (slope-creator "Merge button"), or null when none is shown (for tests).</summary>
        public float2? MergePointShown { get; private set; }

        /// <summary>
        /// Marks the merge point on the preview: a double ring (outer ring and dot), so not by colour alone; null hides it.
        /// </summary>
        public void ShowMergePoint(float2? point, float radius, HeightField field, MapProfile mapProfile)
        {
            if (_mergeMark == null)
            {
                _mergeMark = SlopeMeshes.Part(transform, "Merge point", _marker, MergeColour, 7);
                _mergeDot = SlopeMeshes.Part(transform, "Merge point dot", _marker, MergeColour, 7);
            }

            MergePointShown = point;
            var show = point.HasValue && field != null;
            if (show)
            {
                SlopeMeshes.Ring(_mergeMark.sharedMesh, point.Value, math.max(5f, radius), 1.5f, field, mapProfile, MarkRaise + 0.1f);
                SlopeMeshes.Disc(_mergeDot.sharedMesh, point.Value, 2.5f, field, mapProfile, MarkRaise + 0.1f);
            }

            _mergeMark.gameObject.SetActive(show);
            _mergeDot.gameObject.SetActive(show);
        }

        /// <summary>The merge point mark: violet, apart from the zone blue, link green and problem red.</summary>
        public static readonly Color MergeColour = new Color(0.55f, 0.2f, 0.85f, 1f);

        private MeshFilter _mergeMark;
        private MeshFilter _mergeDot;

        /// <summary>
        /// The official start and end points as bars across the strip and the end sections as stripes
        /// (slope-creator "End sections shown on the preview"); the plain blue mask between them is the middle section.
        /// </summary>
        private void ShowSections(SlopeProfile profile, SlopeSections sections, float half, HeightField field, MapProfile mapProfile)
        {
            if (sections == null)
            {
                _endSections.gameObject.SetActive(false);
                _officialPoints.gameObject.SetActive(false);
                return;
            }

            var stripes = new List<CombineInstance>();
            AddStripes(stripes, profile, sections.OfficialStart, sections.MiddleStart, half, field, mapProfile);
            AddStripes(stripes, profile, sections.MiddleEnd, sections.OfficialEnd, half, field, mapProfile);
            Combine(_endSections, stripes);

            var bars = new List<CombineInstance>();
            AddPiece(bars, profile, sections.OfficialStart - 0.9f, sections.OfficialStart + 0.9f, -half - 2f, half + 2f, field, mapProfile, SectionRaise + 0.05f);
            AddPiece(bars, profile, sections.OfficialEnd - 0.9f, sections.OfficialEnd + 0.9f, -half - 2f, half + 2f, field, mapProfile, SectionRaise + 0.05f);
            Combine(_officialPoints, bars);
            OfficialStartShown = profile.PointAt(sections.OfficialStart);
            OfficialEndShown = profile.PointAt(sections.OfficialEnd);
        }

        private static void AddStripes(List<CombineInstance> into, SlopeProfile profile, float from, float to, float half, HeightField field, MapProfile mapProfile)
        {
            for (var d = from; d < to - 0.5f; d += StripeEvery)
            {
                AddPiece(into, profile, d, math.min(to, d + StripeLength), -half, half, field, mapProfile, SectionRaise);
            }
        }

        private static void AddPiece(List<CombineInstance> into, SlopeProfile profile, float from, float to, float left, float right, HeightField field, MapProfile mapProfile, float raise)
        {
            from = math.clamp(from, 0f, profile.Length);
            to = math.clamp(to, 0f, profile.Length);
            var a = IndexAt(profile, from);
            var b = math.max(a + 1, IndexAt(profile, to));
            if (b >= profile.Points.Length)
            {
                a = math.max(0, profile.Points.Length - 2);
                b = profile.Points.Length - 1;
            }

            var piece = new Mesh();
            SlopeMeshes.Ribbon(piece, profile.Points, a, b, left, right, field, mapProfile, raise);
            into.Add(new CombineInstance { mesh = piece, transform = Matrix4x4.identity });
        }

        private static void Combine(MeshFilter filter, List<CombineInstance> pieces)
        {
            filter.sharedMesh.Clear();
            if (pieces.Count > 0)
            {
                filter.sharedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                filter.sharedMesh.CombineMeshes(pieces.ToArray(), true, true);
            }

            foreach (var c in pieces)
            {
                Destroy(c.mesh);
            }

            filter.gameObject.SetActive(pieces.Count > 0);
        }

        /// <summary>
        /// The selected placed zone in step 3: an outer ring (so not by colour alone) and, when it can move, a centre
        /// handle of <paramref name="handleRadius"/> metres (44 px on screen at mobile scale). Null hides both.
        /// </summary>
        public void ShowSelectedZone(float2? centre, float diameter, bool movable, float handleRadius, HeightField field, MapProfile mapProfile)
        {
            if (centre == null)
            {
                _zoneSelectedRing.gameObject.SetActive(false);
                _zoneHandle.gameObject.SetActive(false);
                ZoneHandleShown = null;
                return;
            }

            SlopeMeshes.Ring(_zoneSelectedRing.sharedMesh, centre.Value, diameter * 0.5f + 3f, 2f, field, mapProfile, MarkRaise + 0.08f);
            _zoneSelectedRing.gameObject.SetActive(true);
            if (movable)
            {
                SlopeMeshes.Disc(_zoneHandle.sharedMesh, centre.Value, handleRadius, field, mapProfile, MarkRaise + 0.1f);
                ZoneHandleShown = centre.Value;
            }
            else
            {
                ZoneHandleShown = null;
            }

            _zoneHandle.gameObject.SetActive(movable);
        }

        /// <summary>Each segment's colour on both edges: one mesh per colour and side, built from that colour's runs.</summary>
        private void ShowEdges(SlopeProfile profile, float half, HeightField field, MapProfile mapProfile)
        {
            for (var colour = 0; colour < 4; colour++)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var filter = _edges[colour + (side > 0f ? 4 : 0)];
                    var combine = new List<CombineInstance>();
                    foreach (var segment in profile.Segments)
                    {
                        if ((int)segment.Colour != colour)
                        {
                            continue;
                        }

                        var from = IndexAt(profile, segment.Start);
                        var to = IndexAt(profile, segment.End);
                        var piece = new Mesh();
                        SlopeMeshes.Ribbon(piece, profile.Points, from, to, side > 0f ? half - EdgeWidth : -half, side > 0f ? half : -half + EdgeWidth, field, mapProfile,
                            EdgeRaise);
                        combine.Add(new CombineInstance { mesh = piece, transform = Matrix4x4.identity });
                    }

                    filter.sharedMesh.Clear();
                    if (combine.Count > 0)
                    {
                        filter.sharedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        filter.sharedMesh.CombineMeshes(combine.ToArray(), true, true);
                    }

                    foreach (var c in combine)
                    {
                        Destroy(c.mesh);
                    }

                    filter.gameObject.SetActive(combine.Count > 0);
                }

            }
        }

        private void ShowHandles(IReadOnlyList<float2> bends, int selected, float radius, HeightField field, MapProfile mapProfile)
        {
            while (_handles.Count < bends.Count)
            {
                _handles.Add(SlopeMeshes.Part(transform, "Bend " + _handles.Count, _marker, HandleColour, 7));
            }

            for (var i = 0; i < _handles.Count; i++)
            {
                var on = i < bends.Count;
                if (on)
                {
                    SlopeMeshes.Disc(_handles[i].sharedMesh, bends[i], radius, field, mapProfile, MarkRaise + 0.1f);
                }

                _handles[i].gameObject.SetActive(on);
            }

            HandleCount = bends.Count;
            if (selected >= 0 && selected < bends.Count)
            {
                SlopeMeshes.Ring(_selectedRing.sharedMesh, bends[selected], radius * 1.6f, radius * 0.35f, field, mapProfile, MarkRaise + 0.12f);
                _selectedRing.gameObject.SetActive(true);
            }
            else
            {
                _selectedRing.gameObject.SetActive(false);
            }
        }

        private static int IndexAt(SlopeProfile profile, float distance)
        {
            var i = System.Array.BinarySearch(profile.Distances, distance);
            return i >= 0 ? i : math.clamp(~i, 0, profile.Distances.Length - 1);
        }

        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                SlopeMeshes.DestroyMesh(filter);
            }
        }
    }
}
