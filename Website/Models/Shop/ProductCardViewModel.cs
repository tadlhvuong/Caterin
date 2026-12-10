namespace Website.Models.Shop
{
    public class ProductCardViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string? Badge { get; set; }

        public string? Category { get; set; }

        // Giá thấp nhất trong các biến thể.
        public decimal MinPrice { get; set; }

        // Giá cao nhất nếu sản phẩm có nhiều mức giá.
        public decimal? MaxPrice { get; set; }

        public decimal? OriginalPrice { get; set; }

        public string? VariantSummary { get; set; }

        public bool HasVariants { get; set; }

        // Chỉ có giá trị khi sản phẩm có đúng một biến thể.
        public int? SingleVariantId { get; set; }

        public bool InStock { get; set; }

        public decimal? Rating { get; set; }

        public int ReviewCount { get; set; }
    }
}
