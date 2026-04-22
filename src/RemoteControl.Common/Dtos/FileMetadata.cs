using System;

namespace RemoteControl.Common.Dtos
{
    public class FileMetadata
    {
        public string Name { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastWriteUtc { get; set; }
        public string Sha256 { get; set; }
    }
}
