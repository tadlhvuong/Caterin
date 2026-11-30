using Shared.Enums.Marketing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{
    public sealed class CouponRequest : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã coupon.")]
        [MaxLength(50, ErrorMessage = "Mã coupon không được vượt quá 50 ký tự.")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên coupon.")]
        [MaxLength(255, ErrorMessage = "Tên coupon không được vượt quá 255 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại giảm giá.")]
        public CouponDiscountType DiscountType { get; set; }

        [Range(0, double.MaxValue,
            ErrorMessage = "Giá trị giảm không hợp lệ.")]
        public decimal DiscountValue { get; set; }

        [Range(0, double.MaxValue,
            ErrorMessage = "Mức giảm tối đa không hợp lệ.")]
        public decimal? MaximumDiscountAmount { get; set; }

        [Range(0, double.MaxValue,
            ErrorMessage = "Giá trị đơn hàng tối thiểu không hợp lệ.")]
        public decimal? MinimumOrderAmount { get; set; }

        [Range(0, double.MaxValue,
            ErrorMessage = "Mức hỗ trợ vận chuyển không hợp lệ.")]
        public decimal? MaximumShippingDiscount { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thời gian bắt đầu.")]
        public DateTime StartAt { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thời gian kết thúc.")]
        public DateTime EndAt { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Giới hạn sử dụng phải lớn hơn 0.")]
        public int? UsageLimit { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Giới hạn sử dụng mỗi khách phải lớn hơn 0.")]
        public int? UsageLimitPerUser { get; set; }

        public bool CanCombineWithPromotions { get; set; }

        public bool IsPublished { get; set; }

        public bool IsFeatured { get; set; }

        public int SortOrder { get; set; }

        public List<int> ProductIds { get; set; } = [];

        public List<int> CategoryIds { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (!Enum.IsDefined(DiscountType))
            {
                yield return new ValidationResult(
                    "Loại giảm giá không hợp lệ.",
                    [nameof(DiscountType)]);
            }

            if (StartAt >= EndAt)
            {
                yield return new ValidationResult(
                    "Thời gian kết thúc phải sau thời gian bắt đầu.",
                    [nameof(EndAt)]);
            }

            switch (DiscountType)
            {
                case CouponDiscountType.Percentage:

                    if (DiscountValue <= 0 || DiscountValue > 100)
                    {
                        yield return new ValidationResult(
                            "Phần trăm giảm giá phải lớn hơn 0 và không vượt quá 100%.",
                            [nameof(DiscountValue)]);
                    }

                    if (MaximumShippingDiscount.HasValue)
                    {
                        yield return new ValidationResult(
                            "Không sử dụng mức hỗ trợ vận chuyển cho coupon giảm phần trăm.",
                            [nameof(MaximumShippingDiscount)]);
                    }

                    break;

                case CouponDiscountType.FixedAmount:

                    if (DiscountValue <= 0)
                    {
                        yield return new ValidationResult(
                            "Số tiền giảm phải lớn hơn 0.",
                            [nameof(DiscountValue)]);
                    }

                    if (MaximumDiscountAmount.HasValue ||
                        MaximumShippingDiscount.HasValue)
                    {
                        yield return new ValidationResult(
                            "Coupon giảm tiền cố định không sử dụng mức giảm tối đa hoặc hỗ trợ vận chuyển.",
                            [nameof(MaximumDiscountAmount),
                         nameof(MaximumShippingDiscount)]);
                    }

                    break;

                case CouponDiscountType.FreeShipping:

                    if (DiscountValue != 0)
                    {
                        yield return new ValidationResult(
                            "Coupon miễn phí vận chuyển không cần nhập giá trị giảm.",
                            [nameof(DiscountValue)]);
                    }

                    if (MaximumDiscountAmount.HasValue)
                    {
                        yield return new ValidationResult(
                            "Coupon miễn phí vận chuyển không sử dụng mức giảm tối đa.",
                            [nameof(MaximumDiscountAmount)]);
                    }

                    break;
            }

            if (UsageLimitPerUser.HasValue &&
                UsageLimit.HasValue &&
                UsageLimitPerUser.Value > UsageLimit.Value)
            {
                yield return new ValidationResult(
                    "Giới hạn sử dụng mỗi khách không được lớn hơn tổng lượt sử dụng.",
                    [nameof(UsageLimitPerUser)]);
            }

            if (ProductIds.Any(x => x <= 0) ||
                ProductIds.Distinct().Count() != ProductIds.Count)
            {
                yield return new ValidationResult(
                    "Danh sách sản phẩm không hợp lệ hoặc bị trùng.",
                    [nameof(ProductIds)]);
            }

            if (CategoryIds.Any(x => x <= 0) ||
                CategoryIds.Distinct().Count() != CategoryIds.Count)
            {
                yield return new ValidationResult(
                    "Danh sách danh mục không hợp lệ hoặc bị trùng.",
                    [nameof(CategoryIds)]);
            }
        }
    }
}
