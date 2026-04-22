using System.ComponentModel.DataAnnotations;

namespace RemoteControl.Common.Dtos
{
    public enum ServiceAction
    {
        Start,
        Stop,
        Restart
    }

    public class ServiceActionRequest
    {
        [Required]
        public ServiceAction Action { get; set; }

        [Range(1, 300)]
        public int? TimeoutSeconds { get; set; }
    }
}
