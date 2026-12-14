using System.ComponentModel.DataAnnotations;

namespace Website.Models.Checkout
{
    public class CheckoutViewModel
    {
        public CheckoutAddressViewModel ShippingAddress { get; set; } = new();

        public List<CheckoutShippingMethodViewModel> ShippingMethods { get; set; } = [];

        public List<CheckoutPaymentMethodViewModel> PaymentMethods { get; set; } = [];
        public string? Note { get; set; }
        public string? CouponCode { get; set; }

        public string? CartItemsJson { get; set; }

        public int? ShippingMethodId { get; set; }

        public int PaymentMethodId { get; set; }

        // Thông tin tài khoản
        public bool IsAuthenticated { get; set; }

        // Địa chỉ đang được chọn
        public int? SelectedShippingAddressId { get; set; }

        // Danh sách địa chỉ đã lưu
        public List<CheckoutSavedAddressViewModel> SavedAddresses { get; set; } = [];

        // Tùy chọn lưu địa chỉ
        public bool SaveShippingAddress { get; set; }

        public bool SetAsDefaultAddress { get; set; }

        public string? ShippingAddressName { get; set; }

        // Chỉ cập nhật sổ địa chỉ khi khách đồng ý
        public bool UpdateSavedShippingAddress { get; set; }
        public bool ShippingAddressEdited { get; set; }
    }
    public class CheckoutSavedAddressViewModel
    {
        public int Id { get; set; }

        public string? AddressName { get; set; }

        public string RecipientName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string ProvinceCode { get; set; } = string.Empty;

        public string WardCode { get; set; } = string.Empty;

        public string Province { get; set; } = string.Empty;

        public string Ward { get; set; } = string.Empty;

        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }
    public class PaymentMethodViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Icon { get; set; }
    }
    public class CheckoutAddressViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
        [StringLength(150)]
        public string RecipientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(256)]
        public string? NotificationEmail { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành phố.")]
        public string ProvinceCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn phường/xã.")]
        public string WardCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành phố.")]
        public string Province { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn phường/xã.")]
        public string Ward { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
        [StringLength(255)]
        public string AddressLine { get; set; } = string.Empty;
    }

    public class CheckoutShippingMethodViewModel
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }

    public class CheckoutPaymentMethodViewModel
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
