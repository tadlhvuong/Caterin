using Shared.Enums.Marketing;
using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Marketing
{
    public class Coupon
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public CouponDiscountType DiscountType { get; set; }

        public decimal DiscountValue { get; set; }

        public decimal? MaximumDiscountAmount { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public decimal? MaximumShippingDiscount { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public int? UsageLimit { get; set; }

        public int? UsageLimitPerUser { get; set; }

        public bool CanCombineWithPromotions { get; set; }

        public bool IsPublished { get; set; }

        public bool IsFeatured { get; set; }

        public int SortOrder { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public ICollection<CouponProduct> CouponProducts { get; set; } = [];

        public ICollection<CouponCategory> CouponCategories { get; set; } = [];

        public ICollection<CouponUsage> CouponUsages { get; set; } = [];
    }
}
