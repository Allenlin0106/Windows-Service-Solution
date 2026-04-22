using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace RemoteControl.Host
{
    [RunInstaller(true)]
    public class ProjectInstaller : Installer
    {
        public ProjectInstaller()
        {
            ServiceProcessInstaller processInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.NetworkService
            };

            ServiceInstaller serviceInstaller = new ServiceInstaller
            {
                ServiceName = RemoteControlService.Name,
                DisplayName = "Remote Control Service",
                Description = "Provides authenticated remote command, file and service control over HTTPS.",
                StartType = ServiceStartMode.Automatic,
                DelayedAutoStart = true
            };

            Installers.Add(processInstaller);
            Installers.Add(serviceInstaller);
        }
    }
}
