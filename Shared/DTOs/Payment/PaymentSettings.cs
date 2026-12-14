using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Payment
{
    public class PaymentSettings
    {
        public string CashOnDeliveryCode { get; set; } = "COD";
        public string VnPayCode { get; set; } = "VNPAY";
        public string MomoCode { get; set; } = "MOMO";
        public string BankTransferCode { get; set; } = "BANK_TRANSFER";
        public BankTransferSettings BankTransfer { get; set; } = new();
    }
    public class BankTransferSettings
    {
        public string BankName { get; set; } = string.Empty;
        public string BankCode { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
    }
}
