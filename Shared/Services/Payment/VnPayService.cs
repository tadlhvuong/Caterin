using Shared.Interfaces.Payment;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Payment
{
    public class VnPayService : IVnPayService
    {
        public Task<string> CreatePaymentUrlAsync(
            string orderCode,
            decimal amount,
            string transactionCode,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            throw new NotSupportedException(
                "VNPay chưa được cấu hình. Vui lòng sử dụng phương thức thanh toán khác.");
        }
    }
}
