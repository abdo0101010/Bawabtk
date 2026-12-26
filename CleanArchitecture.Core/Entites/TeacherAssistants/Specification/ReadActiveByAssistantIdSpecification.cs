using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.TeacherAssistants.Specification
{
    /// <summary>The teachers an assistant still works with.</summary>
    public class ReadActiveByAssistantIdSpecification : Specification<TeacherAssistant>
    {
        public ReadActiveByAssistantIdSpecification(int assistantUserId)
        {
            Query.Where(t => t.AssistantUserId == assistantUserId && t.IsActive);
        }
    }
}
