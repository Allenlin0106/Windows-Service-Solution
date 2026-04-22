using System;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Common;

namespace RemoteControl.Api.Middleware
{
    public sealed class CorrelationIdMiddleware : IHttpMiddleware
    {
        public Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            string existing = context.Request.Headers[Constants.CorrelationIdHeader];
            string correlationId = string.IsNullOrWhiteSpace(existing)
                ? Guid.NewGuid().ToString("N")
                : Sanitize(existing);

            context.CorrelationId = correlationId;
            context.Response.Headers[Constants.CorrelationIdHeader] = correlationId;
            return next(context);
        }

        private static string Sanitize(string value)
        {
            if (value.Length > 64) value = value.Substring(0, 64);
            char[] chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                          (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok) chars[i] = '_';
            }
            return new string(chars);
        }
    }
}
