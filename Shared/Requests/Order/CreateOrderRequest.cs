using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Order
{
    public class CreateOrderRequest
    {
        public string? UserId { get; set; }
        public int? ShippingMethodId { get; set; }
        public int PaymentMethodId { get; set; }
        public string? CouponCode { get; set; }
        public string? Note { get; set; }
        public List<CreateOrderItemRequest> Items { get; set; } = [];

        public CreateOrderAddressRequest ShippingAddress { get; set; } = new();
        public int? SelectedShippingAddressId { get; set; }

        public bool UpdateSavedShippingAddress { get; set; }
    }

    public class CreateOrderItemRequest
    {
        public int ProductVariantId { get; set; }
        public int WarehouseId { get; set; }

        public int Quantity { get; set; }
    }

    public class CreateOrderAddressRequest
    {
        public string FullName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;
        public string? NotificationEmail { get; set; }
        public string Address { get; set; } = string.Empty;

        public string? AddressLine { get; set; }

        public string? ProvinceCode { get; set; }

        public string? WardCode { get; set; }

        public string? Ward { get; set; }

        public string? Province { get; set; }
    }
}
