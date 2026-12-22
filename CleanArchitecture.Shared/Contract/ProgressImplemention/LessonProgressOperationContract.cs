namespace CleanArchitecture.Shared.Contract.ProgressImplemention
{
    public class LessonProgressOperationContract
    {
        public bool IsCompleted { get; set; }

        /// <summary>Where the player stopped, in seconds.</summary>
        public int LastPositionSeconds { get; set; }

        /// <summary>Optional note the student writes on the lesson.</summary>
        public string? Notes { get; set; }
    }
}
