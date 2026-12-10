using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Payment
{
    public class PaymentTransferViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string PaymentStatus { get; set; } = string.Empty;

        public string BankName { get; set; } = string.Empty;

        public string BankCode { get; set; } = string.Empty;

        public string AccountNumber { get; set; } = string.Empty;

        public string AccountName { get; set; } = string.Empty;

        public string TransferContent { get; set; } = string.Empty;
    }
}
