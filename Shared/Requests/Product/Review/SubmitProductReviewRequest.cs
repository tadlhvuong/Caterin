using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Product.Review
{
    public class SubmitProductReviewRequest
    {
        public int OrderItemId { get; set; }

        [Range(1, 5, ErrorMessage = "Vui lòng chọn số sao từ 1 đến 5.")]
        public int Rating { get; set; }

        [MaxLength(200)]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
        [StringLength(2000, ErrorMessage = "Nội dung đánh giá không được vượt quá 2.000 ký tự.")]
        public string Comment { get; set; } = string.Empty;
    }
}
