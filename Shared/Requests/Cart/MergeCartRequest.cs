using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Cart
{
    public class MergeCartRequest
    {
        public Guid MergeId { get; set; }
        public List<GuestCartItemRequest> Items { get; set; } = [];
    }
}
