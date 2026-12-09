using Shared.Data.Entities.Product;
using System.ComponentModel.DataAnnotations.Schema;

namespace Shared.Data.Entities.Marketing
{
    public class FlashSaleItem
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public int ProductVariantId { get; set; }

        [Column(TypeName = "numeric(18,2)")]
        public decimal SalePrice { get; set; }

        public int QuantityLimit { get; set; }

        public int SoldQuantity { get; set; } = 0;

        public int ReservedQuantity { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public FlashSale FlashSale { get; set; } = null!;

        public ProductVariant ProductVariant { get; set; } = null!;
        public bool IsActive { get; set; } = false;
    }
}
