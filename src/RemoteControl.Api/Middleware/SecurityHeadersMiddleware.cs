using System.Threading.Tasks;
using RemoteControl.Api.Routing;

namespace RemoteControl.Api.Middleware
{
    public sealed class SecurityHeadersMiddleware : IHttpMiddleware
    {
        public Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            var headers = context.Response.Headers;
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            headers["Cache-Control"] = "no-store";

            headers.Remove("Server");
            headers.Remove("X-Powered-By");

            return next(context);
        }
    }
}
