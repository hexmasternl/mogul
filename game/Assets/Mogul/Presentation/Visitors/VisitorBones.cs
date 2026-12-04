using System;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>One baked clip for one proportion: a block of rows in the bone texture (assets-visitor-characters design §3, §4).</summary>
    [Serializable]
    public struct VisitorBoneClip
    {
        /// <summary>Clip name without the proportion prefix, e.g. <c>Run_Left_Ski</c>.</summary>
        public string Name;

        /// <summary>The rig proportion the clip was sampled on (female or male rest proportions).</summary>
        public VisitorSex Proportion;

        /// <summary>First texture row of the clip; frame <c>f</c> is row <c>StartRow + f</c>.</summary>
        public int StartRow;

        /// <summary>Frames in the clip at <see cref="VisitorBones.FramesPerSecond"/>; the closing frame of a loop equals frame 0 and is not stored.</summary>
        public int FrameCount;

        /// <summary>Whether the clip loops (wrap frame <c>FrameCount - 1</c> to 0).</summary>
        public bool Loop;

        /// <summary>Gear mesh names the clip shows, e.g. <c>Skis_OnFeet</c>; empty for the rest clips.</summary>
        public string[] Gear;
    }

    /// <summary>
    /// The visitor clips baked into one bone texture (assets-visitor-characters design §3). Every row is one frame of one
    /// clip for one proportion; every bone takes <see cref="TexelsPerBone"/> RGBAHalf texels: texel 0 is the skin
    /// rotation quaternion (xyzw), texel 1 is the skin translation (xyz) and a uniform scale (w). The skin transform
    /// maps a mesh-space vertex (as stored in the FBX meshes, bind pose included) straight to character space
    /// (Y up, metres, pivot between the feet): <c>p' = s * rotate(q, p) + t</c>. Bone indices are the order of
    /// <see cref="BoneNames"/>, which every mesh in <see cref="VisitorCharacterSet"/> uses.
    /// </summary>
    public sealed class VisitorBones : ScriptableObject
    {
        public const int TexelsPerBone = 2;
        public const int FramesPerSecond = 30;

        [SerializeField] private Texture2D texture;
        [SerializeField] private string[] boneNames = Array.Empty<string>();
        [SerializeField] private VisitorBoneClip[] clips = Array.Empty<VisitorBoneClip>();
        [SerializeField] private float maxEncodingError;

        /// <summary>The RGBAHalf bone texture: width = bones × <see cref="TexelsPerBone"/>, height = total frames. Point filtered.</summary>
        public Texture2D Texture => texture;

        /// <summary>Bone names in the bone-index order used by the texture and the meshes.</summary>
        public string[] BoneNames => boneNames;

        public VisitorBoneClip[] Clips => clips;

        /// <summary>Largest distance (metres) between a full-precision skinned test point and its half-encoded version.</summary>
        public float MaxEncodingError => maxEncodingError;

        public int BoneCount => boneNames.Length;

        /// <summary>Finds a clip by name and proportion; -1 if missing.</summary>
        public int IndexOf(string name, VisitorSex proportion)
        {
            for (var i = 0; i < clips.Length; i++)
            {
                if (clips[i].Proportion == proportion && clips[i].Name == name)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Decodes the skin matrices of one texture row (CPU reference of the shader; texture must be readable).</summary>
        public void ReadSkinMatrices(int row, Matrix4x4[] into)
        {
            var data = texture.GetPixelData<ushort>(0);
            var width = texture.width;
            for (var b = 0; b < boneNames.Length; b++)
            {
                var i = (row * width + b * TexelsPerBone) * 4;
                var q = new Quaternion(Mathf.HalfToFloat(data[i]), Mathf.HalfToFloat(data[i + 1]), Mathf.HalfToFloat(data[i + 2]), Mathf.HalfToFloat(data[i + 3]));
                var t = new Vector3(Mathf.HalfToFloat(data[i + 4]), Mathf.HalfToFloat(data[i + 5]), Mathf.HalfToFloat(data[i + 6]));
                var s = Mathf.HalfToFloat(data[i + 7]);
                into[b] = Matrix4x4.TRS(t, Normalised(q), new Vector3(s, s, s));
            }
        }

        private static Quaternion Normalised(Quaternion q)
        {
            var n = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return n > 0f ? new Quaternion(q.x / n, q.y / n, q.z / n, q.w / n) : Quaternion.identity;
        }

#if UNITY_EDITOR
        /// <summary>Editor baker entry point (Mogul.Editor.Import.VisitorBaker).</summary>
        public void Set(Texture2D boneTexture, string[] bones, VisitorBoneClip[] bakedClips, float encodingError)
        {
            texture = boneTexture;
            boneNames = bones;
            clips = bakedClips;
            maxEncodingError = encodingError;
        }
#endif
    }
}
