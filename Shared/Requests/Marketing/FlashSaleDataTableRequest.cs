using Shared.Responses.Datatables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{
    public class FlashSaleDataTableRequest : DataTableRequest
    {
        public bool? HasProducts { get; set; }

        public string? Status { get; set; }
    }
}
