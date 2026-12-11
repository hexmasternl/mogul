using System;
using System.Collections.Generic;
using System.Diagnostics;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// A map overlay drawn as a terrain tint (game-ui-map-overlays design §2): it keeps an <see cref="OverlayClassGrid"/>
    /// up to date and hands it to the shared <see cref="TerrainOverlayRenderer"/> while it is on. It follows the running
    /// game (rebinding when a game is started or continued), the play area (a mask of revealed cells) and the theme.
    /// </summary>
    public abstract class TerrainTintOverlay : IMapOverlay
    {
        /// <summary>Real time an overlay may spend per frame working out classes, in milliseconds (the 1 ms budget is for the steady state).</summary>
        public const double WorkBudgetMs = 3.0;

        private readonly Func<GameSession> _session;
        private readonly List<float> _crossings = new List<float>();
        private PlayArea _area;
        private bool _maskDirty = true;

        protected TerrainTintOverlay(string id, string title, string iconClass, IReadOnlyList<OverlayBand> legend, MapOverlayService service,
            TerrainOverlayRenderer renderer, Func<GameSession> session)
        {
            Id = id;
            Title = title;
            IconClass = iconClass;
            Legend = legend;
            Service = service;
            Renderer = renderer;
            _session = session;
        }

        public string Id { get; }

        public string Title { get; }

        public string IconClass { get; }

        public virtual bool IsAvailable => true;

        public IReadOnlyList<OverlayBand> Legend { get; }

        /// <summary>The bands the renderer colours class k + 1 with; the legend unless an overlay tints classes it does not list.</summary>
        public virtual IReadOnlyList<OverlayBand> Palette => Legend;

        public bool IsActive { get; private set; }

        /// <summary>The classes shown while on (made on first activation).</summary>
        public OverlayClassGrid Grid { get; protected set; }

        /// <summary>1 for cells inside a revealed area of <see cref="Grid"/>, for overlays that only tint the play area.</summary>
        public byte[] PlayMask { get; private set; }

        protected MapOverlayService Service { get; }

        protected TerrainOverlayRenderer Renderer { get; }

        /// <summary>The game the overlay reads now.</summary>
        protected GameSession Session { get; private set; }

        public void Activate()
        {
            IsActive = true;
            Bind();
            Grid ??= MakeGrid();
            UpdateMask();
            OnActivate();
            Renderer.Show(Grid, Palette, Service.Night);
            Service.ThemeChanged += OnThemeChanged;
        }

        public void Deactivate()
        {
            IsActive = false;
            Service.ThemeChanged -= OnThemeChanged;
            if (Renderer.Grid == Grid)
            {
                Renderer.Hide();
            }

            OnDeactivate();
        }

        public void Refresh(float realDeltaTime)
        {
            Bind();
            if (UpdateMask())
            {
                OnMaskChanged();
            }

            OnRefresh(realDeltaTime);
            Renderer.Upload();
        }

        /// <summary>Unhooks from the game (scene end).</summary>
        public void Dispose()
        {
            if (Session != null)
            {
                OnUnbind(Session);
            }

            UseArea(null);
            Session = null;
        }

        /// <summary>The grid for the whole map at <paramref name="cellSize"/>.</summary>
        protected static OverlayClassGrid MapGrid(float cellSize) => OverlayClassGrid.ForMap(MapAltitude.MapSize, cellSize);

        protected abstract OverlayClassGrid MakeGrid();

        /// <summary>Fills <see cref="Grid"/> for the current state as it is turned on.</summary>
        protected abstract void OnActivate();

        protected virtual void OnDeactivate()
        {
        }

        /// <summary>Every frame while on.</summary>
        protected abstract void OnRefresh(float realDeltaTime);

        /// <summary>After a reveal changed <see cref="PlayMask"/> while on.</summary>
        protected virtual void OnMaskChanged()
        {
        }

        protected virtual void OnBind(GameSession session)
        {
        }

        protected virtual void OnUnbind(GameSession session)
        {
        }

        /// <summary>Whether the per-frame work budget is spent.</summary>
        protected static bool OverBudget(long startTicks) =>
            (Stopwatch.GetTimestamp() - startTicks) * 1000.0 / Stopwatch.Frequency > WorkBudgetMs;

        /// <summary>Follows the running game now (also while off, so edits reach overlays that cache classes).</summary>
        public void Bind()
        {
            var session = _session();
            if (session == Session)
            {
                UseArea(session?.PlayArea);
                return;
            }

            if (Session != null)
            {
                OnUnbind(Session);
            }

            Session = session;
            UseArea(session?.PlayArea);
            _maskDirty = true;
            if (session != null)
            {
                OnBind(session);
            }
        }

        private void UseArea(PlayArea area)
        {
            if (area == _area)
            {
                return;
            }

            if (_area != null)
            {
                _area.Changed -= OnAreaChanged;
            }

            _area = area;
            if (_area != null)
            {
                _area.Changed += OnAreaChanged;
            }

            _maskDirty = true;
        }

        private void OnAreaChanged() => _maskDirty = true;

        private bool UpdateMask()
        {
            if (!_maskDirty || Grid == null)
            {
                return false;
            }

            _maskDirty = false;
            PlayMask ??= new byte[Grid.CellsX * Grid.CellsZ];
            AreaRaster.PlayMask(_area, Grid.Origin, Grid.CellSize, Grid.CellsX, Grid.CellsZ, PlayMask, _crossings);
            return true;
        }

        private void OnThemeChanged() => Renderer.SetPalette(Palette, Service.Night);
    }
}
