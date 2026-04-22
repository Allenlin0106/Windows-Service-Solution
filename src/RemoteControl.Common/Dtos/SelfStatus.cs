using System;

namespace RemoteControl.Common.Dtos
{
    public class SelfStatus
    {
        public string Version { get; set; }
        public DateTime StartedUtc { get; set; }
        public TimeSpan Uptime { get; set; }
        public string MachineName { get; set; }
        public string ServiceAccount { get; set; }
    }
}
