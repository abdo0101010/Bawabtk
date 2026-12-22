using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Progress;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.ProgressImplemention;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// Lesson progress. A student reads and writes only his own rows: his id comes from the
    /// token, and he must hold an active enrollment on the lesson's course. The teacher reads
    /// the progress of the students on his own course.
    /// </summary>
    [ApiController]
    [Route("CourseLesson")]
    public class LessonProgressController : ControllerBase
    {
        private readonly IProgressService _progressService;

        public LessonProgressController(IProgressService progressService)
        {
            _progressService = progressService;
        }

        /// <summary>Saves where the student stopped in a lesson, and whether he finished it.</summary>
        [Authorize(Roles = "Student")]
        [HttpPut("{lessonId:guid}/Progress")]
        public async Task<IActionResult> Save(Guid lessonId, [FromBody] LessonProgressOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var guard = HttpContext.Guard();

            if (!await guard.StudentEnrolledInLessonAsync(lessonId))
                return Forbid();

            var result = await _progressService.SaveAsync(guard.CallerId, lessonId, new LessonProgressUpdate
            {
                IsCompleted = body.IsCompleted,
                LastPositionSeconds = body.LastPositionSeconds,
                Notes = body.Notes
            });

            return Ok(result);
        }

        /// <summary>The student's own progress on one lesson.</summary>
        [Authorize(Roles = "Student")]
        [HttpGet("{lessonId:guid}/Progress")]
        public async Task<IActionResult> Read(Guid lessonId, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!await guard.StudentEnrolledInLessonAsync(lessonId))
                return Forbid();

            return Ok(await _progressService.ReadLessonAsync(guard.CallerId, lessonId));
        }

        /// <summary>Every lesson of a course with the student's progress and the counters.</summary>
        [Authorize(Roles = "Student")]
        [HttpGet("/Course/{courseId:guid}/Progress")]
        public async Task<IActionResult> ReadCourse(Guid courseId, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!await guard.StudentEnrolledInCourseAsync(courseId))
                return Forbid();

            return Ok(await _progressService.ReadCourseAsync(guard.CallerId, courseId));
        }

        /// <summary>The progress of every enrolled student on the teacher's own course.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpGet("/Course/{courseId:guid}/Progress/Students")]
        public async Task<IActionResult> ReadCourseStudents(Guid courseId, CancellationToken cancellationToken = default)
        {
            if (!await HttpContext.Guard().TeacherOwnsCourseAsync(courseId))
                return Forbid();

            return Ok(await _progressService.ReadCourseStudentsAsync(courseId));
        }
    }
}
