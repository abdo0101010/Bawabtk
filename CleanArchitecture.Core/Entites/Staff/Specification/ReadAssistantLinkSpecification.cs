using Ardalis.Specification;
using CleanArchitecture.Core.Entites.TeacherAssistants;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>The link between one teacher and one assistant, so a repeated "add" does not duplicate it.</summary>
    public class ReadAssistantLinkSpecification : SingleResultSpecification<TeacherAssistant>
    {
        public ReadAssistantLinkSpecification(int teacherId, int assistantUserId)
        {
            Query.Where(a => a.TeacherId == teacherId && a.AssistantUserId == assistantUserId);
        }
    }
}
