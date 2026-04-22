using System.IO;
using System.Text;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Common;
using RemoteControl.Common.Json;

namespace RemoteControl.Api.Controllers
{
    public sealed class HealthController
    {
        [Route("GET", "/api/v1/health", AllowAnonymous = true)]
        public async Task Get(HttpRequestContext context)
        {
            var payload = ApiResponse<object>.Ok(new { status = "ok" });
            payload.CorrelationId = context.CorrelationId;

            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json; charset=utf-8";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtil.Serialize(payload));

            using (Stream output = context.Response.OutputStream)
            {
                await output.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
            }
        }
    }
}
