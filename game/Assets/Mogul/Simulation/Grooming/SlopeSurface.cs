namespace Mogul.Simulation.Grooming
{
    /// <summary>How a slope's surface looks (groomer-visuals "Corduroy after grooming", "Moguls are visible").</summary>
    public enum SlopeSurface
    {
        /// <summary>Packed snow: no stripes, no bumps.</summary>
        Packed,

        /// <summary>Fine stripes along the centre line, from the end of grooming until 19:00 the next day.</summary>
        Corduroy,

        Moguls1,
        Moguls2,
        Moguls3,
    }

    public sealed partial class GroomingSystem
    {
        /// <summary>The look of slope <paramref name="slopeId"/> now: moguls by level, else corduroy after a grooming, else packed.</summary>
        public SlopeSurface SurfaceOf(int slopeId)
        {
            var g = Of(slopeId);
            if (g == null)
            {
                return SlopeSurface.Packed;
            }

            var now = _session.Calendar.GameSeconds;
            var level = GroomingRules.MogulLevel(GroomingRules.DaysUngroomed(g.LastGroomedDay, now));
            if (level > 0)
            {
                return SlopeSurface.Packed + 1 + level;
            }

            return g.GroomedAtSeconds.HasValue && now >= g.GroomedAtSeconds.Value
                   && now < GroomingRules.AtLocal(g.LastGroomedDay + 1, GroomingRules.RunStartHour)
                ? SlopeSurface.Corduroy
                : SlopeSurface.Packed;
        }
    }
}
