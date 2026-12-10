using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Checkout
{
    public class CheckoutPricingItemRequest
    {
        public int ProductVariantId { get; set; }

        public int Quantity { get; set; }
    }
}
