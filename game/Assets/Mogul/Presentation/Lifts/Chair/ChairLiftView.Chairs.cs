using UnityEngine;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>The chairs of the view: instanced by <see cref="ChairDrawer"/>, swung by the lift's pendulum.</summary>
    public sealed partial class ChairLiftView
    {
        /// <summary>The instanced chairs.</summary>
        public ChairDrawer Chairs { get; private set; }

        /// <summary>Forces the chairs' LOD bucket (0 or 1), or -1 for the distance buckets.</summary>
        public int ForceChairLod { get; set; } = -1;

        /// <summary>The lift's chair swing (one pendulum for every chair).</summary>
        public ChairSwing Swing { get; } = new ChairSwing();

        /// <summary>The swing angle the chairs are drawn with (radians, positive: seats forward).</summary>
        public float SwingRadians => Swing.Theta;

        /// <summary>Advances the swing by a frame under the cable's current acceleration.</summary>
        public void StepSwing(float dt) => Swing.Step(ChairSwing.CableAcceleration(Lift.State), dt);

        partial void BuildChairs() => Chairs = new ChairDrawer(Lift, _kit, _info.Palette);

        partial void DrawChairs(Vector3 cameraWorld, float alpha, float dt)
        {
            StepSwing(dt);
            PlaceChairs(cameraWorld, alpha, true);
        }

        /// <summary>Places the chairs for this frame and, when <paramref name="draw"/>, queues them (public for tests).</summary>
        public void PlaceChairs(Vector3 cameraWorld, float alpha, bool draw)
        {
            Chairs.Prepare(transform.localToWorldMatrix, cameraWorld, alpha, SwingRadians, ForceChairLod);
            if (draw)
            {
                Chairs.Draw(Cable.bounds);
            }
        }

        partial void DestroyChairs() => Chairs?.Dispose();
    }
}
