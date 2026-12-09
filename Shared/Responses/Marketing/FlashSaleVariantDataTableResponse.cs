using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class FlashSaleVariantDataTableResponse
    {
        public int Draw { get; set; }

        public int RecordsTotal { get; set; }

        public int RecordsFiltered { get; set; }

        public List<FlashSaleVariantDataTableItemResponse> Data { get; set; }
            = new();
    }
}
