using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.AppSetting
{
    public class CheckoutSetting
    {
        // Số dòng sản phẩm tối đa trong giỏ hàng.
        public int MaxCartItems { get; set; } = 100;

        // Số lượng tối đa của một sản phẩm.
        public int MaxQuantityPerItem { get; set; } = 999;
    }
}
