using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{

    public class FlashSaleItemResponse
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public int ProductVariantId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public decimal OriginalPrice { get; set; }

        public decimal SalePrice { get; set; }

        public int QuantityLimit { get; set; }

        public int SoldQuantity { get; set; }

        public int ReservedQuantity { get; set; }

        public int AvailableQuantity { get; set; }

        public int? OrderLimit { get; set; }

        public bool IsActive { get; set; }

        public int StockQuantity { get; set; }
    }

}
