using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Common.Dtos;

namespace RemoteControl.Business.PowerShell
{
    public interface IPowerShellExecutor
    {
        Task<ExecuteCommandResult> ExecuteAsync(ExecuteCommandRequest request, CancellationToken ct);
    }
}
