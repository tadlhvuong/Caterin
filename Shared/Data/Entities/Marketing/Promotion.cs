using Shared.Enums.Marketing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Marketing
{
    public class Promotion
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public PromotionType PromotionType { get; set; }

        public PromotionScope PromotionScope { get; set; }

        public decimal DiscountValue { get; set; }

        public decimal? MaximumDiscountAmount { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public decimal? MaximumShippingDiscount { get; set; }

        public int? BuyQuantity { get; set; }

        public int? GetQuantity { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public int? UsageLimit { get; set; }

        public int? UsageLimitPerUser { get; set; }

        public bool CanCombineWithCoupons { get; set; }

        public bool CanCombineWithOtherPromotions { get; set; }

        public bool IsPublished { get; set; }

        public int SortOrder { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public ICollection<PromotionProduct> PromotionProducts { get; set; } = [];

        public ICollection<PromotionCategory> PromotionCategories { get; set; } = [];

        public ICollection<PromotionRewardProduct> PromotionRewardProducts { get; set; } = [];

        public ICollection<PromotionUsage> PromotionUsages { get; set; } = [];
    }
}
