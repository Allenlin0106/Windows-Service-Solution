using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RemoteControl.Common.DI;

namespace RemoteControl.Api.Routing
{
    public sealed class Router
    {
        private readonly List<RouteEntry> _routes = new List<RouteEntry>();

        public void RegisterController<TController>() where TController : class
        {
            Type type = typeof(TController);
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                RouteAttribute attribute = method.GetCustomAttribute<RouteAttribute>();
                if (attribute == null) continue;

                _routes.Add(new RouteEntry
                {
                    Method = attribute.Method,
                    Regex = TemplateToRegex(attribute.Template),
                    ParameterNames = ExtractParameterNames(attribute.Template),
                    ControllerType = type,
                    HandlerMethod = method,
                    AllowAnonymous = attribute.AllowAnonymous
                });
            }
        }

        public RouteMatch Match(string httpMethod, string path)
        {
            foreach (RouteEntry entry in _routes)
            {
                if (!string.Equals(entry.Method, httpMethod, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Match m = entry.Regex.Match(path);
                if (!m.Success) continue;

                Dictionary<string, string> values = new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);
                foreach (string name in entry.ParameterNames)
                {
                    Group g = m.Groups[name];
                    if (g.Success) values[name] = g.Value;
                }

                return new RouteMatch
                {
                    Entry = entry,
                    RouteValues = values
                };
            }
            return null;
        }

        public async Task InvokeAsync(RouteMatch match, HttpRequestContext context, ServiceContainer container)
        {
            object controller = container.Resolve(match.Entry.ControllerType);
            foreach (KeyValuePair<string, string> kv in match.RouteValues)
            {
                context.RouteValues[kv.Key] = kv.Value;
            }

            ParameterInfo[] parameters = match.Entry.HandlerMethod.GetParameters();
            object[] args = BindArguments(parameters, context);

            object result;
            try
            {
                result = match.Entry.HandlerMethod.Invoke(controller, args);
            }
            catch (TargetInvocationException tex) when (tex.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo
                    .Capture(tex.InnerException).Throw();
                throw;
            }

            Task task = result as Task;
            if (task != null) await task.ConfigureAwait(false);
        }

        private static object[] BindArguments(ParameterInfo[] parameters, HttpRequestContext context)
        {
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                ParameterInfo p = parameters[i];
                if (p.ParameterType == typeof(HttpRequestContext))
                {
                    args[i] = context;
                }
                else
                {
                    args[i] = p.HasDefaultValue ? p.DefaultValue : null;
                }
            }
            return args;
        }

        private static Regex TemplateToRegex(string template)
        {
            string escaped = "^" + Regex.Replace(template, @"\{([^}]+)\}", m =>
            {
                string name = m.Groups[1].Value;
                return "(?<" + name + ">[^/]+)";
            }) + "$";
            return new Regex(escaped, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        private static List<string> ExtractParameterNames(string template)
        {
            return Regex.Matches(template, @"\{([^}]+)\}")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToList();
        }

        public sealed class RouteEntry
        {
            public string Method { get; set; }
            public Regex Regex { get; set; }
            public List<string> ParameterNames { get; set; }
            public Type ControllerType { get; set; }
            public MethodInfo HandlerMethod { get; set; }
            public bool AllowAnonymous { get; set; }
        }

        public sealed class RouteMatch
        {
            public RouteEntry Entry { get; set; }
            public Dictionary<string, string> RouteValues { get; set; }
        }
    }
}
