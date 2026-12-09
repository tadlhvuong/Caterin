using Shared.Requests.Marketing;
using Shared.Responses;
using Shared.Responses.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Marketing
{
    public interface IFlashSaleService
    {
        // DataTable
        Task<ServiceResult<FlashSaleDataTableResponse>>
            GetDataTableAsync(
                FlashSaleDataTableRequest request,
                CancellationToken cancellationToken = default);

        // Detail
        Task<ServiceResult<FlashSaleDetailResponse>>
            GetByIdAsync(
                int id,
                CancellationToken cancellationToken = default);

        // Create
        Task<ServiceResult<int>>
            CreateAsync(
                FlashSaleCreateRequest request,
                CancellationToken cancellationToken = default);

        // Update
        Task<ServiceResult<bool>>
            UpdateAsync(
                FlashSaleUpdateRequest request,
                CancellationToken cancellationToken = default);

        // Delete (Soft Delete)
        Task<ServiceResult<bool>>
            DeleteAsync(
                int id,
                CancellationToken cancellationToken = default);

        // Add Variant
        Task<ServiceResult<int>>
            AddItemAsync(
                FlashSaleItemCreateRequest request,
                CancellationToken cancellationToken = default);

        // Update Variant
        Task<ServiceResult<bool>>
            UpdateItemAsync(
                FlashSaleItemUpdateRequest request,
                CancellationToken cancellationToken = default);

        // Remove Variant
        Task<ServiceResult<bool>>
            RemoveItemAsync(
                int id,
                CancellationToken cancellationToken = default);

        Task<ServiceResult<FlashSaleVariantDataTableResponse>>
    GetAvailableVariantsAsync(
        FlashSaleVariantDataTableRequest request,
        CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> UpdateProductOrderLimitAsync(
    FlashSaleProductUpdateRequest request,
    CancellationToken cancellationToken = default);

        Task<ServiceResult<List<FlashSaleTimeSlotResponse>>>
    GetAvailableTimeSlotsAsync(
        DateTime date,
        int? flashSaleId = null,
        CancellationToken cancellationToken = default);
    }
}
