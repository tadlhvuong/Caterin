using Shared.Responses.Wishlist;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Wishlist
{
    public class WishlistResult
    {
        public int TotalItems { get; set; }

        public List<WishlistItemResponse> Items { get; set; }
            = new();
    }
}
