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
    public interface ICouponService
    {
        Task<ServiceResult<CouponDataTableResponse>> GetDataTableAsync(
    CouponDataTableRequest request,
    CancellationToken cancellationToken = default);
        Task<ServiceResult<int>> CreateAsync(
    CouponRequest request,
    CancellationToken cancellationToken);

        Task<ServiceResult<int>> UpdateAsync(
            CouponRequest request,
            CancellationToken cancellationToken);

        Task<ServiceResult<CouponResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken);
        Task<ServiceResult<List<CouponListResponse>>> GetListAsync(
       CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(
            int id,
            CancellationToken cancellationToken);

        Task<ServiceResult> TogglePublishAsync(
            int id,
            CancellationToken cancellationToken);
        Task<ServiceResult<SelectOptionDataResponse>> SearchProductsAsync(
    string? search,
    int page,
    List<int>? ids = null,
    CancellationToken cancellationToken = default);

        Task<ServiceResult<SelectOptionDataResponse>> SearchCategoriesAsync(
            string? search,
            int page,
            List<int>? ids = null,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<CouponApplyResponse>> ApplyToCartAsync(
    string userId,
    CouponApplyRequest request,
    CancellationToken cancellationToken = default);

        Task<ServiceResult<List<CouponListResponse>>> GetFeaturedCouponsAsync(
    CancellationToken cancellationToken = default);
    }
}
