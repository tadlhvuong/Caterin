using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public class FlashSaleTimeSlotResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string StartTime { get; set; } = string.Empty;

        public string EndTime { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;
    }
}
