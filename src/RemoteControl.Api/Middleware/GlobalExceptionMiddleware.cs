using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Common;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;

namespace RemoteControl.Api.Middleware
{
    public sealed class GlobalExceptionMiddleware : IHttpMiddleware
    {
        public async Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            try
            {
                await next(context).ConfigureAwait(false);
            }
            catch (ValidationException ex)
            {
                await WriteAsync(context, 400, ex.ErrorCode, ex.Message).ConfigureAwait(false);
            }
            catch (UnauthorizedException ex)
            {
                await WriteAsync(context, 401, ex.ErrorCode, ex.Message).ConfigureAwait(false);
            }
            catch (ForbiddenException ex)
            {
                await WriteAsync(context, 403, ex.ErrorCode, ex.Message).ConfigureAwait(false);
            }
            catch (NotFoundException ex)
            {
                await WriteAsync(context, 404, ex.ErrorCode, ex.Message).ConfigureAwait(false);
            }
            catch (BusinessException ex)
            {
                int status = ex.ErrorCode == ErrorCode.RateLimited ? 429
                    : ex.ErrorCode == ErrorCode.RequestTooLarge ? 413
                    : ex.ErrorCode == ErrorCode.Timeout ? 408
                    : 400;
                await WriteAsync(context, status, ex.ErrorCode, ex.Message).ConfigureAwait(false);
            }
            catch (FormatException)
            {
                await WriteAsync(context, 400, ErrorCode.ValidationFailed, "Invalid JSON payload.")
                    .ConfigureAwait(false);
            }
            catch (Exception)
            {
                await WriteAsync(context, 500, ErrorCode.InternalError,
                    "An internal error occurred.").ConfigureAwait(false);
            }
        }

        private static async Task WriteAsync(HttpRequestContext context, int status, ErrorCode code,
            string message)
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";

            ApiResponse payload = ApiResponse.Fail(code, message);
            payload.CorrelationId = context.CorrelationId;

            byte[] body = Encoding.UTF8.GetBytes(JsonUtil.Serialize(payload));
            using (Stream output = context.Response.OutputStream)
            {
                await output.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
            }
        }
    }
}
