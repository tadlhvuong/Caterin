using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Checkout
{
    public class CheckoutPricingRequest
    {
        public int? ShippingMethodId { get; set; }

        public string? ProvinceCode { get; set; }

        public string? CouponCode { get; set; }

        public List<CheckoutPricingItemRequest> Items { get; set; } = [];
    }
}
