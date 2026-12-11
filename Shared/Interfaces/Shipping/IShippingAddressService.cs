
using Shared.Requests.Shipping;
using Shared.Responses;
using Shared.Responses.Shipping;


namespace Shared.Interfaces.Shipping
{
    public interface IShippingAddressService
    {
        Task<ServiceResult<List<ShippingAddressResponse>>> GetAllAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<ShippingAddressResponse>> GetByIdAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<int>> CreateAsync(
            ShippingAddressCreateRequest request,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateAsync(
            int id,
            ShippingAddressUpdateRequest request,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> SetDefaultAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default);
    }

}
