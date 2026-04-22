using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Api.Middleware;
using RemoteControl.Api.Routing;
using RemoteControl.Common;
using RemoteControl.Common.DI;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;

namespace RemoteControl.Api
{
    public sealed class HttpServer : IDisposable
    {
        private readonly HttpListener _listener;
        private readonly Router _router;
        private readonly ServiceContainer _container;
        private readonly List<IHttpMiddleware> _pipeline;
        private readonly CancellationTokenSource _cts;
        private Task _acceptLoop;
        private int _disposed;

        public HttpServer(string urlPrefix, Router router, ServiceContainer container,
            IEnumerable<IHttpMiddleware> pipeline)
        {
            if (string.IsNullOrEmpty(urlPrefix)) throw new ArgumentNullException("urlPrefix");
            if (router == null) throw new ArgumentNullException("router");
            if (container == null) throw new ArgumentNullException("container");
            if (pipeline == null) throw new ArgumentNullException("pipeline");

            if (!HttpListener.IsSupported)
            {
                throw new PlatformNotSupportedException("HttpListener is not supported on this platform.");
            }

            _listener = new HttpListener();
            _listener.Prefixes.Add(urlPrefix);
            _router = router;
            _container = container;
            _pipeline = new List<IHttpMiddleware>(pipeline);
            _cts = new CancellationTokenSource();
        }

        public void Start()
        {
            _listener.Start();
            _acceptLoop = Task.Run(() => AcceptLoopAsync(_cts.Token));
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _listener.IsListening)
            {
                HttpListenerContext listenerCtx;
                try
                {
                    listenerCtx = await _listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (InvalidOperationException) { break; }

                _ = Task.Run(() => HandleAsync(listenerCtx), token);
            }
        }

        private async Task HandleAsync(HttpListenerContext listenerCtx)
        {
            HttpRequestContext context = new HttpRequestContext(listenerCtx.Request, listenerCtx.Response);
            try
            {
                RequestDelegate terminal = ctx => DispatchAsync(ctx);
                RequestDelegate composed = BuildPipeline(terminal);
                await composed(context).ConfigureAwait(false);
            }
            catch (Exception)
            {
                try
                {
                    if (!context.Response.SendChunked && context.Response.ContentLength64 == 0 &&
                        context.Response.OutputStream.CanWrite)
                    {
                        context.Response.StatusCode = 500;
                        byte[] body = Encoding.UTF8.GetBytes(JsonUtil.Serialize(
                            ApiResponse.Fail(ErrorCode.InternalError, "An internal error occurred.")));
                        await context.Response.OutputStream.WriteAsync(body, 0, body.Length)
                            .ConfigureAwait(false);
                    }
                }
                catch (Exception) { /* ignore */ }
            }
            finally
            {
                try { listenerCtx.Response.Close(); }
                catch (Exception) { /* ignore */ }
            }
        }

        private RequestDelegate BuildPipeline(RequestDelegate terminal)
        {
            RequestDelegate next = terminal;
            for (int i = _pipeline.Count - 1; i >= 0; i--)
            {
                IHttpMiddleware mw = _pipeline[i];
                RequestDelegate captured = next;
                next = ctx => mw.InvokeAsync(ctx, captured);
            }
            return next;
        }

        private async Task DispatchAsync(HttpRequestContext context)
        {
            string path = context.Request.Url != null ? context.Request.Url.AbsolutePath : "/";
            Router.RouteMatch match = _router.Match(context.Request.HttpMethod, path);
            if (match == null)
            {
                throw new NotFoundException("No route matched the request.");
            }

            if (!match.Entry.AllowAnonymous && context.Principal == null)
            {
                throw new UnauthorizedException("Authentication required.");
            }

            await _router.InvokeAsync(match, context, _container).ConfigureAwait(false);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

            try { _cts.Cancel(); } catch (Exception) { /* ignore */ }
            try { _listener.Stop(); } catch (Exception) { /* ignore */ }

            try
            {
                if (_acceptLoop != null) _acceptLoop.Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception) { /* ignore */ }

            try { _listener.Close(); } catch (Exception) { /* ignore */ }
            _cts.Dispose();
        }
    }
}
