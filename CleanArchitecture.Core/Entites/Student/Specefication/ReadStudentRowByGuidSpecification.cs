using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Student.Specefication
{
    public class ReadStudentRowByGuidSpecification : SingleResultSpecification<StudentProfile>
    {
        public ReadStudentRowByGuidSpecification(Guid studentProfileGuid)
        {
            Query.Where(s => s._StudentProfileId == studentProfileGuid);
        }
    }
}
