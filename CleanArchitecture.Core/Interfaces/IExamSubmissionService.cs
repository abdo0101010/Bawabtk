namespace CleanArchitecture.Core.Interfaces
{
    public interface IExamSubmissionService<TRequest, TResponse>
    {
        ValueTask<TResponse> SubmitAsync(TRequest request);
    }
}
