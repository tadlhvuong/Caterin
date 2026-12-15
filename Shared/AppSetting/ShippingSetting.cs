using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.AppSetting
{
    public class ShippingSetting
    {
        public string WeightAttributeCode { get; set; } = "weight";

        public string MissingRateMessage { get; set; } =
            "Chưa có mức phí vận chuyển phù hợp với đơn hàng. Vui lòng liên hệ cửa hàng để được hỗ trợ.";
    }
}
