using System.Threading;
using System.Threading.Tasks;

namespace RemoteControl.Business.GitLab
{
    public interface IGitLabClient
    {
        Task<GitLabUser> GetCurrentUserAsync(string personalAccessToken, CancellationToken ct);
        Task<bool> IsGroupMemberAsync(string personalAccessToken, int groupId, int userId, CancellationToken ct);
    }
}
