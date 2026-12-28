using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Bawabtk.Security
{
    /// <summary>
    /// Login is the one endpoint that has to work without a token. Its file is owned by the
    /// login patch, so instead of putting [AllowAnonymous] there, the exemption is applied
    /// here by route.
    /// </summary>
    public sealed class AnonymousLoginConvention : IControllerModelConvention
    {
        private static readonly string[] AnonymousRoutes =
        {
            "/User/Login",
            // The public catalogue is what a visitor sees before he has an account.
            "/Public/Courses",
            "/Public/Courses/{CourseId}",
            "/Public/Stats",
            "/Public/Courses/{CourseId}/Preview"
        };

        public void Apply(ControllerModel controller)
        {
            foreach (var action in controller.Actions)
            {
                var isAnonymous = action.Attributes
                    .OfType<IRouteTemplateProvider>()
                    .Any(route => route.Template != null &&
                                  AnonymousRoutes.Contains(route.Template, StringComparer.OrdinalIgnoreCase));

                if (isAnonymous)
                    action.Filters.Add(new AllowAnonymousFilter());
            }
        }
    }
}
