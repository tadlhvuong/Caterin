using Shared.Requests.Checkout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Checkout
{
    public class CheckoutPricingResponse
    {
        public List<CheckoutPricingItemResponse> Items { get; set; } = [];

        public List<AppliedDiscountResponse> AppliedDiscounts { get; set; } = [];

        public List<string> Warnings { get; set; } = [];

        public bool CanCheckout { get; set; }

        public decimal Subtotal { get; set; }

        public decimal FlashSaleDiscount { get; set; }

        public decimal PromotionDiscount { get; set; }

        public decimal CouponDiscount { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal ShippingDiscount { get; set; }

        public decimal FinalShippingFee { get; set; }

        public decimal TotalDiscount { get; set; }

        public decimal FinalAmount { get; set; }

        public int? ShippingMethodId { get; set; }

        public string? ShippingMethodName { get; set; }

        public int? EstimatedMinDays { get; set; }

        public int? EstimatedMaxDays { get; set; }
        public decimal PromotionShippingDiscount { get; set; }
        public decimal GiftValue { get; set; }

        public string? ProvinceCode { get; set; }

        public string? CouponCode { get; set; }
        public long TotalWeightGram { get; set; }
    }
}
