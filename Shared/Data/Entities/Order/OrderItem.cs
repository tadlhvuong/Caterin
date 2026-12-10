using Shared.Data.Entities.Inventory;
using Shared.Data.Entities.Marketing;
using Shared.Data.Entities.Product;
using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Order
{
    public class OrderItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }

        public int WarehouseId { get; set; }

        public int? FlashSaleId { get; set; }

        public bool IsGift { get; set; }

        public int? PromotionId { get; set; }

        [Required]
        [MaxLength(250)]
        public string ProductName { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string VariantName { get; set; } = null!;

        [MaxLength(500)]
        public string? ProductImage { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Total { get; set; }

        public decimal GiftValue { get; set; }

        public decimal FlashSaleDiscount { get; set; }

        public decimal PromotionDiscount { get; set; }

        public decimal CouponDiscount { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public virtual Order Order { get; set; } = null!;

        public virtual ProductVariant ProductVariant { get; set; } = null!;

        public virtual Warehouse Warehouse { get; set; } = null!;

        public virtual FlashSale? FlashSale { get; set; }
    }
}
