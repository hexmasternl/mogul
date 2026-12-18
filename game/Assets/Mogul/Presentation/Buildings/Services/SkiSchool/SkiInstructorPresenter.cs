using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Staff;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// Shows the instructors of every ski school (assets-ski-school design §9): one figure per instructor, standing in
    /// a row near the bottom of the ski garden nearest to the school, facing downhill, in the fixed order male skis,
    /// female board, female skis, male board, … (<see cref="VariantAt"/>). Each figure is a renderer-less
    /// <see cref="StaffFigure"/> anchor drawn on the visitor figure in the instructor uniform
    /// (game-art-detail-staff-uniforms 3.1): <i>ready on snow</i> while standing, skiing or boarding while leading. Schools sharing a
    /// garden each get their own row, one behind the other. When a school's count changes, figures are added to or
    /// removed from the end of its row; a new garden re-assigns schools to their nearest garden. Instructors teaching a
    /// lesson (game-play-ski-school-lessons design §6) are drawn at their group's head each frame and return to their
    /// standing spot when the session ends.
    /// </summary>
    [DefaultExecutionOrder(-290)]
    public sealed class SkiInstructorPresenter : MonoBehaviour
    {
        /// <summary>The first row stands this far in from the garden's bottom (−Z) edge.</summary>
        public const float FirstRowFromBottomM = 3f;

        /// <summary>Distance between rows of schools sharing a garden.</summary>
        public const float RowStepM = 2f;

        /// <summary>The row starts this far right of the garden centre line (the conveyor is on −X) and steps by <see cref="FigureStepM"/>.</summary>
        public const float RowStartXM = -6f;

        public const float FigureStepM = 1.3f;

        [SerializeField] private SkiSchoolPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;

        private readonly Dictionary<int, List<GameObject>> _figures = new Dictionary<int, List<GameObject>>();
        private readonly Dictionary<int, Transform> _rows = new Dictionary<int, Transform>();
        private readonly Dictionary<GameObject, Pose> _standing = new Dictionary<GameObject, Pose>();
        private readonly List<TeachingInstructor> _teaching = new List<TeachingInstructor>();
        private readonly HashSet<GameObject> _moved = new HashSet<GameObject>();
        private readonly HashSet<GameObject> _stillTeaching = new HashSet<GameObject>();
        private GameSession _session;

        public SkiSchoolPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The figures of a school in row order (empty when it has none).</summary>
        public IReadOnlyList<GameObject> FiguresOf(int schoolId) =>
            _figures.TryGetValue(schoolId, out var list) ? list : (IReadOnlyList<GameObject>)System.Array.Empty<GameObject>();

        /// <summary>All figures shown.</summary>
        public int FigureCount
        {
            get
            {
                var n = 0;
                foreach (var list in _figures.Values)
                {
                    n += list.Count;
                }

                return n;
            }
        }

        /// <summary>The garden nearest to <paramref name="school"/>, or null while there is none.</summary>
        public static BuiltSkiGarden NearestGarden(GameSession session, BuiltSkiSchool school)
        {
            BuiltSkiGarden best = null;
            var bestDistance = float.MaxValue;
            foreach (var garden in session.SkiGardens.All)
            {
                var d = math.distancesq(garden.Centre, school.Centre);
                if (d < bestDistance)
                {
                    best = garden;
                    bestDistance = d;
                }
            }

            return best;
        }

        private void Start() => Attach();

        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            Attach(_runner != null ? _runner.EnsureSession() : null);
        }

        /// <summary>Hooks onto <paramref name="session"/> directly (galleries, profiling scenes).</summary>
        public void Attach(GameSession session)
        {
            if (session == null || session == _session)
            {
                return;
            }

            Detach();
            _session = session;
            _session.SkiGardenBuilt += OnGardenBuilt;
            _session.SkiSchoolBuilt += OnSchoolChanged;
            _session.InstructorsChanged += OnSchoolChanged;
            LayoutAll();
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.SkiGardenBuilt -= OnGardenBuilt;
            _session.SkiSchoolBuilt -= OnSchoolChanged;
            _session.InstructorsChanged -= OnSchoolChanged;
            _session = null;
        }

        private void OnGardenBuilt(BuiltSkiGarden garden) => LayoutAll();

        private void OnSchoolChanged(BuiltSkiSchool school) => LayoutAll();

        /// <summary>Puts every school's figures in its garden's row; adds or removes figures only at the end of a row.</summary>
        public void LayoutAll()
        {
            if (_session == null || _session.Field == null)
            {
                return;
            }

            var rowsPerGarden = new Dictionary<int, int>();
            foreach (var school in _session.SkiSchools.All)
            {
                var garden = NearestGarden(_session, school);
                if (!_figures.TryGetValue(school.Id, out var list))
                {
                    list = new List<GameObject>();
                    _figures[school.Id] = list;
                }

                var count = garden != null ? school.Instructors : 0;
                while (list.Count > count)
                {
                    var last = list[list.Count - 1];
                    list.RemoveAt(list.Count - 1);
                    _standing.Remove(last);
                    _moved.Remove(last);
                    last.SetActive(false);
                    if (Application.isPlaying)
                    {
                        Destroy(last);
                    }
                    else
                    {
                        DestroyImmediate(last);
                    }
                }

                while (list.Count < count)
                {
                    var (sex, board) = VariantAt(list.Count);
                    var figure = new GameObject($"Instructor {school.Id}.{list.Count + 1} ({sex} {(board ? "Board" : "Skis")})");
                    figure.transform.SetParent(Row(school.Id), false);
                    // Drawn by the staff source on the visitor figure (game-art-detail-staff-uniforms 3.1); the id keeps the
                    // look (skin, hair, height) the same after loading.
                    StaffFigure.On(figure, StaffKind.Instructor, StaffId(school.Id, list.Count), StandingClip(board), sex);
                    list.Add(figure);
                }

                if (garden == null)
                {
                    continue;
                }

                rowsPerGarden.TryGetValue(garden.Id, out var row);
                rowsPerGarden[garden.Id] = row + 1;
                for (var i = 0; i < list.Count; i++)
                {
                    var local = new float2(RowStartXM + i * FigureStepM, -SkiSchoolCatalogue.GardenLengthM * 0.5f + FirstRowFromBottomM + row * RowStepM);
                    var p = SkiGardenPlacement.ToWorld(garden.Centre, garden.YawDegrees, local);
                    var y = MapAltitude.ToWorldY(_session.Field.AltitudeAt(p.x, p.y));
                    var pose = new Pose(new Vector3(p.x, y, p.y), Quaternion.Euler(0f, garden.YawDegrees + 180f, 0f));
                    _standing[list[i]] = pose;
                    if (!_moved.Contains(list[i]))
                    {
                        list[i].transform.SetPositionAndRotation(pose.position, pose.rotation);
                    }
                }
            }
        }

        /// <summary>
        /// The figure of instructor <paramref name="index"/> (0-based) in the fixed order male skis, female board, female
        /// skis, male board, … (the order of the first ski school release).
        /// </summary>
        public static (VisitorSex Sex, bool Board) VariantAt(int index) => (index % 4) switch
        {
            0 => (VisitorSex.Male, false),
            1 => (VisitorSex.Female, true),
            2 => (VisitorSex.Female, false),
            _ => (VisitorSex.Male, true),
        };

        /// <summary>The staff id of a school's instructor: stable per school and place in the row.</summary>
        public static int StaffId(int schoolId, int index) => schoolId * 100 + index;

        /// <summary>Standing in the garden: <i>ready on snow</i> (design §5).</summary>
        public static string StandingClip(bool board) => board ? "Ready_Board" : "Ready_Ski";

        /// <summary>Leading a lesson group: skiing or boarding (design §5).</summary>
        public static string LeadingClip(bool board) => board ? "Run_Straight_Board" : "Run_Straight_Ski";

        /// <summary>Where a figure stands when it is not teaching.</summary>
        public bool TryStandingPose(GameObject figure, out Pose pose) => _standing.TryGetValue(figure, out pose);

        private void LateUpdate()
        {
            if (_session == null)
            {
                return;
            }

            _session.Visitors.TeachingInstructors(_teaching);
            Place(_teaching);
        }

        /// <summary>
        /// Draws each instructor in <paramref name="teaching"/> at its position on the ground, facing the way it moves, and
        /// every other figure at its standing spot.
        /// </summary>
        public void Place(IReadOnlyList<TeachingInstructor> teaching)
        {
            if (_session == null || _session.Field == null)
            {
                return;
            }

            if (teaching.Count == 0 && _moved.Count == 0)
            {
                return;
            }

            var stillTeaching = _stillTeaching;
            stillTeaching.Clear();
            foreach (var t in teaching)
            {
                if (!_figures.TryGetValue(t.SchoolId, out var list) || t.Instructor < 0 || t.Instructor >= list.Count)
                {
                    continue;
                }

                var figure = list[t.Instructor].transform;
                var y = MapAltitude.ToWorldY(_session.Field.AltitudeAt(t.Position.x, t.Position.y));
                var target = new Vector3(t.Position.x, y, t.Position.y);
                var step = target - figure.position;
                step.y = 0f;
                var rotation = step.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(step.normalized, Vector3.up) : figure.rotation;
                figure.SetPositionAndRotation(target, rotation);
                SetClip(list[t.Instructor], t.Instructor, leading: true);
                stillTeaching.Add(list[t.Instructor]);
            }

            foreach (var figure in _moved)
            {
                if (!stillTeaching.Contains(figure) && figure != null && _standing.TryGetValue(figure, out var pose))
                {
                    figure.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    SetClip(figure, -1, leading: false);
                }
            }

            _moved.Clear();
            _moved.UnionWith(stillTeaching);
        }

        private static void SetClip(GameObject figure, int index, bool leading)
        {
            var staff = figure.GetComponent<StaffFigure>();
            if (staff == null)
            {
                return;
            }

            var board = staff.Clip != null && staff.Clip.EndsWith("_Board");
            if (index >= 0)
            {
                board = VariantAt(index).Board;
            }

            staff.Clip = leading ? LeadingClip(board) : StandingClip(board);
        }

        private Transform Row(int schoolId)
        {
            if (!_rows.TryGetValue(schoolId, out var row) || row == null)
            {
                row = new GameObject($"Instructors of ski school {schoolId}").transform;
                row.SetParent(transform, false);
                _rows[schoolId] = row;
            }

            return row;
        }

        private void OnDestroy() => Detach();
    }
}
