using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.SkiSchool
{
    /// <summary>A ski garden built in the game. Its netting, boards and conveyor follow the terrain, so only where it stands is kept.</summary>
    public sealed class BuiltSkiGarden
    {
        public BuiltSkiGarden(int id, float2 centre, float yawDegrees)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public int Id { get; }

        public float2 Centre { get; }

        /// <summary>Clockwise from above; 0 runs the conveyor toward +Z.</summary>
        public float YawDegrees { get; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SkiSchoolCatalogue.GardenItem.FootprintM);
    }

    /// <summary>A ski school built in the game, with its instructors (3 to 10).</summary>
    public sealed class BuiltSkiSchool
    {
        public BuiltSkiSchool(int id, float2 centre, float yawDegrees, float floorAltitude, int instructors)
        {
            Id = id;
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
            Instructors = instructors;
        }

        public int Id { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        /// <summary>Altitude of the floor: the highest ground under the footprint when it was built.</summary>
        public float FloorAltitude { get; }

        /// <summary>Every instructor teaches both skiing and snowboarding.</summary>
        public int Instructors { get; internal set; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SkiSchoolCatalogue.SchoolItem.FootprintM);
    }

    /// <summary>The ski gardens built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class SkiGardenRegistry
    {
        private readonly List<BuiltSkiGarden> _all = new List<BuiltSkiGarden>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        public IReadOnlyList<BuiltSkiGarden> All => _all;

        /// <summary>The garden with id <paramref name="id"/>; null when none.</summary>
        public BuiltSkiGarden Find(int id) => _all.Find(g => g.Id == id);

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Adds a garden with the next id. The session checks the spot first (<c>BuildSkiGardenCommand</c>).</summary>
        public BuiltSkiGarden Add(float2 centre, float yawDegrees) => Insert(new BuiltSkiGarden(_nextId++, centre, yawDegrees));

        /// <summary>Adds a garden as it was saved, keeping its id; the next id continues after the highest seen.</summary>
        internal BuiltSkiGarden Restore(int id, float2 centre, float yawDegrees)
        {
            _nextId = Math.Max(_nextId, id + 1);
            return Insert(new BuiltSkiGarden(id, centre, yawDegrees));
        }

        private BuiltSkiGarden Insert(BuiltSkiGarden garden)
        {
            _all.Add(garden);
            _footprints.Add(garden.Footprint);
            return garden;
        }
    }

    /// <summary>The ski schools built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class SkiSchoolRegistry
    {
        private readonly List<BuiltSkiSchool> _all = new List<BuiltSkiSchool>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        public IReadOnlyList<BuiltSkiSchool> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>The school with <paramref name="id"/>, or null.</summary>
        public BuiltSkiSchool Find(int id)
        {
            foreach (var school in _all)
            {
                if (school.Id == id)
                {
                    return school;
                }
            }

            return null;
        }

        /// <summary>Adds a school with the next id and the starting instructors. The session checks the spot first (<c>BuildSkiSchoolCommand</c>).</summary>
        public BuiltSkiSchool Add(float2 centre, float yawDegrees, float floorAltitude) =>
            Insert(new BuiltSkiSchool(_nextId++, centre, yawDegrees, floorAltitude, SkiSchoolCatalogue.InstructorsAtStart));

        /// <summary>
        /// Adds a school as it was saved, keeping its id and instructors (clamped to 3..10); the next id continues
        /// after the highest seen.
        /// </summary>
        internal BuiltSkiSchool Restore(int id, float2 centre, float yawDegrees, float floorAltitude, int instructors)
        {
            _nextId = Math.Max(_nextId, id + 1);
            var count = Math.Min(SkiSchoolCatalogue.MaxInstructors, Math.Max(SkiSchoolCatalogue.MinInstructors, instructors));
            return Insert(new BuiltSkiSchool(id, centre, yawDegrees, floorAltitude, count));
        }

        private BuiltSkiSchool Insert(BuiltSkiSchool school)
        {
            _all.Add(school);
            _footprints.Add(school.Footprint);
            return school;
        }
    }
}
