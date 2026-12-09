using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class FlashSaleDataTableItemResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public bool IsPublished { get; set; }

        public string Status { get; set; } = string.Empty;
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public int TotalItems { get; set; }

        public int TotalQuantity { get; set; }

        public int SoldQuantity { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
