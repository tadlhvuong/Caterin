using System.ComponentModel.DataAnnotations;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Review
{
    public class ProductComment
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        // null: bình luận gốc
        // Có giá trị: bình luận trả lời một bình luận khác
        public int? ParentId { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        public bool IsApproved { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ProductEntity Product { get; set; } = null!;

        public virtual ProductComment? Parent { get; set; }

        public virtual ICollection<ProductComment> Replies { get; set; } = [];
    }
}
