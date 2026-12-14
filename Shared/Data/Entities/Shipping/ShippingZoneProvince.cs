using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Shipping
{
    public class ShippingZoneProvince
    {
        public int Id { get; set; }

        public int ShippingZoneId { get; set; }
        public string ProvinceCode { get; set; } = null!;

        public ShippingZone ShippingZone { get; set; } = null!;
    }
}
