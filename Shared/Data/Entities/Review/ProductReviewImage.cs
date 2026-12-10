using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Review
{
    public class ProductReviewImage
    {
        public int Id { get; set; }

        [Required]
        public int ProductReviewId { get; set; }

        [Required]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ProductReview ProductReview { get; set; } = null!;
    }
}
