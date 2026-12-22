
namespace CleanArchitecture.Core.Entites.TeacherAssistants
{
    public class TeacherAssistant : BaseEntity
    {
        public Guid _TeacherAssistantId { get; set; }
        public int TeacherId { get; set; }        // FK -> User.Id (Role = Teacher)
        public int AssistantUserId { get; set; }  // FK -> User.Id (Role = Assistant)
        public bool IsActive { get; set; } = true;

        // Relations
        public CleanArchitecture.Core.Entites.Users.User Teacher { get; set; } = null!;
        public CleanArchitecture.Core.Entites.Users.User AssistantUser { get; set; } = null!;

        public TeacherAssistant() { } // ef core ctor

        public TeacherAssistant(int teacherId, int assistantUserId, Guid createdBy)
        {
            _TeacherAssistantId = Guid.NewGuid();
            TeacherId = teacherId;
            AssistantUserId = assistantUserId;
            IsActive = true;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
