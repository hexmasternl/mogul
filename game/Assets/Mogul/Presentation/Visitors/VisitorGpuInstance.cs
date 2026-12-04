using System.Runtime.InteropServices;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>
    /// One visitor as the <c>Mogul/Visitor</c> shader reads it (<c>VisitorInstance</c> in VisitorSkinning.hlsl,
    /// assets-visitor-characters design §6). 64 bytes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VisitorGpuInstance
    {
        public const int Stride = 64;

        /// <summary>Mirror the character in its own X before scale and yaw: the right-hand T-bar place (VisitorAttachPoints).</summary>
        public const uint FlagMirror = 1u;

        /// <summary>World position of the character origin (between the feet).</summary>
        public Vector3 Position;

        /// <summary>Rotation about +Y in radians.</summary>
        public float Yaw;

        /// <summary>Uniform height scale.</summary>
        public float Scale;

        /// <summary>Index into <see cref="VisitorCharacterSet.Characters"/>.</summary>
        public uint Character;

        /// <summary>Clip table index (<see cref="VisitorBones.Clips"/>) of the outgoing pose, for this visitor's proportion.</summary>
        public uint ClipA;

        /// <summary>Seconds into clip A.</summary>
        public float TimeA;

        /// <summary>Clip table index of the current pose.</summary>
        public uint ClipB;

        /// <summary>Seconds into clip B.</summary>
        public float TimeB;

        /// <summary>Weight of clip B, 0…1.</summary>
        public float Blend;

        /// <summary>Swatches of regions 0–3 (<c>VisitorAppearance.PackedColours</c> low word).</summary>
        public uint ColoursLo;

        /// <summary>Swatches of regions 4–6 (<c>VisitorAppearance.PackedColours</c> high word).</summary>
        public uint ColoursHi;

        /// <summary>Bit flags: <see cref="FlagMirror"/>.</summary>
        public uint Flags;

        private uint _pad1;
        private uint _pad2;

        /// <summary>Sets both colour words from <c>VisitorAppearance.PackedColours</c>.</summary>
        public void SetColours(ulong packed)
        {
            ColoursLo = (uint)packed;
            ColoursHi = (uint)(packed >> 32);
        }
    }

    /// <summary>Shader property ids shared by the visitor shader, the cull pass and their tests.</summary>
    public static class VisitorShaderIds
    {
        public static readonly int Bones = Shader.PropertyToID("_VisitorBones");
        public static readonly int Clips = Shader.PropertyToID("_VisitorClips");
        public static readonly int Instances = Shader.PropertyToID("_VisitorInstances");
        public static readonly int Visible = Shader.PropertyToID("_VisitorVisible");
        public static readonly int ListOffset = Shader.PropertyToID("_VisitorListOffset");
        public static readonly int Influences = Shader.PropertyToID("_VisitorInfluences");
        public static readonly int AlbedoOnly = Shader.PropertyToID("_AlbedoOnly");

        /// <summary>Bone weights per vertex at LOD0, LOD1 and LOD2 (design §6).</summary>
        public static readonly int[] InfluencesByLod = { 4, 2, 1 };

        /// <summary>Start row and frame count of every clip, as <c>_VisitorClips</c> holds them.</summary>
        public static uint[] ClipTable(VisitorBones bones)
        {
            var clips = bones.Clips;
            var table = new uint[clips.Length * 2];
            for (var i = 0; i < clips.Length; i++)
            {
                table[i * 2] = (uint)clips[i].StartRow;
                table[i * 2 + 1] = (uint)clips[i].FrameCount;
            }

            return table;
        }

        /// <summary>
        /// Weights the shader may use for <paramref name="mesh"/> at <paramref name="lod"/>: 4 / 2 / 1, but never more
        /// than the mesh's blend-weight attribute holds (a shorter attribute reads back padded, not zero).
        /// </summary>
        public static int InfluencesFor(Mesh mesh, int lod)
        {
            var stored = mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight)
                ? mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.BlendWeight)
                : 1;
            return Mathf.Clamp(Mathf.Min(InfluencesByLod[lod], stored), 1, 4);
        }
    }
}
