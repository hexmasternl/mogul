using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The ski garden and ski school prefabs (assets-ski-school design §8). The instructors are staff figures on the
    /// visitor figure (game-art-detail-staff-uniforms), drawn by <see cref="SkiInstructorPresenter"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Ski school prefab set", fileName = "SkiSchoolPrefabSet")]
    public sealed class SkiSchoolPrefabSet : ScriptableObject
    {
        [SerializeField] private SkiGardenView _garden;
        [SerializeField] private SkiSchoolView _school;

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
    }
}
