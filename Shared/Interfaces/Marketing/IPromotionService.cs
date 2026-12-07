using Shared.Requests.Marketing;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.Responses.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Marketing
{
    public interface IPromotionService
    {
        Task<ServiceResult<int>> CreateAsync(
     PromotionRequest request,
     CancellationToken cancellationToken = default);

        Task<ServiceResult<int>> UpdateAsync(
            int id,
            PromotionRequest request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PromotionResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<PromotionDataTableResponse>> GetDataTableAsync(
     PromotionDataTableRequest request,
     CancellationToken cancellationToken = default);
        Task<ServiceResult> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> TogglePublishAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<SelectOptionDataResponse>> SearchProductsAsync(
    string? search,
    int page,
    List<int>? ids = null);

        Task<ServiceResult<SelectOptionDataResponse>> SearchCategoriesAsync(
            string? search,
            int page,
            List<int>? ids = null);
    }
}
