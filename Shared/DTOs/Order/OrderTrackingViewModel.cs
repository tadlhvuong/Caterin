using Shared.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Order
{
    public class OrderTrackingViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại hoặc email.")]
        public string Contact { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public OrderDetailsDto? Order { get; set; }
    }
}
