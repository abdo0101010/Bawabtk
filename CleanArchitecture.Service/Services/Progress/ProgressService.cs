using System.Net;
using CleanArchitecture.Core.Entites.Progress;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using static CleanArchitecture.Core.Entites.Enums;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using CourseLessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using CourseModuleEntity = CleanArchitecture.Core.Entites.CourseModules.CourseModule;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using LessonProgressEntity = CleanArchitecture.Core.Entites.Progress.LessonProgress;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;

namespace CleanArchitecture.Service.Services.Progress
{
    /// <summary>
    /// Lesson progress: one row per student per lesson, written by the player and read by
    /// the course page. Only a student with an active enrollment can write his own rows.
    /// </summary>
    public class ProgressService(
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<CourseEntity> courseRepo,
        IRepository<CourseModuleEntity> moduleRepo,
        IRepository<CourseLessonEntity> lessonRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<LessonProgressEntity> progressRepo) : IProgressService
    {
        private const int MaxNotesLength = 2000;

        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<CourseModuleEntity> _moduleRepo = moduleRepo;
        private readonly IRepository<CourseLessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<LessonProgressEntity> _progressRepo = progressRepo;

        public async Task<LessonProgressResult> SaveAsync(Guid studentProfileGuid, Guid lessonGuid, LessonProgressUpdate request)
        {
            if (request == null)
                throw new ResultException("cannot send an empty request", (int)HttpStatusCode.BadRequest);

            var (student, lesson) = await ReadStudentAndLessonAsync(studentProfileGuid, lessonGuid);

            var progress = await _progressRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Progress.Specification.ReadByStudentAndLessonSpecification(student.Id, lesson.Id));

            var now = DateTimeOffset.Now;
            var createdBy = student.User?._UserId ?? studentProfileGuid;

            if (progress == null)
            {
                progress = new LessonProgressEntity(student.Id, lesson.Id, createdBy);
                progress = await _progressRepo.AddAsync(progress);
            }

            var wasCompleted = progress.IsCompleted;

            progress.LastPositionSeconds = Math.Max(0, request.LastPositionSeconds);
            progress.Notes = Trim(request.Notes);
            progress.IsCompleted = request.IsCompleted;

            // The completion date is stamped once, and cleared if the student un-marks the lesson.
            if (request.IsCompleted && !wasCompleted)
                progress.CompletedAt = now;
            else if (!request.IsCompleted)
                progress.CompletedAt = null;

            progress.ModifiedOn = now;
            progress.ModifiedBy = createdBy;

            await _progressRepo.UpdateAsync(progress);

            return Map(progress, lesson._LessonId);
        }

        public async Task<LessonProgressResult> ReadLessonAsync(Guid studentProfileGuid, Guid lessonGuid)
        {
            var (student, lesson) = await ReadStudentAndLessonAsync(studentProfileGuid, lessonGuid);

            var progress = await _progressRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Progress.Specification.ReadByStudentAndLessonSpecification(student.Id, lesson.Id));

            // A lesson the student has not opened yet is reported as not started, not as an error.
            if (progress == null)
            {
                return new LessonProgressResult
                {
                    LessonId = lesson._LessonId,
                    IsCompleted = false,
                    LastPositionSeconds = 0
                };
            }

