using Shared.Data.Entities.Identity;
using Shared.Enums.Marketing;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Data.Entities.Marketing
{
    public class PromotionUsage
    {
        public int Id { get; set; }

        public int PromotionId { get; set; }
        public string? UserId { get; set; } = null!;
        public int OrderId { get; set; }

        public decimal DiscountAmount { get; set; }

        public PromotionUsageStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? AppliedAt { get; set; }
        public DateTime? CancelledAt { get; set; }

        public Promotion Promotion { get; set; } = null!;
        public AppUser? User { get; set; } = null!;
        public OrderEntity Order { get; set; } = null!;
    }
}
