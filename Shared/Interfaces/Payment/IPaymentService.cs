using Shared.DTOs.Payment;
using Shared.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Payment
{
    public interface IPaymentService
    {
        Task<PaymentResultViewModel?> GetResultAsync(
            string orderCode,
            CancellationToken cancellationToken = default);

        Task<RetryPaymentViewModel?> GetRetryInfoAsync(
            string orderCode,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<string>> RetryAsync(
            string orderCode,
            string userId,
            CancellationToken cancellationToken = default);

        Task<PaymentTransferViewModel?> GetTransferInfoAsync(
    string orderCode,
    string? userId,
    CancellationToken cancellationToken = default);
    }
}
