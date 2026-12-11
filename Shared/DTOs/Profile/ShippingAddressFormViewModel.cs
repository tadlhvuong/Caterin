using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Profile
{
    public class ShippingAddressFormViewModel
    {
        public int? Id { get; set; }
        [StringLength(50, ErrorMessage = "Tên địa chỉ không được vượt quá 50 ký tự.")]
        public string? AddressName { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
        [StringLength(100)]
        public string RecipientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;
        public string ProvinceCode { get; set; } = string.Empty;

        public string WardCode { get; set; } = string.Empty;
        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành phố.")]
        public string Province { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn phường/xã.")]
        public string Ward { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể.")]
        [StringLength(250)]
        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }
}
