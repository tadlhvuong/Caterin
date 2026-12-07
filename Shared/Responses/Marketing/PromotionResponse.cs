using Shared.Enums.Marketing;
using Shared.Requests.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class PromotionResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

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

        public List<int> ProductIds { get; set; } = [];

        public List<int> CategoryIds { get; set; } = [];

        public List<PromotionRewardProductResponse> RewardProducts { get; set; } = [];
    }
}
