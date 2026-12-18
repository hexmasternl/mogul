using Mogul.Simulation.Visitors.Appearance;

namespace Mogul.Presentation.Staff
{
    /// <summary>
    /// The look of one staff member (game-art-detail-staff-uniforms design §3): the uniform's region swatches are fixed
    /// per kind of staff (look-and-feel §8.8 <i>Staff marks</i>, mirrored from <c>STAFF_LOOK</c> in
    /// <c>build_staff.py</c>); skin, hair, height and (unless given) sex come from a hash of the staff member's id with
    /// the visitor tables, so the look survives save and load without storing anything.
    /// </summary>
    public static class StaffLook
    {
        /// <summary>The ski school suit (<c>instructor-orange</c>, palette cell 40).</summary>
        public const byte InstructorOrange = 40;

        /// <summary>Jacket, trousers, headwear, accent and equipment swatches of a kind of staff.</summary>
        public static (byte Jacket, byte Trousers, byte Headwear, byte Accent, byte Equipment) Uniform(StaffKind kind) => kind switch
        {
            StaffKind.Instructor => (InstructorOrange, InstructorOrange, VisitorPalettes.Snow, VisitorPalettes.Rubber, VisitorPalettes.Snow),
            StaffKind.Worker => (VisitorPalettes.SignalRed, VisitorPalettes.Rubber, VisitorPalettes.Rubber, VisitorPalettes.Rubber, VisitorPalettes.Concrete),
            _ => (VisitorPalettes.Snow, VisitorPalettes.Snow, VisitorPalettes.SignalRed, VisitorPalettes.SignalRed, VisitorPalettes.SignalRed),
        };

        /// <summary>The look of staff member <paramref name="id"/> of <paramref name="kind"/>, with the sex from the hash.</summary>
        public static VisitorAppearance For(StaffKind kind, int id) => For(kind, id, null);

        /// <summary>
        /// The look of staff member <paramref name="id"/> of <paramref name="kind"/>; <paramref name="sex"/> overrides the
        /// hashed sex (instructors keep the ski school's fixed male/female order). The palette is
        /// <see cref="ClothingPalette.Classic"/> and carries no meaning for staff.
        /// </summary>
        public static VisitorAppearance For(StaffKind kind, int id, VisitorSex? sex)
        {
            unchecked
            {
                var rng = new VisitorAppearanceGenerator.SplitMix64(0x5747_4146_0000_0000UL ^ ((ulong)kind << 40) ^ (uint)id);
                var hashedSex = rng.Next(2) == 0 ? VisitorSex.Female : VisitorSex.Male;
                var skin = VisitorPalettes.SkinTones[rng.Next(VisitorPalettes.SkinTones.Length)];
                var hair = VisitorPalettes.HairColours[rng.Next(VisitorPalettes.HairColours.Length)];
                var height = VisitorAppearance.MinHeightScale +
                             (float)(rng.NextDouble() * (VisitorAppearance.MaxHeightScale - VisitorAppearance.MinHeightScale));
                var u = Uniform(kind);
                return new VisitorAppearance(StaffCharacters.Id(kind, sex ?? hashedSex), ClothingPalette.Classic, u.Jacket,
                    u.Trousers, u.Headwear, u.Accent, u.Equipment, skin, hair, height);
            }
        }
    }
}
