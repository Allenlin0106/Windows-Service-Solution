using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Business.Self;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;

namespace RemoteControl.Api.Controllers
{
    public sealed class SelfController
    {
        private readonly ISelfControlService _self;

        public SelfController(ISelfControlService self)
        {
            if (self == null) throw new ArgumentNullException("self");
            _self = self;
        }

        [Route("GET", "/api/v1/self/status")]
        public Task Status(HttpRequestContext context)
        {
            RequireAuth(context);
            return WriteJsonAsync(context, 200, ApiResponse<SelfStatus>.Ok(_self.GetStatus()));
        }

        [Route("POST", "/api/v1/self/reload-config")]
        public Task Reload(HttpRequestContext context)
        {
            RequireAuth(context);
            _self.ReloadConfiguration();
            return WriteJsonAsync(context, 200, ApiResponse<object>.Ok(new { reloaded = true }));
        }

        private static void RequireAuth(HttpRequestContext context)
        {
            if (context.Principal == null)
            {
                throw new UnauthorizedException("Authentication required.");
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
