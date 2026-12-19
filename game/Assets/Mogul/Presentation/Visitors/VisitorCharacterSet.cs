using System;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>One catalogue character's meshes (LOD0, LOD1, LOD2), skinned in the <see cref="VisitorBones"/> bone order.</summary>
    [Serializable]
    public struct VisitorCharacterMeshes
    {
        public string Id;
        public VisitorSex Sex;
        public VisitorSport Sport;
        public Mesh[] Lods;
    }

    /// <summary>One gear mesh (e.g. <c>Skis_OnFeet</c>) with its three LODs, skinned only to the gear bones.</summary>
    [Serializable]
    public struct VisitorGearMeshes
    {
        public string Name;
        public Mesh[] Lods;
    }

    /// <summary>
    /// Maps every visitor catalogue id to its LOD meshes and proportion, plus the gear meshes
    /// (assets-visitor-characters design §6, §7). Built by the editor baker next to <see cref="VisitorBones"/>.
    /// </summary>
    public sealed class VisitorCharacterSet : ScriptableObject
    {
        public const int LodCount = 3;

        [SerializeField] private VisitorBones bones;
        [SerializeField] private VisitorCharacterMeshes[] characters = Array.Empty<VisitorCharacterMeshes>();
        [SerializeField] private VisitorGearMeshes[] gear = Array.Empty<VisitorGearMeshes>();

        private Mesh _card;

        public VisitorBones Bones => bones;

        /// <summary>Characters in catalogue order (the renderer's character index).</summary>
        public VisitorCharacterMeshes[] Characters => characters;

        public VisitorGearMeshes[] Gear => gear;

        /// <summary>
        /// The card level shared by every character (game-art-detail-visitors D5): a two-triangle quad, x across in
        /// [-0.5, 0.5] and y up in [0, 1], all vertices in the jacket region. Mogul/Visitor billboards and scales it.
        /// </summary>
        public Mesh Card => _card ? _card : _card = CreateCard();

        /// <summary>Builds the card quad (also used by tests).</summary>
        public static Mesh CreateCard()
        {
            var mesh = new Mesh { name = "VisitorCard", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) });
            mesh.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            var jacket = new Color(0f, 0f, 0f, 1f);
            mesh.SetColors(new[] { jacket, jacket, jacket, jacket });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.bounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2f, 2f, 2f));
            mesh.UploadMeshData(false);
            return mesh;
        }

        /// <summary>Index of a catalogue id in <see cref="Characters"/>; -1 if missing.</summary>
        public int IndexOf(string id)
        {
            for (var i = 0; i < characters.Length; i++)
            {
                if (characters[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Index of a gear mesh by name; -1 if missing.</summary>
        public int GearIndexOf(string name)
        {
            for (var i = 0; i < gear.Length; i++)
            {
                if (gear[i].Name == name)
                {
                    return i;
                }
            }

            return -1;
        }

#if UNITY_EDITOR
        /// <summary>Editor baker entry point (Mogul.Editor.Import.VisitorBaker).</summary>
        public void Set(VisitorBones boneSet, VisitorCharacterMeshes[] characterMeshes, VisitorGearMeshes[] gearMeshes)
        {
            bones = boneSet;
            characters = characterMeshes;
            gear = gearMeshes;
        }
#endif
    }
}
