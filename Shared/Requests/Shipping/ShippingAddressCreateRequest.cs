using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Shipping
{

    using System.ComponentModel.DataAnnotations;

    public sealed class ShippingAddressCreateRequest
    {
        [MaxLength(100)]
        public string? AddressName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
        [MaxLength(100)]
        public string RecipientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;
        [MaxLength(10)]
        public string ProvinceCode { get; set; } = string.Empty;

        [MaxLength(10)]
        public string WardCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành phố.")]
        [MaxLength(100)]
        public string Province { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn phường/xã.")]
        [MaxLength(100)]
        public string Ward { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ chi tiết.")]
        [MaxLength(255)]
        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }

}
