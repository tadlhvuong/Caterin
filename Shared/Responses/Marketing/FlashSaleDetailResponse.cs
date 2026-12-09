using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class FlashSaleDetailResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public bool IsPublished { get; set; }
        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }
        public string Status { get; set; } = string.Empty;

        public List<FlashSaleItemResponse> Items { get; set; }
            = new();
    }
}
