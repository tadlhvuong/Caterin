using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.DTOs.Payment
{
    public class RetryPaymentViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        public DateTime OrderCreatedAt { get; set; }

        public string OrderStatus { get; set; } = string.Empty;

        public string OrderStatusLabel { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public string PaymentStatus { get; set; } = string.Empty;

        public string PaymentStatusLabel { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public string PaymentMethodLabel { get; set; } = string.Empty;

        public string SelectedPaymentMethod { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;

        public string BankCode { get; set; } = string.Empty;
        public bool IsVnPay { get; set; }

        public bool IsBankTransfer { get; set; }
        public string AccountNumber { get; set; } = string.Empty;

        public string AccountName { get; set; } = string.Empty;

        public string TransferContent { get; set; } = string.Empty;

        public PaymentTransferViewModel? TransferInfo { get; set; }
        public List<RetryPaymentMethodViewModel> PaymentMethods { get; set; } = [];
    }

    public class RetryPaymentMethodViewModel
    {
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Icon { get; set; }
    }
}
