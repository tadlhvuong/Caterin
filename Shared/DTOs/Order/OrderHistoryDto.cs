using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Order
{
    public sealed class OrderHistoryDto
    {
        public OrderStatus Status { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
