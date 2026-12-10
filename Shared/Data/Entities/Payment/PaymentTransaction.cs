using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Payment
{
    public class PaymentTransaction
    {
        public int Id { get; set; }

        public int PaymentId { get; set; }

        [Required]
        [MaxLength(150)]
        public string TransactionId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Gateway { get; set; } = string.Empty;

        public string? RawResponse { get; set; }

        public bool IsSuccess { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Payment Payment { get; set; } = null!;
    }
}
