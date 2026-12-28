using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseLessons.Specification
{
    /// <summary>One uploaded file by its public id, for the signed preview address.</summary>
    public class ReadByAttachmentIdSpecification : SingleResultSpecification<LessonAttachment>
    {
        public ReadByAttachmentIdSpecification(Guid attachmentId)
        {
            Query.Where(a => a._LessonAttachmentId == attachmentId);
        }
    }
}
