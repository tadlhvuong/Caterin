using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Cart
{
    public class GuestCartItemRequest
    {
        public int VariantId { get; set; }

        public int Quantity { get; set; }
    }
}
