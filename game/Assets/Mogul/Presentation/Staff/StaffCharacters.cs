using System.Collections.Generic;
using Mogul.Simulation.Visitors.Appearance;

namespace Mogul.Presentation.Staff
{
    /// <summary>The kinds of staff that wear a uniform (look-and-feel §8.8 <i>Staff marks</i>).</summary>
    public enum StaffKind
    {
        Instructor,
        Worker,
        Medic,
    }

    /// <summary>
    /// The six staff characters on the visitor figure (game-art-detail-staff-uniforms design §1): instructor, worker
    /// and medic for both sexes. Built by <c>art/blender/characters/staff/build_staff.py</c>, exported next to the
    /// visitor models and baked into the visitor character set after the 20 visitor characters, so they share the
    /// visitor rig, clips, gear and material. Ids are <c>staff.{kind}.{sex}</c>.
    /// </summary>
    public static class StaffCharacters
    {
        private static readonly VisitorCharacter[] Characters =
        {
            Make(StaffKind.Instructor, VisitorSex.Female), Make(StaffKind.Instructor, VisitorSex.Male),
            Make(StaffKind.Worker, VisitorSex.Female), Make(StaffKind.Worker, VisitorSex.Male),
            Make(StaffKind.Medic, VisitorSex.Female), Make(StaffKind.Medic, VisitorSex.Male),
        };

        /// <summary>All six staff characters (baked after the visitor catalogue).</summary>
        public static IReadOnlyList<VisitorCharacter> All => Characters;

        /// <summary>The character id of a kind and sex, e.g. <c>staff.worker.female</c>.</summary>
        public static string Id(StaffKind kind, VisitorSex sex) =>
            "staff." + kind.ToString().ToLowerInvariant() + "." + sex.ToString().ToLowerInvariant();

        private static VisitorCharacter Make(StaffKind kind, VisitorSex sex) =>
            kind == StaffKind.Worker
                ? new VisitorCharacter(Id(kind, sex), sex, VisitorSport.Ski, OutfitStyle.OnePiece, VisitorHeadwear.Beanie)
                : new VisitorCharacter(Id(kind, sex), sex, VisitorSport.Ski, OutfitStyle.TwoPiece, VisitorHeadwear.Helmet);
    }
}
