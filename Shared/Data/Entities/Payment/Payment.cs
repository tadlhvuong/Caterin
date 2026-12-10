using Shared.Enums;
using System.ComponentModel.DataAnnotations;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Data.Entities.Payment
{
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int PaymentMethodId { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        public decimal Amount { get; set; }

        [MaxLength(150)]
        public string? TransactionCode { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public OrderEntity Order { get; set; } = null!;

        public PaymentMethod PaymentMethod { get; set; } = null!;

        public ICollection<PaymentTransaction> Transactions { get; set; }
            = new List<PaymentTransaction>();
    }
}
