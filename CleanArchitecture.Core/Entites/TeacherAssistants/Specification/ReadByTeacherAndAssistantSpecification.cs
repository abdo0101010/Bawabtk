using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.TeacherAssistants.Specification
{
    public class ReadByTeacherAndAssistantSpecification : SingleResultSpecification<TeacherAssistant>
    {
        public ReadByTeacherAndAssistantSpecification(int teacherId, int assistantUserId)
        {
            Query.Where(t => t.TeacherId == teacherId && t.AssistantUserId == assistantUserId);
        }
    }
}
