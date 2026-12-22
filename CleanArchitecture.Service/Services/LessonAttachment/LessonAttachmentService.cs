using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.LessonAttachmentImplemention;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Net;
using CourseLessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using LessonAttachmentEntity = CleanArchitecture.Core.Entites.CourseLessons.LessonAttachment;

namespace CleanArchitecture.Service.Services.LessonAttachment
{
    public class LessonAttachmentService<TRequest, TResponse>(
        IRepository<CourseLessonEntity> lessonRepo,
        IRepository<LessonAttachmentEntity> attachmentRepo) : ILessonAttachmentService<TRequest, TResponse>
    {
        private readonly IRepository<CourseLessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<LessonAttachmentEntity> _attachmentRepo = attachmentRepo;

        public async ValueTask<TResponse> AddAsync(TRequest request)
        {
            var oContract = request as LessonAttachmentOperationContract;
            if (oContract == null)
                throw new ResultException("cannot send null request", (int)HttpStatusCode.BadRequest);

            if (oContract.LessonId == Guid.Empty)
                throw new ResultException("lesson id is required", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(oContract.StoragePath))
                throw new ResultException("the file was not stored", (int)HttpStatusCode.BadRequest);

            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdSpecification(oContract.LessonId));

            if (lesson == null)
                throw new ResultException("the lesson is not found", (int)HttpStatusCode.NotFound);

            var entity = new LessonAttachmentEntity(
                oContract.FileName,
                oContract.SizeBytes,
                oContract.StoragePath,
                oContract.Kind,
                Guid.Empty,
                oContract.MimeType);

            entity.LessonId = lesson.Id;

            var saved = await _attachmentRepo.AddAsync(entity);

            return ToContract(saved, lesson._LessonId) as dynamic;
        }

        public async ValueTask<List<TResponse>> ReadByLessonAsync(Guid lessonId)
        {
            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdSpecification(lessonId));

            if (lesson == null)
                throw new ResultException("the lesson is not found", (int)HttpStatusCode.NotFound);

            var rows = await _attachmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByLessonIdSpecification(lesson.Id));

            var oResult = rows.Select(a => ToContract(a, lesson._LessonId)).ToList();

            return oResult as dynamic;
        }

        private static LessonAttachmentContract ToContract(LessonAttachmentEntity entity, Guid lessonGuid)
        {
            return new LessonAttachmentContract
            {
                LessonAttachmentId = entity._LessonAttachmentId,
                LessonId = lessonGuid,
                FileName = entity.FileName,
                MimeType = entity.MimeType,
                SizeBytes = entity.SizeBytes,
                Url = entity.StoragePath,
                Kind = entity.Kind,
                UploadedAt = entity.CreatedOn
            };
        }
    }
}
