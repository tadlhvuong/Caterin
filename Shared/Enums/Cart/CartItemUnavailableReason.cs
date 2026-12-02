using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Shared.Enums.Cart
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CartItemUnavailableReason
    {
        ProductUnavailable = 1,
        VariantUnavailable = 2,
        OutOfStock = 3,
        InsufficientStock = 4
    }
}
