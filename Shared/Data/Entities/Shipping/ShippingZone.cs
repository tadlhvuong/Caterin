using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Shipping
{
    public class ShippingZone
    {
        public int Id { get; set; }

        public string Code { get; set; } = null!;
        public string Name { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public ICollection<ShippingZoneProvince> Provinces { get; set; } = [];
        public ICollection<ShippingRate> Rates { get; set; } = [];
    }
}