            return Map(progress, lesson._LessonId);
        }

        public async Task<CourseProgressResult> ReadCourseAsync(Guid studentProfileGuid, Guid courseGuid)
        {
            var student = await ReadStudentAsync(studentProfileGuid);
            var course = await ReadCourseAsync(courseGuid);

            await EnsureEnrolledAsync(student.Id, course.Id);

            var modules = await _moduleRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdWithLessonsSpecification(course.Id));

            var lessons = modules
                .SelectMany(m => m.Lessons.Select(l => new { Module = m, Lesson = l }))
                .OrderBy(x => x.Module.SortOrder)
                .ThenBy(x => x.Lesson.SortOrder)
                .ToList();

            var lessonIds = lessons.Select(x => x.Lesson.Id).ToArray();

            var progressRows = lessonIds.Length == 0
                ? new List<LessonProgressEntity>()
                : await _progressRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Progress.Specification.ReadByStudentIdSpecification(student.Id));

            var progressByLesson = progressRows
                .Where(p => lessonIds.Contains(p.LessonId))
                .ToDictionary(p => p.LessonId);

            var result = new CourseProgressResult
            {
                CourseId = course._CourseId,
                CourseTitle = course.Title,
                TotalLessons = lessons.Count
            };

            foreach (var item in lessons)
            {
                progressByLesson.TryGetValue(item.Lesson.Id, out var progress);

                result.Lessons.Add(new CourseLessonProgressItem
                {
                    LessonId = item.Lesson._LessonId,
                    ModuleId = item.Module._ModuleId,
                    ModuleTitle = item.Module.Title,
                    Title = item.Lesson.Title,
                    DurationInMinutes = item.Lesson.DurationInMinutes,
                    SortOrder = item.Lesson.SortOrder,
                    IsFreePreview = item.Lesson.IsFreePreview,
                    IsCompleted = progress?.IsCompleted ?? false,
                    LastPositionSeconds = progress?.LastPositionSeconds ?? 0,
                    CompletedAt = progress?.CompletedAt
                });
            }

            result.CompletedLessons = result.Lessons.Count(l => l.IsCompleted);
            result.Percent = Percent(result.CompletedLessons, result.TotalLessons);

            return result;
        }

        public async Task<List<StudentCourseProgressResult>> ReadCourseStudentsAsync(Guid courseGuid)
        {
            var course = await ReadCourseAsync(courseGuid);

            var modules = await _moduleRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdWithLessonsSpecification(course.Id));

            var lessonIds = modules
                .SelectMany(m => m.Lessons)
                .Select(l => l.Id)
                .ToArray();

            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveCourseWithStudentsSpecification(course.Id));

            var progressRows = lessonIds.Length == 0
                ? new List<LessonProgressEntity>()
                : await _progressRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Progress.Specification.ReadByLessonIdsSpecification(lessonIds));

            var progressByStudent = progressRows
                .Where(p => lessonIds.Contains(p.LessonId))
                .GroupBy(p => p.StudentId)
                .ToDictionary(g => g.Key, g => g.ToList());

            return enrollments.Select(enrollment =>
            {
                progressByStudent.TryGetValue(enrollment.StudentId, out var rows);

                var completed = rows?.Count(p => p.IsCompleted) ?? 0;

                return new StudentCourseProgressResult
                {
                    StudentId = enrollment.Student?._StudentProfileId ?? Guid.Empty,
                    StudentName = enrollment.Student?.User?.FullName ?? string.Empty,
                    PhoneNumber = enrollment.Student?.User?.PhoneNumber,
                    TotalLessons = lessonIds.Length,
                    CompletedLessons = completed,
                    Percent = Percent(completed, lessonIds.Length),
                    LastActivityAt = rows?.OrderByDescending(p => p.ModifiedOn).FirstOrDefault()?.ModifiedOn
                };
            })
            .OrderByDescending(s => s.Percent)
            .ThenBy(s => s.StudentName)
            .ToList();
        }

        private async Task<(StudentProfileEntity Student, CourseLessonEntity Lesson)> ReadStudentAndLessonAsync(Guid studentProfileGuid, Guid lessonGuid)
        {
            if (studentProfileGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            if (lessonGuid == Guid.Empty)
                throw new ResultException("lesson id is required", (int)HttpStatusCode.BadRequest);

            var student = await ReadStudentAsync(studentProfileGuid);

            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdWithCourseSpecification(lessonGuid));

            if (lesson == null)
                throw new ResultException("the lesson is not found", (int)HttpStatusCode.NotFound);

            if (lesson.Module?.Course == null)
                throw new ResultException("the lesson is not attached to a course", (int)HttpStatusCode.BadRequest);

            await EnsureEnrolledAsync(student.Id, lesson.Module.Course.Id);

            return (student, lesson);
        }

        private async Task<StudentProfileEntity> ReadStudentAsync(Guid studentProfileGuid)
        {
            if (studentProfileGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            if (student == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            return student;
        }

        private async Task<CourseEntity> ReadCourseAsync(Guid courseGuid)
        {
            if (courseGuid == Guid.Empty)
                throw new ResultException("course id is required", (int)HttpStatusCode.BadRequest);

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByIdSpecification(courseGuid));

            if (course == null)
                throw new ResultException("the course is not found", (int)HttpStatusCode.NotFound);

            return course;
        }

        private async Task EnsureEnrolledAsync(int studentId, int courseId)
        {
            var enrollment = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentAndCourseSpecification(studentId, courseId));

            if (enrollment == null)
                throw new ResultException("the student is not enrolled in this course", (int)HttpStatusCode.Forbidden);
        }

        private static LessonProgressResult Map(LessonProgressEntity progress, Guid lessonId)
        {
            return new LessonProgressResult
            {
                LessonId = lessonId,
                IsCompleted = progress.IsCompleted,
                LastPositionSeconds = progress.LastPositionSeconds,
                CompletedAt = progress.CompletedAt,
                Notes = progress.Notes,
                UpdatedAt = progress.ModifiedOn
            };
        }

        private static int Percent(int completed, int total)
        {
            return total <= 0 ? 0 : (int)Math.Round(completed * 100.0 / total);
        }

        private static string? Trim(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();

            return trimmed.Length <= MaxNotesLength ? trimmed : trimmed[..MaxNotesLength];
        }
    }
}
