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

        public VisitorBones Bones => bones;

        /// <summary>Characters in catalogue order (the renderer's character index).</summary>
        public VisitorCharacterMeshes[] Characters => characters;

        public VisitorGearMeshes[] Gear => gear;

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
