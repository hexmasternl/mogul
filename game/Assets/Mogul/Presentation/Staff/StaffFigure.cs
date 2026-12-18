using System.Collections.Generic;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Staff
{
    /// <summary>
    /// A staff member's anchor (game-art-detail-staff-uniforms design §4): a plain transform the presenters move, pool
    /// and pick as before, with no renderer of its own. Every enabled figure is drawn by <see cref="StaffRenderSource"/>
    /// through the visitor instanced path, in its <see cref="StaffLook"/> and playing <see cref="Clip"/>.
    /// </summary>
    [ExecuteAlways]
    public sealed class StaffFigure : MonoBehaviour
    {
        private static readonly List<StaffFigure> ActiveFigures = new List<StaffFigure>();

        [SerializeField] private StaffKind kind;
        [SerializeField] private int staffId;
        [SerializeField] private bool fixedSex;
        [SerializeField] private VisitorSex sex;
        [SerializeField] private string clip = "Rest_Stand";

        private VisitorAppearance? _look;

        /// <summary>Every enabled staff figure, in the order they were enabled.</summary>
        public static IReadOnlyList<StaffFigure> Active => ActiveFigures;

        public StaffKind Kind => kind;

        public int StaffId => staffId;

        /// <summary>The visitor clip this figure plays (e.g. <c>Ready_Ski</c>, <c>Run_Straight_Board</c>, <c>Rest_Sit</c>).</summary>
        public string Clip
        {
            get => clip;
            set => clip = value;
        }

        /// <summary>Turn amount for the run clips, −1 … 1.</summary>
        public float Turn { get; set; }

        /// <summary>The fixed uniform with this member's skin, hair, height and sex.</summary>
        public VisitorAppearance Look => _look ??= StaffLook.For(kind, staffId, fixedSex ? sex : (VisitorSex?)null);

        /// <summary>Sets who this figure is; <paramref name="withSex"/> overrides the hashed sex (instructors).</summary>
        public void Set(StaffKind staffKind, int id, VisitorSex? withSex = null)
        {
            kind = staffKind;
            staffId = id;
            fixedSex = withSex.HasValue;
            sex = withSex ?? default;
            _look = null;
        }

        /// <summary>Adds a staff figure anchor to <paramref name="go"/> (or returns the one there).</summary>
        public static StaffFigure On(GameObject go, StaffKind staffKind, int id, string startClip, VisitorSex? withSex = null)
        {
            var figure = go.GetComponent<StaffFigure>() ?? go.AddComponent<StaffFigure>();
            figure.Set(staffKind, id, withSex);
            figure.Clip = startClip;
            return figure;
        }

        private void OnEnable() => ActiveFigures.Add(this);

        private void OnDisable() => ActiveFigures.Remove(this);
    }
}
