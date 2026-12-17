using Shared.Data.Entities.Catelog;
using Shared.Data.Entities.Marketing;
using Shared.Enums;
using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Product
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public int CategoryId { get; set; }
        public int? BrandId { get; set; }
        [Required]
        [MaxLength(250)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(250)]
        public string Slug { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Sku { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? Description { get; set; }

        public bool IsFeatured { get; set; }
        public int DisplayOrder { get; set; }

        [MaxLength(250)]
        public string? MetaTitle { get; set; }
        [MaxLength(500)]
        public string? MetaDescription { get; set; }
        [MaxLength(500)]
        public string? MetaKeywords { get; set; }
        [MaxLength(500)]
        public string? CanonicalUrl { get; set; }
        public bool NoIndex { get; set; }

        public ProductStatus Status { get; set; }
        public bool IsDeleted { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        

        public ProductCategory Category { get; set; } = null!;
        public Brand? Brand { get; set; }


        public ICollection<ProductTagMapping> ProductTagMappings { get; set; } = [];

        public virtual ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();

        public virtual ICollection<ProductMedia> ProductMedias { get; set; } = new List<ProductMedia>();
        public ICollection<CouponProduct> CouponProducts { get; set; } = [];

        public ICollection<ProductCollection> ProductCollections { get; set; }  = new List<ProductCollection>();

    }
}
