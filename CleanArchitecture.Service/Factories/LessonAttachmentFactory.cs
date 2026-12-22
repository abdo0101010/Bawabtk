using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Services.LessonAttachment;
using huzcodes.Persistence.Interfaces.Repositories;
using CourseLessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using LessonAttachmentEntity = CleanArchitecture.Core.Entites.CourseLessons.LessonAttachment;

namespace CleanArchitecture.Service.Factories
{
    public class LessonAttachmentFactory<TRequest, TResponse>(
        IRepository<CourseLessonEntity> lessonRepo,
        IRepository<LessonAttachmentEntity> attachmentRepo)
    {
        private readonly IRepository<CourseLessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<LessonAttachmentEntity> _attachmentRepo = attachmentRepo;

        public ILessonAttachmentService<TRequest, TResponse> Build()
        {
            return new LessonAttachmentService<TRequest, TResponse>(_lessonRepo, _attachmentRepo);
        }
    }
}
