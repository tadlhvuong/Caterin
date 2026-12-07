using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Enums.Marketing
{
    public enum PromotionStatus : short
    {
        Unpublished = 1, // Chưa xuất bản
        Upcoming = 2,    // Sắp diễn ra
        Ongoing = 3,     // Đang diễn ra
        Expired = 4,     // Đã hết hạn
        Exhausted = 5    // Đã hết lượt sử dụng
    }
}
