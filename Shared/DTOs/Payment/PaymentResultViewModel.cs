using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Payment
{
    public class PaymentResultViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        public string? TransactionCode { get; set; }

        public string Result { get; set; } = "Pending";

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public DateTime? PaidAt { get; set; }

        public string ReturnUrl { get; set; } = "/";
    }
}
