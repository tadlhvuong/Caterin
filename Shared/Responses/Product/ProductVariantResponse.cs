namespace Shared.Responses.Product
{
    public class ProductVariantResponse
    {
        public int Id { get; set; }

        public string Sku { get; set; } = string.Empty;

        public decimal Price { get; set; }
        public decimal? CompareAtPrice { get; set; }
        public decimal Weight { get; set; }

        public int Stock { get; set; }

        public bool IsDefault { get; set; }

        public bool IsActive { get; set; }
        public Dictionary<string, string> Options { get; set; } = [];
    }
}
