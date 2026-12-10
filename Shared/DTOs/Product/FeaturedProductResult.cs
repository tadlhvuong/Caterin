using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Product
{
    public class FeaturedProductResult
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? ShortDescription { get; set; }

        public string? ImageUrl { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public bool HasVariants { get; set; }

        public bool InStock { get; set; }

        public List<FeaturedProductVariantResult> Variants { get; set; } = [];
    }

    public class FeaturedProductVariantResult
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        public decimal Price { get; set; }

        public decimal? CompareAtPrice { get; set; }

        public bool IsDefault { get; set; }

        public int DisplayOrder { get; set; }

        public int Quantity { get; set; }

        public bool InStock => Quantity > 0;
    }
}
