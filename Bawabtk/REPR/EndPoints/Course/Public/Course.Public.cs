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
            InstructorName = course.InstructorName
        };
    }

    [AllowAnonymous]
    public class PublicCourse(IPublicCatalogService catalog) : EndpointsAsync.WithRequest<PublicCourseByIdRequest>.WithActionResult<PublicCourseResponse>
    {
        private readonly IPublicCatalogService _catalog = catalog;

        [HttpGet(Route.PublicRoutes.CourseById)]
        public override async Task<ActionResult<PublicCourseResponse>> HandleAsync(PublicCourseByIdRequest request, CancellationToken cancellationToken = default)
        {
            if (request.CourseId == Guid.Empty)
                throw new ResultException("الكورس مش موجود", (int)HttpStatusCode.NotFound);

            var course = await _catalog.ReadCourseAsync(request.CourseId, cancellationToken);

            if (course == null)
                throw new ResultException("الكورس مش موجود", (int)HttpStatusCode.NotFound);

            return Ok(PublicCourses.Map(course));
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
    }
}
