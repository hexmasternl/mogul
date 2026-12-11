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

        public float2 Centre { get; private set; }

        /// <summary>Clockwise from above; 0 runs the conveyor toward +Z.</summary>
        public float YawDegrees { get; private set; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SkiSchoolCatalogue.GardenItem.FootprintM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
        }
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

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>Altitude of the floor: the highest ground under the footprint when it was built.</summary>
        public float FloorAltitude { get; private set; }

        /// <summary>Every instructor teaches both skiing and snowboarding.</summary>
        public int Instructors { get; internal set; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, SkiSchoolCatalogue.SchoolItem.FootprintM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }
    }

    /// <summary>The ski gardens built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class SkiGardenRegistry
    {
        private readonly List<BuiltSkiGarden> _all = new List<BuiltSkiGarden>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        /// <summary>The id the next one gets; saved so freed ids are not given out again (format 39, game-play-demolish-move-structures).</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltSkiGarden> All => _all;

        /// <summary>Removes the entry with id <paramref name="id"/> and its footprint (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all.RemoveAt(i);
            _footprints.RemoveAt(i);
            return true;
        }

        /// <summary>Moves entry <paramref name="id"/> to a new spot and updates its footprint, keeping its id and state (design §8).</summary>
        internal bool Relocate(int id, float2 centre, float yawDegrees, float floorAltitude)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all[i].MoveTo(centre, yawDegrees, floorAltitude);
            _footprints[i] = _all[i].Footprint;
            return true;
        }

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

        /// <summary>The id the next one gets; saved so freed ids are not given out again (format 39, game-play-demolish-move-structures).</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltSkiSchool> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Removes the entry with id <paramref name="id"/> and its footprint (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all.RemoveAt(i);
            _footprints.RemoveAt(i);
            return true;
        }

        /// <summary>Moves entry <paramref name="id"/> to a new spot and updates its footprint, keeping its id and state (design §8).</summary>
        internal bool Relocate(int id, float2 centre, float yawDegrees, float floorAltitude)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all[i].MoveTo(centre, yawDegrees, floorAltitude);
            _footprints[i] = _all[i].Footprint;
            return true;
        }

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
