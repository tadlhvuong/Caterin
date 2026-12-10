using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Order
{
    public class CreateReturnRequestRequest
    {
        public string OrderCode { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        public string RequestType { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public string? Description { get; set; }

        public List<CreateReturnRequestItem> Items { get; set; } = [];
    }

    public class CreateReturnRequestItem
    {
        public int OrderItemId { get; set; }

        public int ReturnQuantity { get; set; }
    }
}
