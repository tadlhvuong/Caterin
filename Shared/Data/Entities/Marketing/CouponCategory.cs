using Shared.Data.Entities.Product;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Marketing
{
    public class CouponCategory
    {
        public int CouponId { get; set; }

        public int CategoryId { get; set; }

        public Coupon Coupon { get; set; } = null!;

        public ProductCategory Category { get; set; } = null!;
    }
}
