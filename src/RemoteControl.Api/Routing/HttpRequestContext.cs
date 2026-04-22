using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using RemoteControl.Business.Auth;

namespace RemoteControl.Api.Routing
{
    public sealed class HttpRequestContext
    {
        public HttpListenerRequest Request { get; private set; }
        public HttpListenerResponse Response { get; private set; }
        public IDictionary<string, string> RouteValues { get; private set; }
        public IDictionary<string, object> Items { get; private set; }
        public string CorrelationId { get; set; }
        public AuthPrincipal Principal { get; set; }

        public HttpRequestContext(HttpListenerRequest request, HttpListenerResponse response)
        {
            if (request == null) throw new ArgumentNullException("request");
            if (response == null) throw new ArgumentNullException("response");
            Request = request;
            Response = response;
            RouteValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Items = new Dictionary<string, object>();
        }

        public string RemoteAddress
        {
            get
            {
                try
                {
                    return Request.RemoteEndPoint != null
                        ? Request.RemoteEndPoint.Address.ToString()
                        : null;
                }
                catch (ObjectDisposedException) { return null; }
            }
        }

        public Stream RequestBody
        {
            get { return Request.InputStream; }
        }
    }
}
