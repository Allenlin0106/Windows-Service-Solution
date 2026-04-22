using System.Collections.Generic;
using RemoteControl.Common.Dtos;

namespace RemoteControl.Business.Services
{
    public interface IWindowsServiceController
    {
        IEnumerable<ServiceStatus> ListAllowed();
        ServiceStatus Get(string name);
        ServiceStatus Execute(string name, ServiceAction action, int? timeoutSeconds);
    }
}
