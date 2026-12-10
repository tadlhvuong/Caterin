using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Profile
{
    public class OrderListViewModel
    {
        public List<OrderListItemDto> Orders { get; set; } = [];

        public string? Search { get; set; }

        public OrderStatus? Status { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalRecords { get; set; }

        public int TotalPages =>
         PageSize > 0
             ? (int)Math.Ceiling((double)TotalRecords / PageSize)
             : 0;
    }
}
