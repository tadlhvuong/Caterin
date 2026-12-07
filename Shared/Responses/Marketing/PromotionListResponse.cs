using Shared.Enums.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class PromotionListResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public PromotionType PromotionType { get; set; }

        public PromotionScope PromotionScope { get; set; }

        public decimal DiscountValue { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public int? UsageLimit { get; set; }

        public int UsedCount { get; set; }

        public bool IsPublished { get; set; }

        public int SortOrder { get; set; }

        public PromotionStatus Status { get; set; } 
    }
}
