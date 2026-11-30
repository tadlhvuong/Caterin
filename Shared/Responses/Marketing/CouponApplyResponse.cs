using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public sealed class CouponApplyResponse
    {
        public int CouponId { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal SubTotal { get; set; }
        public decimal EligibleAmount { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal ShippingAmount { get; set; }
        public bool FreeShippingApplied { get; set; }
        public decimal TotalAmount { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
