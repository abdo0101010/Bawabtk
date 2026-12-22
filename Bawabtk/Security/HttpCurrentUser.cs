using CleanArchitecture.Core.Interfaces;
using System.Security.Claims;

namespace Bawabtk.Security
{
    public sealed class HttpCurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _accessor;

        public HttpCurrentUser(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public Guid Id
        {
            get
            {
                var value = Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(value, out var id) ? id : Guid.Empty;
            }
        }

        public string Role => Principal?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
    }
}
