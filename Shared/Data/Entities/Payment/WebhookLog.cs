using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Payment
{
    public class WebhookLog
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Provider { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? EventId { get; set; }

        [Required]
        [MaxLength(150)]
        public string EventType { get; set; } = string.Empty;

        [Required]
        public string Payload { get; set; } = string.Empty;

        public bool IsProcessed { get; set; }

        [MaxLength(1000)]
        public string? ErrorMessage { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }
    }
}
