using Shared.Responses.Datatables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{
    public class FlashSaleVariantDataTableRequest : DataTableRequest
    {
        public int FlashSaleId { get; set; }

        public int ProductId { get; set; }
    }
}
