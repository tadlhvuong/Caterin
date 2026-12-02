using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Wishlist
{
    public class WishlistMergeRequest
    {
        [Required]
        public List<int> ProductIds { get; set; } = new();
    }
}
