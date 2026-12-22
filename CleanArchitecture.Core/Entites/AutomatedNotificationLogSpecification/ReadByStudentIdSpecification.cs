using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.AutomatedNotificationLogSpecification
{
    /// <summary>Notification rows of one student, newest first.</summary>
    public class ReadByStudentIdSpecification : Specification<AutomatedNotificationLog>
    {
        public ReadByStudentIdSpecification(int studentId)
        {
            Query.Where(n => n.StudentId == studentId)
                 .OrderByDescending(n => n.CreatedOn);
        }
    }
}
