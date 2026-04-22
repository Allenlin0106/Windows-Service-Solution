using System;

namespace RemoteControl.Api.Routing
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class RouteAttribute : Attribute
    {
        public string Method { get; private set; }
        public string Template { get; private set; }
        public bool AllowAnonymous { get; set; }

        public RouteAttribute(string method, string template)
        {
            if (string.IsNullOrWhiteSpace(method)) throw new ArgumentNullException("method");
            if (string.IsNullOrWhiteSpace(template)) throw new ArgumentNullException("template");
            Method = method.ToUpperInvariant();
            Template = template;
        }
    }
}
