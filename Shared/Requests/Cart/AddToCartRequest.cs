using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Cart
{
    public class AddToCartRequest
    {
        public int VariantId { get; set; }

        public int Quantity { get; set; } = 1;
    }
}
