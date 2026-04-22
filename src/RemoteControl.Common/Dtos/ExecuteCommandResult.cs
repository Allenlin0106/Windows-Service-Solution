namespace RemoteControl.Common.Dtos
{
    public class ExecuteCommandResult
    {
        public bool Completed { get; set; }
        public int ExitCode { get; set; }
        public string StandardOutput { get; set; }
        public string StandardError { get; set; }
        public long ElapsedMilliseconds { get; set; }
        public bool TruncatedOutput { get; set; }
    }
}
