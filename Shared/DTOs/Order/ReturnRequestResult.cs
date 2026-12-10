using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Order
{
    public class ReturnRequestResult
    {
        public string RequestCode { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";
    }
}
