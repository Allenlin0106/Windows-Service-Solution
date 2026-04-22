using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Api.Validation;
using RemoteControl.Business.Services;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;

namespace RemoteControl.Api.Controllers
{
    public sealed class ServicesController
    {
        private readonly IWindowsServiceController _svc;

        public ServicesController(IWindowsServiceController svc)
        {
            if (svc == null) throw new ArgumentNullException("svc");
            _svc = svc;
        }

        [Route("GET", "/api/v1/services")]
        public Task List(HttpRequestContext context)
        {
            RequireAuth(context);
            return WriteJsonAsync(context, 200,
                ApiResponse<IEnumerable<ServiceStatus>>.Ok(_svc.ListAllowed()));
        }

        [Route("GET", "/api/v1/services/{name}")]
        public Task Get(HttpRequestContext context)
        {
            RequireAuth(context);
            string name = context.RouteValues["name"];
            return WriteJsonAsync(context, 200, ApiResponse<ServiceStatus>.Ok(_svc.Get(name)));
        }

        [Route("POST", "/api/v1/services/{name}/action")]
        public async Task Action(HttpRequestContext context)
        {
            RequireAuth(context);
            string name = context.RouteValues["name"];

            ServiceActionRequest request;
            using (StreamReader reader = new StreamReader(context.RequestBody, Encoding.UTF8))
            {
                string body = await reader.ReadToEndAsync().ConfigureAwait(false);
                request = JsonUtil.Deserialize<ServiceActionRequest>(body);
            }

            ModelValidator.Validate(request);
            ServiceStatus status = _svc.Execute(name, request.Action, request.TimeoutSeconds);
            await WriteJsonAsync(context, 200, ApiResponse<ServiceStatus>.Ok(status)).ConfigureAwait(false);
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
