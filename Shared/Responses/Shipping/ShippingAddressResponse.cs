using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Shipping
{

    public sealed class ShippingAddressResponse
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

        public DateTime CreatedAt { get; set; }
    }

}
