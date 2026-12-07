using Shared.Data.Entities.Product;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Marketing
{
    public class PromotionCategory
    {
        public int PromotionId { get; set; }
        public int CategoryId { get; set; }

        public Promotion Promotion { get; set; } = null!;
        public ProductCategory Category { get; set; } = null!;
    }
}
