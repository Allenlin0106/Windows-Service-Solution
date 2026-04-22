using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Threading;

namespace RemoteControl.DataAccess.Config
{
    public class AppConfigProvider : IConfigurationProvider
    {
        private const string SectionName = "remoteControl";

        private RemoteControlSettings _current;
        private readonly object _reloadLock = new object();

        public AppConfigProvider()
        {
            Reload();
        }

        public RemoteControlSettings Current
        {
            get { return Volatile.Read(ref _current); }
        }

        public void Reload()
        {
            lock (_reloadLock)
            {
                ConfigurationManager.RefreshSection(SectionName);
                RemoteControlSection section = ConfigurationManager.GetSection(SectionName) as RemoteControlSection;
                if (section == null)
                {
                    throw new ConfigurationErrorsException(
                        "Missing <" + SectionName + "> section in configuration.");
                }

                RemoteControlSettings settings = new RemoteControlSettings
                {
                    GitLabBaseUrl = NormalizeBaseUrl(section.GitLabBaseUrl),
                    RequiredGroupId = section.RequiredGroupId > 0 ? (int?)section.RequiredGroupId : null,
                    FileStorageRoot = ResolveFullPath(section.FileStorageRoot),
                    MaxUploadBytes = section.MaxUploadBytes,
                    AllowedFileExtensions = ParseList(section.AllowedFileExtensions)
                        .Select(NormalizeExtension).ToList(),
                    PowerShellTimeoutSeconds = section.PowerShellTimeoutSeconds,
                    PowerShellOutputLimitBytes = section.PowerShellOutputLimitBytes,
                    HttpsPort = section.HttpsPort,
                    CertificateThumbprint = (section.CertificateThumbprint ?? string.Empty)
                        .Replace(" ", string.Empty).ToUpperInvariant(),
                    AllowedServiceNames = ParseList(section.AllowedServiceNames),
                    RateLimitRequestsPerMinute = section.RateLimitRequestsPerMinute,
                    AuthCacheSeconds = section.AuthCacheSeconds,
                    AuditLogDirectory = ResolveFullPath(section.AuditLogDirectory)
                };

                Validate(settings);
                Volatile.Write(ref _current, settings);
            }
        }

        private static string NormalizeBaseUrl(string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new ConfigurationErrorsException("gitLabBaseUrl is required.");
            }
            return baseUrl.TrimEnd('/');
        }

        private static string ResolveFullPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ConfigurationErrorsException("Path cannot be empty.");
            }

            if (Path.IsPathRooted(path))
            {
                return Path.GetFullPath(path);
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.GetFullPath(Path.Combine(baseDir, path));
        }

        private static List<string> ParseList(string csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
            {
                return new List<string>();
            }

            return csv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();
        }

        private static string NormalizeExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return ext;
            string lower = ext.Trim().ToLowerInvariant();
            return lower.StartsWith(".", StringComparison.Ordinal) ? lower : "." + lower;
        }

        private static void Validate(RemoteControlSettings settings)
        {
            Uri parsed;
            if (!Uri.TryCreate(settings.GitLabBaseUrl, UriKind.Absolute, out parsed) ||
                (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp))
            {
                throw new ConfigurationErrorsException("gitLabBaseUrl must be a valid http(s) URL.");
            }

            if (settings.HttpsPort < 1 || settings.HttpsPort > 65535)
            {
                throw new ConfigurationErrorsException("httpsPort out of range.");
            }

            if (settings.MaxUploadBytes <= 0)
            {
                throw new ConfigurationErrorsException("maxUploadBytes must be positive.");
            }

            if (settings.PowerShellTimeoutSeconds <= 0 || settings.PowerShellTimeoutSeconds > 3600)
            {
                throw new ConfigurationErrorsException("powerShellTimeoutSeconds out of range.");
            }
        }
    }
}
