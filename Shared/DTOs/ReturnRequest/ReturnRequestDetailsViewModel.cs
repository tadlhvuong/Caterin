using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.ReturnRequest
{
    public class ReturnRequestDetailsViewModel
    {
        public int Id { get; set; }

        public string RequestCode { get; set; } = string.Empty;

        public string OrderCode { get; set; } = string.Empty;

        public string RequestType { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime RequestedAt { get; set; }

        public DateTime? ProcessedAt { get; set; }

        public string? AdminNote { get; set; }

        public int TotalItems => Items.Count;

        public decimal TotalAmount => Items.Sum(x =>
            x.UnitPrice * x.ReturnQuantity);

        public List<ReturnRequestDetailsItemViewModel> Items { get; set; } = [];
    }

    public class ReturnRequestDetailsItemViewModel
    {
        public int OrderItemId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }

        public int PurchasedQuantity { get; set; }

        public int ReturnQuantity { get; set; }

        public decimal TotalAmount => UnitPrice * ReturnQuantity;
    }
}
