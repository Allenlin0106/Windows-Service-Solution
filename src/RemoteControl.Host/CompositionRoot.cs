using System.Collections.Generic;
using RemoteControl.Api;
using RemoteControl.Api.Controllers;
using RemoteControl.Api.Middleware;
using RemoteControl.Api.Routing;
using RemoteControl.Business.Auth;
using RemoteControl.Business.Files;
using RemoteControl.Business.GitLab;
using RemoteControl.Business.PowerShell;
using RemoteControl.Business.Self;
using RemoteControl.Business.Services;
using RemoteControl.Common.DI;
using RemoteControl.DataAccess;
using RemoteControl.DataAccess.Config;
using RemoteControl.DataAccess.Logging;

namespace RemoteControl.Host
{
    internal static class CompositionRoot
    {
        public static ServiceContainer BuildContainer()
        {
            ServiceContainer container = new ServiceContainer();

            container.Register<IConfigurationProvider, AppConfigProvider>(Lifetime.Singleton);
            container.Register<IAuditLogRepository, FileAuditLogRepository>(Lifetime.Singleton);
            container.Register<IFileStorage, LocalFileStorage>(Lifetime.Singleton);

            container.Register<IGitLabClient, GitLabClient>(Lifetime.Singleton);
            container.Register<IAuthenticationService, GitLabAuthenticationService>(Lifetime.Singleton);
            container.Register<IPowerShellExecutor, PowerShellExecutor>(Lifetime.Singleton);
            container.Register<IFileService, FileService>(Lifetime.Singleton);
            container.Register<IWindowsServiceController, WindowsServiceController>(Lifetime.Singleton);
            container.Register<ISelfControlService, SelfControlService>(Lifetime.Singleton);

            container.Register<HealthController, HealthController>(Lifetime.Transient);
            container.Register<CommandController, CommandController>(Lifetime.Transient);
            container.Register<FilesController, FilesController>(Lifetime.Transient);
            container.Register<ServicesController, ServicesController>(Lifetime.Transient);
            container.Register<SelfController, SelfController>(Lifetime.Transient);

            return container;
        }

        public static Router BuildRouter()
        {
            Router router = new Router();
            router.RegisterController<HealthController>();
            router.RegisterController<CommandController>();
            router.RegisterController<FilesController>();
            router.RegisterController<ServicesController>();
            router.RegisterController<SelfController>();
            return router;
        }

        public static IEnumerable<IHttpMiddleware> BuildPipeline(ServiceContainer container)
        {
            return new IHttpMiddleware[]
            {
                new SecurityHeadersMiddleware(),
                new GlobalExceptionMiddleware(),
                new CorrelationIdMiddleware(),
                new AuditLogMiddleware(container.Resolve<IAuditLogRepository>()),
                new RequestSizeLimitMiddleware(container.Resolve<IConfigurationProvider>()),
                new RateLimitingMiddleware(container.Resolve<IConfigurationProvider>()),
                new ApiKeyAuthenticationMiddleware(container.Resolve<IAuthenticationService>())
            };
        }
    }
}
