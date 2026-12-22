using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.TeacherAssistants.Specification
{
    public class ReadTeacherAssistantByIdSpecification : SingleResultSpecification<TeacherAssistant>
    {
        public ReadTeacherAssistantByIdSpecification(Guid teacherAssistantId)
        {
            Query.Where(t => t._TeacherAssistantId == teacherAssistantId).Include(t => t.AssistantUser);
        }
    }
}
