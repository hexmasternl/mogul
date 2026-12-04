using Mogul.Simulation.Session;

namespace Mogul.Simulation.Services.SkiSchool
{
    /// <summary>
    /// Hires one instructor at a ski school (ski-school-instructors spec). Refused (false, nothing changes) at 10
    /// instructors or for an unknown school; otherwise raises <see cref="GameSession.InstructorsChanged"/>.
    /// </summary>
    public sealed class HireInstructorCommand
    {
        public HireInstructorCommand(int schoolId) => SchoolId = schoolId;

        public int SchoolId { get; }

        public bool Execute(GameSession session) => session.ChangeInstructors(SchoolId, +1);
    }

    /// <summary>
    /// Dismisses one instructor at a ski school. Refused (false, nothing changes) at 3 instructors or for an unknown
    /// school; otherwise raises <see cref="GameSession.InstructorsChanged"/>.
    /// </summary>
    public sealed class DismissInstructorCommand
    {
        public DismissInstructorCommand(int schoolId) => SchoolId = schoolId;

        public int SchoolId { get; }

        public bool Execute(GameSession session) => session.ChangeInstructors(SchoolId, -1);
    }
}
