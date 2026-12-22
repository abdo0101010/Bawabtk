namespace CleanArchitecture.Core.Interfaces
{
    public interface ILessonAttachmentService<TRequest, TResponse>
    {
        ValueTask<TResponse> AddAsync(TRequest request);
        ValueTask<List<TResponse>> ReadByLessonAsync(Guid lessonId);
    }
}
