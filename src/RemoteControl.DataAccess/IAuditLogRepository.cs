using System;

namespace RemoteControl.DataAccess
{
    public interface IAuditLogRepository
    {
        void Write(AuditEntry entry);
    }

    public class AuditEntry
    {
        public DateTime TimestampUtc { get; set; }
        public string CorrelationId { get; set; }
        public string RemoteAddress { get; set; }
        public string UserName { get; set; }
        public string Method { get; set; }
        public string Path { get; set; }
        public int StatusCode { get; set; }
        public long ElapsedMilliseconds { get; set; }
        public string Action { get; set; }
        public string Outcome { get; set; }
        public string Note { get; set; }
    }
}
