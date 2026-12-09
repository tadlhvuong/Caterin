using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class FlashSaleVariantDataTableItemResponse
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public decimal OriginalPrice { get; set; }

        public string? ImageUrl { get; set; }
        public int StockQuantity { get; set; }
    }
}
