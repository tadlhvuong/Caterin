using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Marketing
{
    public class CouponProduct
    {
        public int CouponId { get; set; }

        public int ProductId { get; set; }

        public Coupon Coupon { get; set; } = null!;

        public ProductEntity Product { get; set; } = null!;
    }
}
