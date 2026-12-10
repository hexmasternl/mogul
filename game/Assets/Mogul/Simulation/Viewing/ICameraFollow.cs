using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Following a moving target with the camera (camera-navigation "Follow a target"). While following, the focus point
    /// moves smoothly and frame-rate independently to the target's ground position every frame; zoom, rotate and tilt keep
    /// working; any pan ends following. A separate contract from <see cref="ICameraControls"/> so existing implementers
    /// need no change. The camera rig implements it and registers itself in <see cref="CameraFollow.Current"/>.
    /// </summary>
    public interface ICameraFollow
    {
        /// <summary>Whether a target is being followed.</summary>
        bool IsFollowing { get; }

        /// <summary>Follows the point <paramref name="target"/> returns every frame (map x, z); following ends when it returns null.</summary>
        void Follow(Func<float2?> target);

        /// <summary>Ends following; the camera stays where it is.</summary>
        void StopFollowing();

        /// <summary>Raised when following ends for any reason (stopped, panned, target gone).</summary>
        event Action FollowEnded;
    }

    /// <summary>The game camera's follow contract, or null outside a game.</summary>
    public static class CameraFollow
    {
        public static ICameraFollow Current { get; set; }
    }
}
