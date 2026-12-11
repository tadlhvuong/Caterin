using Shared.Data.Entities.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Shipping
{

    public class ShippingAddress
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        [StringLength(50)]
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

        public DateTime UpdatedAt { get; set; }

        public AppUser User { get; set; } = null!;
    }

}
