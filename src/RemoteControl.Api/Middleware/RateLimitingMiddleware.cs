using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Common;
using RemoteControl.Common.Exceptions;
using RemoteControl.DataAccess;

namespace RemoteControl.Api.Middleware
{
    public sealed class RateLimitingMiddleware : IHttpMiddleware
    {
        private readonly IConfigurationProvider _config;
        private readonly ConcurrentDictionary<string, Bucket> _buckets = new ConcurrentDictionary<string, Bucket>();

        public RateLimitingMiddleware(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
        }

        public Task InvokeAsync(HttpRequestContext context, RequestDelegate next)
        {
            int limitPerMinute = _config.Current.RateLimitRequestsPerMinute;
            if (limitPerMinute <= 0) return next(context);

            string key = context.RemoteAddress ?? "unknown";
            Bucket bucket = _buckets.GetOrAdd(key, _ => new Bucket());

            lock (bucket)
            {
                DateTime now = DateTime.UtcNow;
                double elapsedSeconds = (now - bucket.WindowStartUtc).TotalSeconds;
                if (elapsedSeconds >= 60)
                {
                    bucket.WindowStartUtc = now;
                    bucket.Count = 0;
                }

                bucket.Count++;
                if (bucket.Count > limitPerMinute)
                {
                    throw new BusinessException(ErrorCode.RateLimited,
                        "Request rate limit exceeded.");
                }
            }

            if (_buckets.Count > 10000)
            {
                PruneExpired();
            }
            return next(context);
        }

        private void PruneExpired()
        {
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-5);
            foreach (var kv in _buckets)
            {
                if (kv.Value.WindowStartUtc < cutoff)
                {
                    Bucket removed;
                    _buckets.TryRemove(kv.Key, out removed);
                }
            }
        }

        private sealed class Bucket
        {
            public DateTime WindowStartUtc = DateTime.UtcNow;
            public int Count;
        }
    }
}
