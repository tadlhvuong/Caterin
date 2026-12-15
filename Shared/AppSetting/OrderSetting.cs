using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.AppSetting
{
    public sealed class OrderSetting
    {
        public string OrderCodePrefix { get; set; } = "CAT";

        public int PendingExpirationMinutes { get; set; } = 30;

        public bool AllowGuestCheckout { get; set; } = true;

        public bool AllowGuestOrderTracking { get; set; } = true;
    }
}
