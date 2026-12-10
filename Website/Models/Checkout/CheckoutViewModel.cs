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
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? Company { get; set; }

        public string Country { get; set; } = "Vietnam";

        public string Address { get; set; } = string.Empty;

        public string? AddressDetail { get; set; }

        public string Province { get; set; } = string.Empty;
        public string Ward { get; set; } = string.Empty;
        public string ProvinceCode { get; set; } = string.Empty;

        public string WardCode { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? OrderNotes { get; set; }
    }

    public class CheckoutShippingMethodViewModel
    {
        public int Id { get; set; }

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
