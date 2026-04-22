using System.Threading;
using System.Threading.Tasks;

namespace RemoteControl.Business.Auth
{
    public interface IAuthenticationService
    {
        Task<AuthPrincipal> AuthenticateAsync(string apiKey, CancellationToken ct);
    }
}
