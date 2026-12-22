using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.TeacherAssistants.Specification
{
    /// <summary>The assistants a teacher still works with.</summary>
    public class ReadActiveByTeacherIdSpecification : Specification<TeacherAssistant>
    {
        public ReadActiveByTeacherIdSpecification(int teacherId)
        {
            Query.Where(t => t.TeacherId == teacherId && t.IsActive)
                 .Include(t => t.AssistantUser)
                 .OrderBy(t => t.CreatedOn);
        }
    }
}
