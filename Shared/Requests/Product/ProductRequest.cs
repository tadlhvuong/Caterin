using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Shared.Requests.Product
{
    public class ProductRequest : IValidatableObject
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Sku { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string Slug { get; set; } = string.Empty;

        public int CategoryId { get; set; }
        // =========================================================
        // CATEGORY / BRAND / COLLECTION
        // =========================================================

        public List<SelectListItem> Categories { get; set; } = [];

        public int? BrandId { get; set; }

        public List<SelectListItem> Brands { get; set; } = [];

        public List<int> SelectedCollectionIds { get; set; } = [];

        public List<SelectListItem> Collections { get; set; } = [];
        [Range(0, 999999999)]
        public decimal? Price { get; set; }

        [Range(0, 999999999)]
        public int? Stock { get; set; }

        public string? Unit { get; set; }

        [Range(0, 999999)]
        public decimal? Weight { get; set; }

        public bool IsFeatured { get; set; }

        [StringLength(200)]
        public string? MetaTitle { get; set; }

        [StringLength(500)]
        public string? MetaDescription { get; set; }
        [StringLength(500)]
        public string? MetaKeywords { get; set; }

        [StringLength(500)]
        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }
        public string? Description { get; set; }

        public ProductVariantRequest? DefaultVariant { get; set; }
        public List<ProductImageRequest> ProductImages { get; set; } = [];
        public string? Tags { get; set; }

        public string? Options { get; set; }

        public string? Variants { get; set; }

        public List<ProductVariantImageRequest> VariantImages { get; set; } = [];

        public string Action { get; set; } = "draft";  //isActive
        public IEnumerable<ValidationResult> Validate(
     ValidationContext validationContext)
        {
            bool hasVariants = false;
            bool invalidJson = false;

            if (!string.IsNullOrWhiteSpace(Variants))
            {
                try
                {
                    using var doc = JsonDocument.Parse(Variants);

                    hasVariants =
                        doc.RootElement.ValueKind == JsonValueKind.Array &&
                        doc.RootElement.GetArrayLength() > 0;
                }
                catch (JsonException)
                {
                    invalidJson = true;
                }
            }

            if (invalidJson)
            {
                yield return new ValidationResult(
                    "Dữ liệu biến thể không hợp lệ.",
                    [nameof(Variants)]);

                yield break;
            }

            if (hasVariants)
                yield break;

            if (DefaultVariant == null)
            {
                yield return new ValidationResult(
                    "Vui lòng nhập thông tin sản phẩm.",
                    [nameof(DefaultVariant)]);

                yield break;
            }

            if (DefaultVariant.Price <= 0)
                yield return new ValidationResult(
                    "Giá sản phẩm phải lớn hơn 0.",
                    ["DefaultVariant.Price"]);

            if (DefaultVariant.Weight <= 0)
                yield return new ValidationResult(
                    "Khối lượng sản phẩm phải lớn hơn 0.",
                    ["DefaultVariant.Weight"]);

            if (DefaultVariant.Stock < 0)
                yield return new ValidationResult(
                    "Tồn kho không hợp lệ.",
                    ["DefaultVariant.Stock"]);

            if (string.IsNullOrWhiteSpace(DefaultVariant.Sku))
                yield return new ValidationResult(
                    "SKU không được để trống.",
                    ["DefaultVariant.Sku"]);
        }
    }
}
