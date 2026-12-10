using Shared.Data.Entities.Order;
using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Review
{
    public class ProductReview
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int OrderItemId { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(200)]
        public string? Title { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        public bool IsApproved { get; set; } = false;

        public bool IsVerifiedPurchase { get; set; } = true;

        public int HelpfulCount { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual OrderItem OrderItem { get; set; } = null!;

        public virtual ICollection<ProductReviewImage> Images { get; set; } = [];
    }
}
