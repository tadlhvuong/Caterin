using Shared.Data.Entities.Identity;
using Shared.Enums.Marketing;
using System.ComponentModel.DataAnnotations;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Data.Entities.Marketing
{
    public class CouponUsage
    {
        public int Id { get; set; }

        public int CouponId { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = null!;

        public int OrderId { get; set; }

        public decimal DiscountAmount { get; set; }

        public CouponUsageStatus Status { get; set; }

        public DateTime UsedAt { get; set; }

        public Coupon Coupon { get; set; } = null!;

        public AppUser User { get; set; } = null!;

        public OrderEntity Order { get; set; } = null!;
    }
}
