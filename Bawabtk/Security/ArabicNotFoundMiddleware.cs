using System.Text;

namespace Bawabtk.Security
{
    /// <summary>
    /// A browser that lands on a path the API does not serve gets an Arabic page instead of the
    /// server's English "404 Not Found". API paths and file requests keep their normal answer:
    /// a wrong URL from the app must still be a JSON 404, not a page.
    /// </summary>
    public sealed class ArabicNotFoundMiddleware(RequestDelegate next)
    {
        private readonly RequestDelegate _next = next;

        // Every controller route starts with one of these; anything else is a page request.
        private static readonly string[] ApiPrefixes =
        {
            "/Course", "/CourseModule", "/CourseLesson", "/Student", "/Parent", "/User",
            "/Exam", "/ExamResult", "/Question", "/QuestionOption", "/Attendance",
            "/Payment", "/Center", "/LessonAttachment", "/LessonProgress", "/Notification",
            "/ProfilePhoto", "/Public", "/swagger", "/health"
        };

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            if (context.Response.StatusCode != 404 || context.Response.HasStarted)
                return;

            var path = context.Request.Path.Value ?? "/";

            if (IsApiPath(path) || LooksLikeAFile(path) || !WantsHtml(context))
                return;

            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "text/html; charset=utf-8";

            await context.Response.WriteAsync(Page, Encoding.UTF8);
        }

        private static bool IsApiPath(string path)
        {
            foreach (var prefix in ApiPrefixes)
            {
                if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool LooksLikeAFile(string path)
        {
            var lastSegment = path.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();

            return lastSegment != null && lastSegment.Contains('.');
        }

        private static bool WantsHtml(HttpContext context)
        {
            var accept = context.Request.Headers.Accept.ToString();

            return accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private const string Page = """
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>الصفحة مش موجودة - بوابتك</title>
<style>
  html, body { margin: 0; height: 100%; }
  body {
    display: flex; align-items: center; justify-content: center;
    font-family: "Segoe UI", Tahoma, Arial, sans-serif;
    background: #0f172a; color: #e2e8f0; text-align: center; padding: 24px;
  }
  .card { max-width: 520px; }
  .code { font-size: 72px; font-weight: 700; color: #38bdf8; line-height: 1; }
  h1 { font-size: 24px; margin: 16px 0 8px; }
  p { color: #94a3b8; line-height: 1.9; margin: 0 0 24px; }
  a {
    display: inline-block; padding: 12px 28px; border-radius: 10px;
    background: #38bdf8; color: #0f172a; text-decoration: none; font-weight: 700;
  }
</style>
</head>
<body>
  <div class="card">
    <div class="code">404</div>
    <h1>الصفحة اللي بتدور عليها مش موجودة</h1>
    <p>يمكن اللينك اتغير أو الصفحة اتشالت. ارجع للصفحة الرئيسية وابدأ من هناك.</p>
    <a href="/">الرجوع للصفحة الرئيسية</a>
  </div>
</body>
</html>
""";
    }
}
