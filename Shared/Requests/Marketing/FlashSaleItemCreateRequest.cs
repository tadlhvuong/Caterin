using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{

    public class FlashSaleItemCreateRequest
    {
        [Required]
        public int EventId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999",
            ParseLimitsInInvariantCulture = true)]
        public decimal SalePrice { get; set; }

        [Range(1, int.MaxValue)]
        public int QuantityLimit { get; set; }

        [Range(1, int.MaxValue)]
        public int? OrderLimit { get; set; }
        public bool IsActive { get; set; } = false;
    }

}
