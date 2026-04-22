namespace RemoteControl.Common.Dtos
{
    public class ServiceStatus
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Status { get; set; }
        public bool CanStop { get; set; }
        public bool CanPauseAndContinue { get; set; }
    }
}
