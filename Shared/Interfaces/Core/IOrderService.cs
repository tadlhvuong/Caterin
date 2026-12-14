using Shared.DTOs.Identity;
using Shared.DTOs.Order;
using Shared.DTOs.Payment;
using Shared.DTOs.Product;
using Shared.DTOs.Profile;
using Shared.Enums;
using Shared.Requests.Order;
using Shared.Requests.Product.Review;
using Shared.Responses;
using Shared.Responses.Datatables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Core
{
    public interface IOrderService
    {
        //ADMIN
        Task<PagedResult<OrderListItemResult>> GetOrdersAsync(OrderDataTableRequest request);

        Task<OrderDetailsDto?> GetDetailsAsync(int orderId, CancellationToken cancellationToken = default);
        Task<PagedResult<OrderListItemResult>> GetMyOrdersAsync(
            string userId,
            string? keyword,
            OrderStatus? status,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
        // Customer


        Task<OrderDetailsDto?> GetDetailsByCodeAsync(
            string orderCode,
            string userId,
            CancellationToken cancellationToken = default);
        Task<ProductReviewViewModel?> GetProductReviewViewModelAsync(
    string orderCode,
    string userId,
    CancellationToken cancellationToken = default);

        Task<OrderDetailsDto?> GetTrackingAsync(
    string orderCode,
    string contact,
    CancellationToken cancellationToken = default);
        Task<OrderListViewModel> GetClientOrdersAsync(
    string userId,
    string? search,
    OrderStatus? status,
    int page = 1,
    int pageSize = 10,
    CancellationToken cancellationToken = default);
        Task<OrderDetailsDto?> GetMyOrderDetailsAsync(
    int id,
    string userId,
    CancellationToken cancellationToken = default);

        Task<PaymentMethodOptionDto?> ChangePaymentMethodAsync(
            int orderId,
            string userId,
            int paymentMethodId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<int>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

        Task<ServiceResult> SubmitProductReviewsAsync(
    string orderCode,
    string userId,
    List<SubmitProductReviewRequest> reviews,
    CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateAsync(
    int id,
    UpdateOrderRequest request,
    CancellationToken cancellationToken = default);

        Task<ServiceResult> ChangeStatusAsync(
     int id,
     OrderStatus status,
     string? note = null,
     CancellationToken cancellationToken = default);

        Task<ServiceResult> CancelAsync(
    int id,
    string? note = null,
    CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(
    int id,
    CancellationToken cancellationToken = default);
    }
}
