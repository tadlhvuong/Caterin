using ProductEntity = Shared.Data.Entities.Product.Product;
namespace Shared.Data.Entities.Marketing
{
    public class PromotionProduct
    {
        public int PromotionId { get; set; }
        public int ProductId { get; set; }

        public Promotion Promotion { get; set; } = null!;
        public ProductEntity Product { get; set; } = null!;
    }
}
