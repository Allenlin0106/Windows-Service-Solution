using System;
using System.Reflection;
using RemoteControl.Common.Dtos;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.Self
{
    public sealed class SelfControlService : ISelfControlService
    {
        private readonly IConfigurationProvider _config;
        private readonly DateTime _startedUtc;
        private readonly string _version;

        public SelfControlService(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
            _startedUtc = DateTime.UtcNow;
            _version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

        public SelfStatus GetStatus()
        {
            return new SelfStatus
            {
                Version = _version,
                StartedUtc = _startedUtc,
                Uptime = DateTime.UtcNow - _startedUtc,
                MachineName = Environment.MachineName,
                ServiceAccount = Environment.UserDomainName + "\\" + Environment.UserName
            };
        }

        public void ReloadConfiguration()
        {
            _config.Reload();
        }
    }
}
