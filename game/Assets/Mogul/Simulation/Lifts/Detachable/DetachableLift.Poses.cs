namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>A chair's weather cover on a lift with covers: none fitted, raised behind the backrest, or closed over the riders.</summary>
    public enum ChairCover : byte
    {
        None,
        Open,
        Closed,
    }

    /// <summary>The six chair meshes per type (design §6), one per bar and cover pose.</summary>
    public enum DetachableChairPose : byte
    {
        BarUp,
        BarDown,
        BarUpCoverOpen,
        BarDownCoverOpen,
        BarDownCoverClosed,
        BarUpCoverClosed,
    }

    public sealed partial class DetachableLift
    {
        /// <summary>The bar goes down this far past the load line (m).</summary>
        public const float BarDownAfterLoad = 10f;

        /// <summary>The bar goes up this far before the unloading point (m).</summary>
        public const float BarUpBeforeUnload = 30f;

        /// <summary>Riders close the cover this far past the load line, after the bar is down (m).</summary>
        public const float CoverCloseAfterLoad = 20f;

        /// <summary>The cover opens this far before the unloading point, before the bar goes up (m).</summary>
        public const float CoverOpenBeforeUnload = 40f;

        /// <summary>Rider comfort (0–100): higher with covers fitted, plus the Heated seats bonus (up to 100).</summary>
        public float Comfort => Modifiers.Comfort(HasCovers ? Type.ComfortCovered : Type.ComfortOpen);

        /// <summary>
        /// Fits or removes the covers on every chair at once. Riders already on a chair when covers are fitted keep
        /// theirs open until they unload (they did not ask for one).
        /// </summary>
        public void SetCovers(bool fitted)
        {
            if (fitted && !HasCovers)
            {
                for (var i = 0; i < ChairCount; i++)
                {
                    if (RidersOn(i) > 0)
                    {
                        _wantsCover[i] = false;
                    }
                }
            }

            HasCovers = fitted;
        }

        /// <summary>The restraint bar (derived): down with riders from load + 10 m to unload − 30 m, else up.</summary>
        public bool IsBarDown(int index) => IsBarDown(index, ChairX(index));

        public bool IsBarDown(int index, double x) =>
            RidersOn(index) > 0 && x >= Track.LoadLineX + BarDownAfterLoad && x < Track.UnloadX - BarUpBeforeUnload;

        /// <summary>
        /// The cover (derived, design §4): none without covers; on the up side closed when the riders want it from
        /// load + 20 m to unload − 40 m; on the down side closed from the top attach point to the base detach point;
        /// open everywhere else.
        /// </summary>
        public ChairCover CoverOf(int index) => CoverOf(index, ChairX(index));

        public ChairCover CoverOf(int index, double x)
        {
            if (!HasCovers)
            {
                return ChairCover.None;
            }

            if (x >= Track.TopAttachX && x < Track.BaseDetachX)
            {
                return ChairCover.Closed;
            }

            var closed = RidersOn(index) > 0 && WantsCover(index)
                         && x >= Track.LoadLineX + CoverCloseAfterLoad && x < Track.UnloadX - CoverOpenBeforeUnload;
            return closed ? ChairCover.Closed : ChairCover.Open;
        }

        /// <summary>Weather a chair's riders feel (0–1): 0.3 under a closed cover, else 1.</summary>
        public float ExposureOf(int index) => CoverOf(index) == ChairCover.Closed ? Type.CoveredExposure : 1f;

        /// <summary>Which of the six chair meshes a chair shows at <paramref name="x"/>.</summary>
        public DetachableChairPose PoseOf(int index, double x)
        {
            var bar = IsBarDown(index, x);
            return CoverOf(index, x) switch
            {
                ChairCover.Open => bar ? DetachableChairPose.BarDownCoverOpen : DetachableChairPose.BarUpCoverOpen,
                ChairCover.Closed => bar ? DetachableChairPose.BarDownCoverClosed : DetachableChairPose.BarUpCoverClosed,
                _ => bar ? DetachableChairPose.BarDown : DetachableChairPose.BarUp,
            };
        }
    }
}
