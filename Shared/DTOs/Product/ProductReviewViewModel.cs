using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Product
{
    public class ProductReviewViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        public DateTime OrderCreatedAt { get; set; }

        public List<ProductReviewItemViewModel> Items { get; set; } = [];
    }
    public class ProductReviewItemViewModel
    {
        public int OrderItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string? VariantName { get; set; }

        public string? ImageUrl { get; set; }

        public int PurchasedQuantity { get; set; }

        public bool IsReviewed { get; set; }

        [Range(1, 5, ErrorMessage = "Vui lòng chọn số sao từ 1 đến 5.")]
        public int Rating { get; set; }

        [MaxLength(200)]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
        [StringLength(2000, ErrorMessage = "Nội dung đánh giá không được vượt quá 2000 ký tự.")]
        public string Comment { get; set; } = string.Empty;
    }
}
