using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>The ski garden, ski school and the four instructor prefabs (assets-ski-school design §8, §9).</summary>
    [CreateAssetMenu(menuName = "Mogul/Ski school prefab set", fileName = "SkiSchoolPrefabSet")]
    public sealed class SkiSchoolPrefabSet : ScriptableObject
    {
        [SerializeField] private SkiGardenView _garden;
        [SerializeField] private SkiSchoolView _school;

        [Tooltip("In the presenter's order: male skis, female board, female skis, male board.")]
        [SerializeField] private GameObject[] _instructors = Array.Empty<GameObject>();

        public SkiGardenView Garden
        {
            get => _garden;
            set => _garden = value;
        }

        public SkiSchoolView School
        {
            get => _school;
            set => _school = value;
        }

        public GameObject[] Instructors
        {
            get => _instructors;
            set => _instructors = value ?? Array.Empty<GameObject>();
        }

        /// <summary>The figure of instructor <paramref name="index"/> (0-based): the four variants in turn.</summary>
        public GameObject InstructorAt(int index) =>
            _instructors.Length == 0 ? null : _instructors[index % _instructors.Length];
    }
}
