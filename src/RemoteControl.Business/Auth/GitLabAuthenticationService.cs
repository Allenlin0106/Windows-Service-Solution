using System;
using System.Runtime.Caching;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Business.GitLab;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.Auth
{
    public sealed class GitLabAuthenticationService : IAuthenticationService, IDisposable
    {
        private readonly IGitLabClient _gitLab;
        private readonly IConfigurationProvider _config;
        private readonly MemoryCache _cache;

        public GitLabAuthenticationService(IGitLabClient gitLab, IConfigurationProvider config)
        {
            if (gitLab == null) throw new ArgumentNullException("gitLab");
            if (config == null) throw new ArgumentNullException("config");

            _gitLab = gitLab;
            _config = config;
            _cache = new MemoryCache("RemoteControl.Auth");
        }

        public async Task<AuthPrincipal> AuthenticateAsync(string apiKey, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(apiKey)) return null;

            string cacheKey = "pat:" + HashKey(apiKey);
            AuthPrincipal cached = _cache.Get(cacheKey) as AuthPrincipal;
            if (cached != null) return cached;

            GitLabUser user = await _gitLab.GetCurrentUserAsync(apiKey, ct).ConfigureAwait(false);
            if (user == null || user.Id <= 0) return null;
            if (!string.Equals(user.State, "active", StringComparison.OrdinalIgnoreCase)) return null;

            int? requiredGroup = _config.Current.RequiredGroupId;
            if (requiredGroup.HasValue && requiredGroup.Value > 0)
            {
                bool isMember = await _gitLab.IsGroupMemberAsync(apiKey,
                    requiredGroup.Value, user.Id, ct).ConfigureAwait(false);
                if (!isMember) return null;
            }

            AuthPrincipal principal = new AuthPrincipal
            {
                UserId = user.Id,
                UserName = user.Username,
                DisplayName = user.Name,
                AuthenticatedAtUtc = DateTime.UtcNow
            };

            int ttl = _config.Current.AuthCacheSeconds > 0
                ? _config.Current.AuthCacheSeconds
                : 300;

            _cache.Set(cacheKey, principal,
                DateTimeOffset.UtcNow.AddSeconds(ttl));

            return principal;
        }

        private static string HashKey(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                return Convert.ToBase64String(hash);
            }
        }

        public void Dispose()
        {
            _cache.Dispose();
        }
    }
}
