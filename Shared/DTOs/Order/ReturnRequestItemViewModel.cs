using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Order
{
    public class ReturnRequestItemViewModel
    {
        public int OrderItemId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public bool IsSelected { get; set; }

        public int PurchasedQuantity { get; set; }

        public int ReturnQuantity { get; set; }
    }
}
