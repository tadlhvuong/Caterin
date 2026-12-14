using Shared.Data.Entities.Identity;
using Shared.Data.Entities.Marketing;
using Shared.Data.Entities.Payment;
using Shared.Data.Entities.Shipping;
using Shared.Enums;
using System.ComponentModel.DataAnnotations;
using PaymentEntity = Shared.Data.Entities.Payment.Payment;

namespace Shared.Data.Entities.Order
{
    public class Order
    {
        public int Id { get; set; }
        [MaxLength(450)]
        public string? UserId { get; set; } = null!;
        public int? CouponId { get; set; }
        public int? ShippingMethodId { get; set; }
        [Required]
        [MaxLength(50)]
        public string OrderCode { get; set; } = null!;

        [MaxLength(50)]
        public string? CouponCode { get; set; }
        [Required]
        public OrderStatus Status { get; set; }
        [Required]
        public PaymentStatus PaymentStatus { get; set; }
        public bool IsDeleted { get; set; } = false;
        [Required]
        public decimal SubTotal { get; set; }

        [Required]
        public decimal DiscountAmount { get; set; }

        [Required]
        public decimal ShippingAmount { get; set; }

        [Required]
        public decimal TotalAmount { get; set; }

        [MaxLength(1000)]
        public string? Note { get; set; }
        public decimal ShippingDiscount { get; set; }
        public decimal FinalShippingAmount { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; }

        [Required]
        public DateTime UpdatedAt { get; set; }

        public virtual AppUser? User { get; set; } = null!;

        public virtual OrderAddress Address { get; set; } = null!;

        public virtual ICollection<OrderItem> Items { get; set; } = new HashSet<OrderItem>();

        public virtual ICollection<OrderHistory> Histories { get; set; } = new HashSet<OrderHistory>();
        public virtual ShippingMethod? ShippingMethod { get; set; }
        public CouponUsage? CouponUsage { get; set; }
        public Coupon? Coupon { get; set; }
        public ICollection<PromotionUsage> PromotionUsages { get; set; } = [];
        public virtual ICollection<PaymentEntity> Payments { get; set; } = new List<PaymentEntity>();

        public virtual ICollection<PaymentHistory> PaymentHistories { get; set; } = new List<PaymentHistory>();
    }
}
