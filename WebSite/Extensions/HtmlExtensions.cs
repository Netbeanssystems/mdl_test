using Ganss.Xss;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace WebSite.Extensions
{
    public static class HtmlExtensions
    {
        public static IHtmlContent SafeRaw(
            this IHtmlHelper html,
            string? value)
        {
            var sanitizer = html.ViewContext.HttpContext
                .RequestServices
                .GetRequiredService<IHtmlSanitizer>();

            var sanitized = sanitizer.Sanitize(value ?? string.Empty);

            return new HtmlString(sanitized);
        }
    }
}

