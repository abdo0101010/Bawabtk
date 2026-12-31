using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace Bawabtk.Security
{
    /// <summary>
    /// Reads a JSON body by hand for the endpoints whose request model also carries a route value.
    /// Those models are bound from the URL only, so the body never reaches them and any field in it
    /// silently keeps its default. Returns null when there is no body or it cannot be read, so the
    /// caller can fall back to what the model did receive.
    /// </summary>
    public static class JsonBody
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static async Task<T?> ReadAsync<T>(HttpContext context) where T : class
        {
            var request = context.Request;

            if (request.ContentLength is null or 0)
                return null;

            try
            {
                if (!request.Body.CanSeek)
                    request.EnableBuffering();

                request.Body.Position = 0;

                return await JsonSerializer.DeserializeAsync<T>(request.Body, Options);
            }
            catch
            {
                return null;
            }
            finally
            {
                if (request.Body.CanSeek)
                    request.Body.Position = 0;
            }
        }
    }
}
