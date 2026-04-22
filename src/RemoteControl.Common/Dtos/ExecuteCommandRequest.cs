using System.ComponentModel.DataAnnotations;

namespace RemoteControl.Common.Dtos
{
    public class ExecuteCommandRequest
    {
        [Required]
        [StringLength(16 * 1024, MinimumLength = 1)]
        public string Script { get; set; }

        [Range(1, 600)]
        public int? TimeoutSeconds { get; set; }
    }
}
