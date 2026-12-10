using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Checkout
{
    public class CheckoutPricingItemResponse
    {
        public int ProductVariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public int AvailableStock { get; set; }

        public decimal OriginalPrice { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal? FlashSalePrice { get; set; }

        public decimal FlashSaleDiscount { get; set; }

        public decimal PromotionDiscount { get; set; }
        public bool IsGift { get; set; }
        public int? PromotionId { get; set; }
        public decimal CouponDiscount { get; set; }

        public decimal FinalAmount { get; set; }

        public bool IsAvailable { get; set; } = true;

        public List<string> Warnings { get; set; } = [];
        public int FlashSaleQuantity { get; set; }
        public int NormalPriceQuantity { get; set; }
        public int? FlashSaleId { get; set; }
        public decimal GiftValue { get; set; }
        public decimal NormalUnitPrice { get; set; }
    }
}
