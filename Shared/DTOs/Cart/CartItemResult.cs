using Shared.Enums.Cart;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Cart
{
    public class CartItemResult
    {
        public int VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductSlug { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public string? Sku { get; set; }

        public decimal Price { get; set; }

        public decimal? CompareAtPrice { get; set; }

        public int Quantity { get; set; }

        public int StockQuantity { get; set; }

        public bool IsAvailable { get; set; }

        public CartItemUnavailableReason? UnavailableReason { get; set; }
    }
}
