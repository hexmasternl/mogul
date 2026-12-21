namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// A store's achievement service (game-play-achievements design §8), for example Steam later. Every unlock and every
    /// progress change of the local profile is passed on, and at startup the whole profile is passed again so a platform
    /// added later catches up. The local file stays the source of truth; calls may throw, the profile catches and logs.
    /// </summary>
    public interface IAchievementPlatform
    {
        /// <summary>Unlocks the achievement with this API name (the catalogue id).</summary>
        void Unlock(string id);

        /// <summary>Sets a counted achievement's progress (<paramref name="value"/> of <paramref name="target"/>).</summary>
        void SetProgress(string id, int value, int target);
    }

    /// <summary>The default platform: nothing beyond the local profile file.</summary>
    public sealed class LocalAchievementPlatform : IAchievementPlatform
    {
        public void Unlock(string id)
        {
        }

        public void SetProgress(string id, int value, int target)
        {
        }
    }
}
