using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Checkout
{
    public class AppliedDiscountResponse
    {
        public string Type { get; set; } = string.Empty;

        public int? ReferenceId { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal DiscountAmount { get; set; }
    }
}
