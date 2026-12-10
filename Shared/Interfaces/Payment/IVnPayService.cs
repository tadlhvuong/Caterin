using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Payment
{
    public interface IVnPayService
    {
        Task<string> CreatePaymentUrlAsync(
            string orderCode,
            decimal amount,
            string transactionCode,
            CancellationToken cancellationToken = default);
    }
}
