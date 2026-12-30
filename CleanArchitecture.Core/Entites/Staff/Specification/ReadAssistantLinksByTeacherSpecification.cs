using Ardalis.Specification;
using CleanArchitecture.Core.Entites.TeacherAssistants;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>The teacher/assistant links that belong to one teacher, with the assistant user loaded.</summary>
    public class ReadAssistantLinksByTeacherSpecification : Specification<TeacherAssistant>
    {
        public ReadAssistantLinksByTeacherSpecification(int teacherId)
        {
            Query.Where(a => a.TeacherId == teacherId)
                 .Include(a => a.AssistantUser);
        }
    }
}
