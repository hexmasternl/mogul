using System;
using Mogul.Simulation.Services.SkiSchool;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Building ski gardens and ski schools, and their instructors (assets-ski-school design §5).</summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised after a ski garden is added to <see cref="SkiGardens"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltSkiGarden> SkiGardenBuilt;

        /// <summary>Raised after a ski school is added to <see cref="SkiSchools"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltSkiSchool> SkiSchoolBuilt;

        /// <summary>Raised when a school's instructor count changed (never for a refused hire or dismissal).</summary>
        public event Action<BuiltSkiSchool> InstructorsChanged;

        /// <summary>Checks a ski garden placement against the terrain, the built buildings and the standing trees; changes nothing.</summary>
        public SkiGardenPlacementResult CheckSkiGarden(float2 centre, float yawDegrees)
        {
            var result = SkiGardenPlacement.Evaluate(RequireField(), centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            if (result.IsValid && !InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(SkiPlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(result.Outline) ? result.WithIssue(SkiPlacementIssue.OnSlope) : result;
        }

        /// <summary>
        /// Checks a ski school placement like <see cref="CheckSkiGarden"/>. While the resort has no ski garden, a spot
        /// that is otherwise valid gets <see cref="SkiPlacementIssue.NoSkiGarden"/>.
        /// </summary>
        public SkiSchoolPlacementResult CheckSkiSchool(float2 centre, float yawDegrees)
        {
            var result = SkiSchoolPlacement.Evaluate(RequireField(), centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            if (result.IsValid && !InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(SkiPlacementIssue.OutsidePlayArea);
            }

            if (result.IsValid && OnSlope(result.Outline))
            {
                return result.WithIssue(SkiPlacementIssue.OnSlope);
            }

            return result.IsValid && SkiGardens.Count == 0 ? result.WithIssue(SkiPlacementIssue.NoSkiGarden) : result;
        }

        internal BuiltSkiGarden AddSkiGarden(float2 centre, float yawDegrees, in SkiGardenPlacementResult placement)
        {
            var garden = SkiGardens.Add(centre, yawDegrees);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.SkiGarden, garden.Id);
            ClearTrees(placement.Trees);
            SkiGardenBuilt?.Invoke(garden);
            return garden;
        }

        internal BuiltSkiSchool AddSkiSchool(float2 centre, float yawDegrees, in SkiSchoolPlacementResult placement)
        {
            var school = SkiSchools.Add(centre, yawDegrees, placement.FloorAltitude);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.SkiSchool, school.Id);
            ClearTrees(placement.Trees);
            SkiSchoolBuilt?.Invoke(school);
            return school;
        }

        /// <summary>Moves a school's instructor count by <paramref name="delta"/> within 3..10; false (and no event) when it cannot.</summary>
        internal bool ChangeInstructors(int schoolId, int delta)
        {
            var school = SkiSchools.Find(schoolId);
            if (school == null)
            {
                return false;
            }

            var count = school.Instructors + delta;
            if (count < SkiSchoolCatalogue.MinInstructors || count > SkiSchoolCatalogue.MaxInstructors || count == school.Instructors)
            {
                return false;
            }

            school.Instructors = count;
            Visitors.LessonSettingsChanged(); // the lesson warnings may be raised again (game-play-ski-school-lessons design §7)
            InstructorsChanged?.Invoke(school);
            return true;
        }
    }
}
