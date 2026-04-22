using System.Configuration;

namespace RemoteControl.DataAccess.Config
{
    public class RemoteControlSection : ConfigurationSection
    {
        [ConfigurationProperty("gitLabBaseUrl", IsRequired = true)]
        public string GitLabBaseUrl
        {
            get { return (string)this["gitLabBaseUrl"]; }
            set { this["gitLabBaseUrl"] = value; }
        }

        [ConfigurationProperty("requiredGroupId", IsRequired = false, DefaultValue = 0)]
        public int RequiredGroupId
        {
            get { return (int)this["requiredGroupId"]; }
            set { this["requiredGroupId"] = value; }
        }

        [ConfigurationProperty("fileStorageRoot", IsRequired = true)]
        public string FileStorageRoot
        {
            get { return (string)this["fileStorageRoot"]; }
            set { this["fileStorageRoot"] = value; }
        }

        [ConfigurationProperty("maxUploadBytes", IsRequired = false, DefaultValue = 52428800L)]
        public long MaxUploadBytes
        {
            get { return (long)this["maxUploadBytes"]; }
            set { this["maxUploadBytes"] = value; }
        }

        [ConfigurationProperty("allowedFileExtensions", IsRequired = false, DefaultValue = "")]
        public string AllowedFileExtensions
        {
            get { return (string)this["allowedFileExtensions"]; }
            set { this["allowedFileExtensions"] = value; }
        }

        [ConfigurationProperty("powerShellTimeoutSeconds", IsRequired = false, DefaultValue = 30)]
        public int PowerShellTimeoutSeconds
        {
            get { return (int)this["powerShellTimeoutSeconds"]; }
            set { this["powerShellTimeoutSeconds"] = value; }
        }

        [ConfigurationProperty("powerShellOutputLimitBytes", IsRequired = false, DefaultValue = 1048576)]
        public int PowerShellOutputLimitBytes
        {
            get { return (int)this["powerShellOutputLimitBytes"]; }
            set { this["powerShellOutputLimitBytes"] = value; }
        }

        [ConfigurationProperty("httpsPort", IsRequired = false, DefaultValue = 8443)]
        public int HttpsPort
        {
            get { return (int)this["httpsPort"]; }
            set { this["httpsPort"] = value; }
        }

        [ConfigurationProperty("certificateThumbprint", IsRequired = false, DefaultValue = "")]
        public string CertificateThumbprint
        {
            get { return (string)this["certificateThumbprint"]; }
            set { this["certificateThumbprint"] = value; }
        }

        [ConfigurationProperty("allowedServiceNames", IsRequired = false, DefaultValue = "")]
        public string AllowedServiceNames
        {
            get { return (string)this["allowedServiceNames"]; }
            set { this["allowedServiceNames"] = value; }
        }

        [ConfigurationProperty("rateLimitRequestsPerMinute", IsRequired = false, DefaultValue = 120)]
        public int RateLimitRequestsPerMinute
        {
            get { return (int)this["rateLimitRequestsPerMinute"]; }
            set { this["rateLimitRequestsPerMinute"] = value; }
        }

        [ConfigurationProperty("authCacheSeconds", IsRequired = false, DefaultValue = 300)]
        public int AuthCacheSeconds
        {
            get { return (int)this["authCacheSeconds"]; }
            set { this["authCacheSeconds"] = value; }
        }

        [ConfigurationProperty("auditLogDirectory", IsRequired = false, DefaultValue = "logs")]
        public string AuditLogDirectory
        {
            get { return (string)this["auditLogDirectory"]; }
            set { this["auditLogDirectory"] = value; }
        }
    }
}
