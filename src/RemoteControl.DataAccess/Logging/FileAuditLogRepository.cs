using System;
using RemoteControl.Common.Json;

namespace RemoteControl.DataAccess.Logging
{
    public sealed class FileAuditLogRepository : IAuditLogRepository, IDisposable
    {
        private readonly FileLogger _logger;

        public FileAuditLogRepository(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _logger = new FileLogger(config.Current.AuditLogDirectory, "audit");
        }

        public void Write(AuditEntry entry)
        {
            if (entry == null) return;
            if (entry.TimestampUtc == default(DateTime))
            {
                entry.TimestampUtc = DateTime.UtcNow;
            }

            _logger.Enqueue(JsonUtil.Serialize(entry));
        }

        public void Dispose()
        {
            _logger.Dispose();
        }
    }
}
