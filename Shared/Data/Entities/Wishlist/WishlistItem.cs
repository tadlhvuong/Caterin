using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Wishlist
{
    public class WishlistItem
    {
        public int Id { get; set; }

        public int WishlistId { get; set; }

        public int ProductId { get; set; }

        public DateTime CreatedAt { get; set; }

        public Wishlist Wishlist { get; set; }

        public ProductEntity Product { get; set; }
    }
}
