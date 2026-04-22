using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Api.Validation;
using RemoteControl.Business.PowerShell;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;

namespace RemoteControl.Api.Controllers
{
    public sealed class CommandController
    {
        private readonly IPowerShellExecutor _executor;

        public CommandController(IPowerShellExecutor executor)
        {
            if (executor == null) throw new ArgumentNullException("executor");
            _executor = executor;
        }

        [Route("POST", "/api/v1/command/execute")]
        public async Task Execute(HttpRequestContext context)
        {
            if (context.Principal == null)
            {
                throw new UnauthorizedException("Authentication required.");
            }

            ExecuteCommandRequest request = await ReadJsonAsync<ExecuteCommandRequest>(context)
                .ConfigureAwait(false);
            ModelValidator.Validate(request);

            using (CancellationTokenSource cts = new CancellationTokenSource(
                       TimeSpan.FromSeconds((request.TimeoutSeconds ?? 30) + 15)))
            {
                ExecuteCommandResult result = await _executor.ExecuteAsync(request, cts.Token)
                    .ConfigureAwait(false);
                await WriteJsonAsync(context, 200, ApiResponse<ExecuteCommandResult>.Ok(result))
                    .ConfigureAwait(false);
            }
        }

        private static async Task<T> ReadJsonAsync<T>(HttpRequestContext context) where T : class
        {
            using (StreamReader reader = new StreamReader(context.RequestBody, Encoding.UTF8))
            {
                string body = await reader.ReadToEndAsync().ConfigureAwait(false);
                return JsonUtil.Deserialize<T>(body);
            }
        }

        private static async Task WriteJsonAsync<T>(HttpRequestContext context, int status,
            ApiResponse<T> payload)
        {
            payload.CorrelationId = context.CorrelationId;
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtil.Serialize(payload));

            using (Stream output = context.Response.OutputStream)
            {
                await output.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
            }
        }
    }
}
