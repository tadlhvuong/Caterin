using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Enums.Marketing
{
    public enum CouponStatus : short
    {
        Draft = 1,
        Scheduled = 2,
        Active = 3,
        Expired = 4,
        Exhausted = 5
    }

}
