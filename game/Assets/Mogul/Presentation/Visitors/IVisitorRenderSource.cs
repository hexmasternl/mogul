using System;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>One visitor as a render source hands it to <see cref="VisitorRenderer"/> (assets-visitor-characters design §6).</summary>
    public struct VisitorRenderInstance
    {
        /// <summary>Stable visitor id: keys the pose blend and the idle time offset.</summary>
        public int Id;

        /// <summary>World position of the character origin (between the feet).</summary>
        public Vector3 Position;

        /// <summary>Rotation about +Y in radians.</summary>
        public float Yaw;

        /// <summary>Uniform height scale (<c>VisitorAppearance.HeightScale</c>).</summary>
        public float HeightScale;

        /// <summary>Index into <see cref="VisitorCharacterSet.Characters"/>.</summary>
        public int Character;

        /// <summary>Index into <see cref="VisitorBones.Clips"/> of either proportion; the renderer uses the character's own.</summary>
        public int Clip;

        /// <summary><c>VisitorAppearance.PackedColours</c>.</summary>
        public ulong Colours;

        /// <summary>
        /// Turn amount for the run clips, −1 (full left) … 1 (full right): with <see cref="Clip"/> a <c>Run_Straight_*</c>
        /// clip the renderer blends towards <c>Run_Left_*</c> or <c>Run_Right_*</c> by |Turn|. Ignored for other clips.
        /// </summary>
        public float Turn;

        /// <summary>Mirror the character in its own X: the right-hand T-bar place (<see cref="VisitorAttachment.Mirror"/>).</summary>
        public bool Mirror;
    }

    /// <summary>Feeds <see cref="VisitorRenderer"/>: the gallery, and later the visitor simulation presenter.</summary>
    public interface IVisitorRenderSource
    {
        int Count { get; }

        /// <summary>The <see cref="Count"/> visitors to draw this frame.</summary>
        ReadOnlySpan<VisitorRenderInstance> Instances { get; }
    }
}
