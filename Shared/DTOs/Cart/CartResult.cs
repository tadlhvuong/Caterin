using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Cart
{
    public class CartResult
    {
        public List<CartItemResult> Items { get; set; } = [];

        public int TotalQuantity { get; set; }

        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal Total { get; set; }
    }
}
