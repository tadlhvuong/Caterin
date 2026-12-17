using Shared.Enums;

namespace Shared.Responses.Product
{
    public class ProductResponse
    {
        public int Id { get; set; }

        // Product information
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }

        public int CategoryId { get; set; }
        public int? BrandId { get; set; }

        public List<int> SelectedCollectionIds { get; set; } = [];

        public ICollection<string> Tags { get; set; } = [];

        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; }

        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public string? CanonicalUrl { get; set; }
        public bool? NoIndex { get; set; }

        public ProductStatus Status { get; set; }

        // Default variant - used when product has no real variants
        public ProductVariantResponse DefaultVariant { get; set; } = new();

        // Real variants
        public List<ProductOptionResponse> Options { get; set; } = [];
        public List<ProductVariantResponse> Variants { get; set; } = [];

        // Media
        public List<ProductImageResponse> Images { get; set; } = [];
        public List<ProductVariantImageResponse> VariantImages { get; set; } = [];
    }
}
