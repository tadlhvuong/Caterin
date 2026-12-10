namespace Website.Areas.Admin.Models.Order
{
    public sealed class OrderItemViewModel
    {
        public int OrderId { get; init; }

        public int ProductId { get; init; }

        public int ProductVariantId { get; init; }

        public string ProductName { get; init; } = string.Empty;

        public string VariantName { get; init; } = string.Empty;

        public string? ProductImage { get; init; }

        public decimal UnitPrice { get; init; }

        public int Quantity { get; init; }

        public decimal TotalPrice { get; init; }
    }
}
