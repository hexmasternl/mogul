using System;
using System.Collections.Generic;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tools.Terrain
{
    /// <summary>
    /// Flatten surface (spec terrain-editor): a square mask that follows the pointer, is pinned by a tap or click,
    /// previews the flattened ground and the trees and rocks that go, and applies through
    /// <see cref="GameSession.Flatten"/>. While it is active it owns the mouse wheel (<see cref="BuildPointer.ScrollClaimed"/>).
    /// The unpinned mask needs no plan; a plan is made only when the mask is pinned, moved or resized while pinned.
    /// </summary>
    public sealed class FlattenSurfaceOption : ITerrainEditOption
    {
        public const string OptionId = "flatten";

        private readonly Func<GameSession> _session;
        private readonly Transform _parent;
        private readonly Material _marker;
        private readonly Material _graded;
        private readonly Func<BaseMapLoader> _loader;
        private IReadOnlyList<FlattenIssue> _issues = Array.Empty<FlattenIssue>();

        public FlattenSurfaceOption(Func<GameSession> session, Func<BaseMapLoader> loader, Transform parent, Material marker, Material graded)
        {
            _session = session;
            _loader = loader;
            _parent = parent;
            _marker = marker;
            _graded = graded;
            Side = FlattenLimits.Default.DefaultSide;
        }

        public string Id => OptionId;

        public string Label => TerrainEditText.FlattenSurface;

        public float Side { get; private set; }

        public float2 Centre { get; private set; }

        public bool IsPinned { get; private set; }

        /// <summary>The pinned plan (null while following).</summary>
        public FlattenPlan Plan { get; private set; }

        public IReadOnlyList<FlattenIssue> Issues => _issues;

        public bool IsValidPlacement => IsPinned && Plan != null && _issues.Count == 0;

        public bool CanConfirm => IsValidPlacement && Quote != null && Affordability.IsOk;

        /// <summary>The price of the pinned flatten (null while it has issues); passed on Confirm.</summary>
        public Mogul.Simulation.Economy.Quote Quote { get; private set; }

        public Mogul.Simulation.Economy.Affordability Affordability =>
            Quote != null && Session != null ? Session.CanAfford(Quote) : default;

        public string Figures => Plan != null ? TerrainEditText.FiguresText(Plan) : TerrainEditText.SizeText(Side);

        public string Reason => TerrainEditText.ReasonText(_issues);

        public FlattenMaskView Mask { get; private set; }

        public FlattenPreview Preview { get; private set; }

        /// <summary>The result of the last Confirm that reached the session.</summary>
        public FlattenResult LastResult { get; private set; }

        private GameSession Session => _session();

        private FlattenLimits Limits => Session != null ? Session.FlattenLimits : FlattenLimits.Default;

        public void Begin()
        {
            Side = Limits.DefaultSide;
            IsPinned = false;
            Plan = null;
            Quote = null;
            _issues = Array.Empty<FlattenIssue>();
            Mask = FlattenMaskView.Create(_parent, _marker);
            Preview = FlattenPreview.Create(_parent, _graded);
            var loader = _loader();
            if (loader != null && loader.Trees != null)
            {
                loader.Trees.HighlightMarker = _marker;
            }

            BuildPointer.ScrollClaimed = true;
        }

        public void End()
        {
            BuildPointer.ScrollClaimed = false;
            ClearHighlight();
            if (Mask != null)
            {
                UnityEngine.Object.Destroy(Mask.gameObject);
            }

            if (Preview != null)
            {
                Preview.Dispose();
            }

            Mask = null;
            Preview = null;
            Plan = null;
            Quote = null;
            IsPinned = false;
            _issues = Array.Empty<FlattenIssue>();
        }

        public void Follow(float2 map)
        {
            if (IsPinned)
            {
                return;
            }

            Centre = map;
            DrawFollowing();
        }

        public void Pin(float2 map)
        {
            Centre = map;
            IsPinned = true;
            Replan();
        }

        public void Unpin()
        {
            IsPinned = false;
            Plan = null;
            Quote = null;
            _issues = Array.Empty<FlattenIssue>();
            Preview?.Hide();
            ClearHighlight();
            DrawFollowing();
        }

        public void Resize(int steps)
        {
            if (steps == 0)
            {
                return;
            }

            Side = FlattenLimits.Step(Side, steps);
            if (IsPinned)
            {
                Replan();
            }
            else
            {
                DrawFollowing();
            }
        }

        public bool IsOnPinned(float2 map) => IsPinned && math.cmax(math.abs(map - Centre)) <= Side * 0.5f;

        public bool Confirm()
        {
            if (!IsPinned)
            {
                return false;
            }

            if (Plan == null || Plan.Side != Side || math.any(Plan.Centre != Centre))
            {
                Replan(); // apply exactly what is shown
            }

            if (!CanConfirm)
            {
                return false;
            }

            LastResult = Session.Flatten(Plan, Quote);
            if (!LastResult.Applied)
            {
                Plan = LastResult.Plan;
                _issues = LastResult.Issues;
                Quote = _issues.Count == 0 ? Session.QuoteFlatten(Plan) : null;
                Show();
                return false;
            }

            Unpin();
            Mask?.Redrape(Session.Field); // the ground under it just changed
            return true;
        }

        private void Replan()
        {
            var session = Session;
            if (session?.Field == null)
            {
                return;
            }

            Plan = session.PlanFlatten(Centre, Side);
            _issues = session.CheckFlatten(Plan);
            Quote = _issues.Count == 0 ? session.QuoteFlatten(Plan) : null;
            Show();
        }

        private void Show()
        {
            var session = Session;
            Mask?.Show(Centre, Side, Plan.Band, _issues.Count == 0, session.Field, session.Profile);
            Preview?.Show(Plan, session.Profile);
            var loader = _loader();
            if (loader != null && loader.IsLoaded)
            {
                if (_issues.Count == 0)
                {
                    var (trees, rocks) = session.CoverToClear(Plan);
                    loader.HighlightCover(trees, rocks);
                }
                else
                {
                    loader.HighlightCover(null, null);
                }
            }
        }

        private void DrawFollowing()
        {
            var session = Session;
            if (Mask != null && session?.Field != null)
            {
                Mask.Show(Centre, Side, Limits.BandMin, true, session.Field, session.Profile);
            }
        }

        private void ClearHighlight()
        {
            var loader = _loader();
            if (loader != null && loader.IsLoaded)
            {
                loader.HighlightCover(null, null);
            }
        }
    }
}
