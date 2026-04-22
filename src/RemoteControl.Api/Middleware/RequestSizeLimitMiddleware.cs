using System;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Common;
using RemoteControl.Common.Exceptions;
using RemoteControl.DataAccess;

namespace RemoteControl.Api.Middleware
{
    public sealed class RequestSizeLimitMiddleware : IHttpMiddleware
    {
        private readonly IConfigurationProvider _config;

        public RequestSizeLimitMiddleware(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
        }

        public Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            long length = context.Request.ContentLength64;
            long limit = Math.Max(_config.Current.MaxUploadBytes,
                Constants.DefaultRequestLimitBytes);

            if (length > limit)
            {
                throw new BusinessException(ErrorCode.RequestTooLarge,
                    "Request body exceeds configured limit.");
            }
            return next(context);
        }
    }
}
