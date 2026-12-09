using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Marketing
{

    public class FlashSaleProduct
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public int ProductId { get; set; }

        // Giới hạn đặt hàng chung cho một khách,
        // tính tổng tất cả Variant của Product.
        public int? OrderLimit { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public FlashSale FlashSale { get; set; } = null!;

        public ProductEntity Product { get; set; } = null!;
    }

}
