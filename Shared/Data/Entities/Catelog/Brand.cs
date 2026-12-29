using System.ComponentModel.DataAnnotations;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Data.Entities.Catelog
{
    public class Brand
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(180)]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [MaxLength(500)]
        public string? LogoUrl { get; set; }

        [MaxLength(180)]
        public string? SeoTitle { get; set; }

        [MaxLength(320)]
        public string? SeoDescription { get; set; }

        [MaxLength(500)]
        public string? SeoKeywords { get; set; }
        [MaxLength(500)]
        public string? CanonicalUrl { get; set; }
        public bool NoIndex { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsDeleted { get; set; }

        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ICollection<ProductEntity> Products { get; set; }  = new List<ProductEntity>();
    }
}
