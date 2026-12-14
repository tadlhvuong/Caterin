using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Shipping
{
    public class ShippingRate
    {
        public int Id { get; set; }

        public int ShippingZoneId { get; set; }
        public int ShippingMethodId { get; set; }
        public int FromWeightGram { get; set; }
        public int ToWeightGram { get; set; }

        public decimal Fee { get; set; }

        public ShippingZone ShippingZone { get; set; } = null!;
        public ShippingMethod ShippingMethod { get; set; } = null!;
    }
}
