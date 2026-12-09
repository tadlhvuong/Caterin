using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{
    public class FlashSaleItemUpdateRequest
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999",
        ParseLimitsInInvariantCulture = true)]
        public decimal SalePrice { get; set; }

        [Range(1, int.MaxValue)]
        public int QuantityLimit { get; set; }
        public bool IsActive { get; set; } = false;
    }
}
