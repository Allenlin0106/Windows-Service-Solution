namespace RemoteControl.Common
{
    public static class Constants
    {
        public const string ApiKeyHeader = "X-Api-Key";
        public const string CorrelationIdHeader = "X-Correlation-Id";
        public const string UserAgentHeader = "User-Agent";

        public const string GitLabPrivateTokenHeader = "PRIVATE-TOKEN";

        public const int DefaultPowerShellTimeoutSeconds = 30;
        public const int DefaultPowerShellOutputLimitBytes = 1 * 1024 * 1024;

        public const int DefaultUploadLimitBytes = 50 * 1024 * 1024;
        public const int DefaultRequestLimitBytes = 64 * 1024 * 1024;

        public const int AuthCacheSeconds = 300;
    }
}
