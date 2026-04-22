using System;
using System.Diagnostics;
using System.Net;
using System.ServiceProcess;
using RemoteControl.Api;
using RemoteControl.Common.DI;
using RemoteControl.DataAccess;

namespace RemoteControl.Host
{
    public partial class RemoteControlService : ServiceBase
    {
        public const string Name = "RemoteControlService";

        private ServiceContainer _container;
        private HttpServer _server;

        public RemoteControlService()
        {
            ServiceName = Name;
            CanStop = true;
            CanShutdown = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        protected override void OnStart(string[] args)
        {
            try
            {
                StartCore();
            }
            catch (Exception ex)
            {
                this.EventLog.WriteEntry("Failed to start RemoteControlService: " + ex,
                    EventLogEntryType.Error);
                throw;
            }
        }

        public void StartCore()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;

            _container = CompositionRoot.BuildContainer();

            IConfigurationProvider config = _container.Resolve<IConfigurationProvider>();
            string prefix = "https://+:" + config.Current.HttpsPort + "/";

            var router = CompositionRoot.BuildRouter();
            var pipeline = CompositionRoot.BuildPipeline(_container);

            _server = new HttpServer(prefix, router, _container, pipeline);
            _server.Start();
        }

        protected override void OnStop()
        {
            StopCore();
        }

        public void StopCore()
        {
            try { if (_server != null) _server.Dispose(); }
            catch (Exception) { /* ignore on shutdown */ }
            try { if (_container != null) _container.Dispose(); }
            catch (Exception) { /* ignore on shutdown */ }
            _server = null;
            _container = null;
        }
    }
}
