using System.Collections.Generic;

namespace RemoteControl.DataAccess.Config
{
    public class RemoteControlSettings
    {
        public string GitLabBaseUrl { get; set; }
        public int? RequiredGroupId { get; set; }

        public string FileStorageRoot { get; set; }
        public long MaxUploadBytes { get; set; }
        public IList<string> AllowedFileExtensions { get; set; }

        public int PowerShellTimeoutSeconds { get; set; }
        public int PowerShellOutputLimitBytes { get; set; }

        public int HttpsPort { get; set; }
        public string CertificateThumbprint { get; set; }

        public IList<string> AllowedServiceNames { get; set; }

        public int RateLimitRequestsPerMinute { get; set; }
        public int AuthCacheSeconds { get; set; }

        public string AuditLogDirectory { get; set; }

        public RemoteControlSettings()
        {
            AllowedFileExtensions = new List<string>();
            AllowedServiceNames = new List<string>();
        }
    }
}
