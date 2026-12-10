using Shared.DTOs.Order;
using Shared.DTOs.ReturnRequest;
using Shared.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Order
{
    public interface IReturnRequestService
    {
        Task<ReturnRequestDetailsViewModel?> GetDetailsAsync(
    string requestCode,
    string userId,
    CancellationToken cancellationToken = default);

        Task<ReturnRequestHistoryViewModel> GetHistoryAsync(
    string userId,
    string? status = null,
    CancellationToken cancellationToken = default);

        Task<ServiceResult<ReturnRequestResult>> CreateAsync(
            CreateReturnRequestRequest request,
            CancellationToken cancellationToken = default);
    }
}
