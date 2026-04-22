using System;
using System.Diagnostics;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.DataAccess;

namespace RemoteControl.Api.Middleware
{
    public sealed class AuditLogMiddleware : IHttpMiddleware
    {
        private readonly IAuditLogRepository _audit;

        public AuditLogMiddleware(IAuditLogRepository audit)
        {
            if (audit == null) throw new ArgumentNullException("audit");
            _audit = audit;
        }

        public async Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string outcome = "success";
            Exception caught = null;

            try
            {
                await next(context).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                caught = ex;
                outcome = "error";
                throw;
            }
            finally
            {
                sw.Stop();
                try
                {
                    _audit.Write(new AuditEntry
                    {
                        TimestampUtc = DateTime.UtcNow,
                        CorrelationId = context.CorrelationId,
                        RemoteAddress = context.RemoteAddress,
                        UserName = context.Principal != null ? context.Principal.UserName : null,
                        Method = context.Request.HttpMethod,
                        Path = context.Request.Url != null ? context.Request.Url.AbsolutePath : null,
                        StatusCode = context.Response.StatusCode,
                        ElapsedMilliseconds = sw.ElapsedMilliseconds,
                        Outcome = outcome,
                        Note = caught != null ? caught.GetType().Name : null
                    });
                }
                catch (Exception) { /* never fail request due to audit */ }
            }
        }
    }
}
