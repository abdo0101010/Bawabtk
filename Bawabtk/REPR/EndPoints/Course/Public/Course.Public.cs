using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Courses.Results;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Course.Public
{
    /// <summary>
    /// The catalogue a visitor sees before signing in. Published courses only, no student data:
    /// it is what the homepage shows instead of an empty page.
    /// </summary>
    [AllowAnonymous]
    public class PublicCourses(IPublicCatalogService catalog) : EndpointsAsync.WithRequest<PublicCourseRequest>.WithActionResult<List<PublicCourseResponse>>
    {
        private readonly IPublicCatalogService _catalog = catalog;

        [HttpGet(Route.PublicRoutes.Courses)]
        public override async Task<ActionResult<List<PublicCourseResponse>>> HandleAsync(PublicCourseRequest request, CancellationToken cancellationToken = default)
        {
            var courses = await _catalog.ReadCoursesAsync(request.GradeLevel, cancellationToken);

            return Ok(courses.Select(Map).ToList());
        }

        internal static PublicCourseResponse Map(PublicCourseSummary course) => new()
        {
            CourseId = course.CourseId,
            Title = course.Title,
            Description = course.Description,
            ThumbnailUrl = course.ThumbnailUrl,
            CourseType = course.CourseType,
            Price = course.Price,
            GradeLevel = course.GradeLevel,
            LessonCount = course.LessonCount,
            InstructorName = course.InstructorName,
            InstructorPhotoUrl = course.InstructorPhotoUrl
        };
    }

    [AllowAnonymous]
    /// <summary>
    /// One course as a visitor sees it: the card fields plus the module and lesson structure.
    /// Titles, order, duration and the preview flag only - never a video, a PDF or an attachment.
    /// </summary>
    public class PublicCourse(IPublicCatalogService catalog) : EndpointsAsync.WithRequest<PublicCourseByIdRequest>.WithActionResult<PublicCourseDetailResponse>
    {
        private readonly IPublicCatalogService _catalog = catalog;

        [HttpGet(Route.PublicRoutes.CourseById)]
        public override async Task<ActionResult<PublicCourseDetailResponse>> HandleAsync(PublicCourseByIdRequest request, CancellationToken cancellationToken = default)
        {
            if (request.CourseId == Guid.Empty)
                throw new ResultException("الكورس مش موجود", (int)HttpStatusCode.NotFound);

            var detail = await _catalog.ReadCourseDetailAsync(request.CourseId, cancellationToken);

            if (detail == null)
                throw new ResultException("الكورس مش موجود", (int)HttpStatusCode.NotFound);

            var card = PublicCourses.Map(detail.Course);

            return Ok(new PublicCourseDetailResponse
            {
                CourseId = card.CourseId,
                Title = card.Title,
                Description = card.Description,
                ThumbnailUrl = card.ThumbnailUrl,
                CourseType = card.CourseType,
                Price = card.Price,
                GradeLevel = card.GradeLevel,
                LessonCount = card.LessonCount,
                InstructorName = card.InstructorName,
                InstructorPhotoUrl = card.InstructorPhotoUrl,
                Modules = detail.Modules?.Select(module => new PublicModuleResponse
                {
                    Title = module.Title,
                    Order = module.Order,
                    Lessons = module.Lessons.Select(MapLesson).ToList()
                }).ToList(),
                Lessons = detail.Lessons?.Select(MapLesson).ToList()
            });
        }

        private static PublicLessonResponse MapLesson(PublicLesson lesson) => new()
        {
            Title = lesson.Title,
            Order = lesson.Order,
            DurationMinutes = lesson.DurationMinutes,
            DurationSeconds = lesson.DurationSeconds,
            IsFreePreview = lesson.IsFreePreview
        };
    }

    /// <summary>
    /// The numbers the homepage shows. Counted from the database on every call; a fresh install
    /// answers zeros, which is the truth, instead of the made-up figures the page used to print.
    /// </summary>
    [AllowAnonymous]
    public class PublicStatsEndpoint(IPublicCatalogService catalog) : EndpointsAsync.WithoutRequest.WithActionResult<PublicStats>
    {
        private readonly IPublicCatalogService _catalog = catalog;

        [HttpGet(Route.PublicRoutes.Stats)]
        public override async Task<ActionResult<PublicStats>> HandleAsync(CancellationToken cancellationToken = default)
        {
            return Ok(await _catalog.ReadStatsAsync(cancellationToken));
        }
    }

    public class PublicCourseRequest
    {
        /// <summary>Optional grade filter, written the way the course list writes it.</summary>
        [FromQuery(Name = "grade")]
        public string? GradeLevel { get; set; }
    }

    public class PublicCourseByIdRequest
    {
        [FromRoute]
        public Guid CourseId { get; set; }
    }

    /// <summary>The course page: the card fields, then either modules with their lessons or a flat lesson list.</summary>
    public class PublicCourseDetailResponse : PublicCourseResponse
    {
        /// <summary>Null when the course has no modules.</summary>
        public List<PublicModuleResponse>? Modules { get; set; }

        /// <summary>The flat list, used only when there are no modules to group the lessons under.</summary>
        public List<PublicLessonResponse>? Lessons { get; set; }
    }

    public class PublicModuleResponse
    {
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
        public List<PublicLessonResponse> Lessons { get; set; } = new();
    }

    /// <summary>A lesson as a visitor sees it: no URL, no file name, nothing that reaches the material.</summary>
    public class PublicLessonResponse
    {
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
        public int DurationMinutes { get; set; }
        public int DurationSeconds { get; set; }
        public bool IsFreePreview { get; set; }
    }

    public class PublicCourseResponse
    {
        public Guid CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string CourseType { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string GradeLevel { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public string InstructorName { get; set; } = string.Empty;

        /// <summary>The teacher's photo URL, or null so the card keeps its placeholder.</summary>
        public string? InstructorPhotoUrl { get; set; }
    }
}
