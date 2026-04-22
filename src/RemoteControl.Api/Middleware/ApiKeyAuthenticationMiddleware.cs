using System;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Business.Auth;
using RemoteControl.Common;
using RemoteControl.Common.Exceptions;

namespace RemoteControl.Api.Middleware
{
    public sealed class ApiKeyAuthenticationMiddleware : IHttpMiddleware
    {
        private readonly IAuthenticationService _auth;

        public ApiKeyAuthenticationMiddleware(IAuthenticationService auth)
        {
            if (auth == null) throw new ArgumentNullException("auth");
            _auth = auth;
        }

        public async Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            string apiKey = context.Request.Headers[Constants.ApiKeyHeader];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                {
                    AuthPrincipal principal = await _auth.AuthenticateAsync(apiKey, cts.Token)
                        .ConfigureAwait(false);
                    if (principal == null)
                    {
                        throw new UnauthorizedException("Invalid API key.");
                    }
                    context.Principal = principal;
                }
            }

            await next(context).ConfigureAwait(false);
        }
    }
}
