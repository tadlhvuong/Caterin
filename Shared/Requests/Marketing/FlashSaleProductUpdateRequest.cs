using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{

    public class FlashSaleProductUpdateRequest
    {
        [Required]
        public int EventId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue)]
        public int? OrderLimit { get; set; }
    }
}
