namespace Bawabtk.Security
{
    /// <summary>
    /// The address the request came from, as far as the site can tell. Behind the host's proxy the
    /// connection address is the proxy, so the forwarded header is what identifies the visitor.
    /// The last entry is the one the nearest proxy wrote, so a value the client made up earlier in
    /// the header cannot choose which viewer the preview address belongs to.
    /// It is used to bind a preview address to its viewer, not as a security boundary.
    /// </summary>
    public static class ClientAddress
    {
        public static string Of(HttpContext context)
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();

            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var hops = forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (hops.Length > 0)
                {
                    var last = hops[^1].Trim();
                    if (last.Length > 0)
                        return last;
                }
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }
    }
}
