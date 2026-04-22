using System.Threading.Tasks;
using RemoteControl.Api.Routing;

namespace RemoteControl.Api.Middleware
{
    public delegate Task RequestDelegate(HttpRequestContext context);

    public interface IHttpMiddleware
    {
        Task InvokeAsync(HttpRequestContext context, RequestDelegate next);
    }
}
