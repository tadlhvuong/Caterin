using System.ComponentModel.DataAnnotations;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Review
{
    public class ProductRating
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ProductEntity Product { get; set; } = null!;
    }
}
