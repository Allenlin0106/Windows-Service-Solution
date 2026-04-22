using System;
using System.Collections.Generic;
using System.Configuration.Install;
using System.Reflection;
using System.ServiceProcess;

namespace RemoteControl.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            HashSet<string> flags = new HashSet<string>(args ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            if (flags.Contains("--install") || flags.Contains("-i"))
            {
                return RunInstaller(uninstall: false);
            }
            if (flags.Contains("--uninstall") || flags.Contains("-u"))
            {
                return RunInstaller(uninstall: true);
            }
            if (flags.Contains("--console") || flags.Contains("-c") || Environment.UserInteractive)
            {
                return RunConsole();
            }

            ServiceBase.Run(new ServiceBase[] { new RemoteControlService() });
            return 0;
        }

        private static int RunConsole()
        {
            RemoteControlService service = new RemoteControlService();
            try
            {
                service.StartCore();
                Console.WriteLine("RemoteControlService is running. Press Ctrl+C or Enter to stop...");
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; };
                Console.ReadLine();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Service failed to start: " + ex.Message);
                return 1;
            }
            finally
            {
                service.StopCore();
            }
            return 0;
        }

        private static int RunInstaller(bool uninstall)
        {
            string assembly = Assembly.GetExecutingAssembly().Location;
            try
            {
                if (uninstall)
                {
                    ManagedInstallerClass.InstallHelper(new[] { "/u", assembly });
                }
                else
                {
                    ManagedInstallerClass.InstallHelper(new[] { assembly });
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Installer failed: " + ex.Message);
                return 1;
            }
        }
    }
}
