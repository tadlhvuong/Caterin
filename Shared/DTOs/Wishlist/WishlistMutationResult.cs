using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Wishlist
{
    public class WishlistMutationResult
    {
        public int ProductId { get; set; }

        public bool IsWishlisted { get; set; }

        public int TotalItems { get; set; }
    }
}
