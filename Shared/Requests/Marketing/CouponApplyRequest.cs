using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Marketing
{
    public sealed class CouponApplyRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập mã Coupon.")]
        [MaxLength(50, ErrorMessage = "Mã Coupon không được vượt quá 50 ký tự.")]
        public string Code { get; set; } = string.Empty;
    }
}
