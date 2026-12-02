using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Wishlist
{
    public class WishlistItemResponse
    {
        public int ProductId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Image { get; set; }

        public decimal? Price { get; set; }

        public DateTime CreatedAt { get; set; }

        public ProductStatus Status { get; set; }
    }
}
