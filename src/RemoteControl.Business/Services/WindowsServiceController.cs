using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceProcess;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.Services
{
    public sealed class WindowsServiceController : IWindowsServiceController
    {
        private readonly IConfigurationProvider _config;

        public WindowsServiceController(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
        }

        public IEnumerable<ServiceStatus> ListAllowed()
        {
            foreach (string name in _config.Current.AllowedServiceNames)
            {
                ServiceStatus status;
                try
                {
                    status = Get(name);
                }
                catch (NotFoundException)
                {
                    continue;
                }
                yield return status;
            }
        }

        public ServiceStatus Get(string name)
        {
            EnsureAllowed(name);
            try
            {
                using (ServiceController sc = new ServiceController(name))
                {
                    sc.Refresh();
                    return ToStatus(sc);
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new NotFoundException("Service not found: " + name) { HelpLink = ex.Message };
            }
        }

        public ServiceStatus Execute(string name, ServiceAction action, int? timeoutSeconds)
        {
            EnsureAllowed(name);
            TimeSpan timeout = TimeSpan.FromSeconds(
                timeoutSeconds.HasValue && timeoutSeconds.Value > 0 ? timeoutSeconds.Value : 30);

            using (ServiceController sc = new ServiceController(name))
            {
                try
                {
                    switch (action)
                    {
                        case ServiceAction.Start:
                            if (sc.Status != ServiceControllerStatus.Running &&
                                sc.Status != ServiceControllerStatus.StartPending)
                            {
                                sc.Start();
                            }
                            sc.WaitForStatus(ServiceControllerStatus.Running, timeout);
                            break;

                        case ServiceAction.Stop:
                            if (sc.Status != ServiceControllerStatus.Stopped &&
                                sc.Status != ServiceControllerStatus.StopPending)
                            {
                                if (!sc.CanStop) throw new ForbiddenException("Service cannot be stopped.");
                                sc.Stop();
                            }
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
                            break;

                        case ServiceAction.Restart:
                            if (sc.Status != ServiceControllerStatus.Stopped)
                            {
                                if (!sc.CanStop) throw new ForbiddenException("Service cannot be stopped.");
                                sc.Stop();
                                sc.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
                            }
                            sc.Start();
                            sc.WaitForStatus(ServiceControllerStatus.Running, timeout);
                            break;

                        default:
                            throw new ValidationException("Unknown service action.");
                    }
                }
                catch (System.ServiceProcess.TimeoutException)
                {
                    throw new BusinessException(Common.ErrorCode.Timeout,
                        "Service did not reach the expected state within the allotted time.");
                }
                catch (InvalidOperationException ex)
                {
                    throw new NotFoundException("Service not found or access denied: " + name)
                        { HelpLink = ex.Message };
                }

                sc.Refresh();
                return ToStatus(sc);
            }
        }

        private void EnsureAllowed(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ValidationException("Service name is required.");
            }
            IList<string> allowed = _config.Current.AllowedServiceNames;
            if (allowed == null || !allowed.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ForbiddenException("Service is not in the allow-list.");
            }
        }

        private static ServiceStatus ToStatus(ServiceController sc)
        {
            return new ServiceStatus
            {
                Name = sc.ServiceName,
                DisplayName = sc.DisplayName,
                Status = sc.Status.ToString(),
                CanStop = sc.CanStop,
                CanPauseAndContinue = sc.CanPauseAndContinue
            };
        }
    }
}
