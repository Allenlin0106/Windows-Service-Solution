using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Common;
using RemoteControl.Common.Json;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.GitLab
{
    public sealed class GitLabClient : IGitLabClient, IDisposable
    {
        private readonly IConfigurationProvider _config;
        private readonly HttpClient _http;

        public GitLabClient(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;

            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;

            HttpClientHandler handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            _http = new HttpClient(handler, disposeHandler: true)
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteControlService/1.0");
        }

        public async Task<GitLabUser> GetCurrentUserAsync(string personalAccessToken, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(personalAccessToken)) return null;

            Uri uri = new Uri(_config.Current.GitLabBaseUrl + "/api/v4/user", UriKind.Absolute);

            using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                req.Headers.TryAddWithoutValidation(Constants.GitLabPrivateTokenHeader, personalAccessToken);

                using (HttpResponseMessage resp = await _http.SendAsync(req,
                           HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    if ((int)resp.StatusCode == 401 || (int)resp.StatusCode == 403)
                    {
                        return null;
                    }
                    if (!resp.IsSuccessStatusCode)
                    {
                        return null;
                    }

                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return JsonUtil.Deserialize<GitLabUser>(body);
                }
            }
        }

        public async Task<bool> IsGroupMemberAsync(string personalAccessToken, int groupId, int userId,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(personalAccessToken)) return false;
            if (groupId <= 0 || userId <= 0) return false;

            Uri uri = new Uri(_config.Current.GitLabBaseUrl +
                "/api/v4/groups/" + groupId + "/members/all/" + userId, UriKind.Absolute);

            using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                req.Headers.TryAddWithoutValidation(Constants.GitLabPrivateTokenHeader, personalAccessToken);

                using (HttpResponseMessage resp = await _http.SendAsync(req,
                           HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    return resp.IsSuccessStatusCode;
                }
            }
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }
}
