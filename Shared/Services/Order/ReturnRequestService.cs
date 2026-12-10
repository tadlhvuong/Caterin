using Microsoft.EntityFrameworkCore;
using Shared.Data.Context;
using Shared.Data.Entities.ReturnRequest;
using Shared.DTOs.Order;
using Shared.DTOs.ReturnRequest;
using Shared.Enums;
using Shared.Interfaces.Order;
using Shared.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Order
{
    public class ReturnRequestService : IReturnRequestService
    {
        private readonly AppDbContext _dbContext;

        public ReturnRequestService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ReturnRequestDetailsViewModel?> GetDetailsAsync(
    string requestCode,
    string userId,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(requestCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            requestCode = requestCode.Trim();

            var request = await _dbContext.ReturnRequests
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Order)
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x =>
                    x.RequestCode == requestCode &&
                    x.UserId == userId,
                    cancellationToken);

            if (request == null)
                return null;

            return new ReturnRequestDetailsViewModel
            {
                Id = request.Id,
                RequestCode = request.RequestCode,
                OrderCode = request.Order.OrderCode,
                RequestType = request.RequestType,
                Reason = request.Reason,
                Description = request.Description,
                Status = request.Status,
                RequestedAt = request.RequestedAt,
                ProcessedAt = request.ProcessedAt,
                AdminNote = request.AdminNote,

                Items = request.Items
                    .Select(item => new ReturnRequestDetailsItemViewModel
                    {
                        OrderItemId = item.OrderItemId,
                        ProductName = item.ProductName,
                        VariantName = item.VariantName,
                        UnitPrice = item.UnitPrice,
                        PurchasedQuantity = item.PurchasedQuantity,
                        ReturnQuantity = item.ReturnQuantity
                    })
                    .ToList()
            };
        }

        public async Task<ReturnRequestHistoryViewModel> GetHistoryAsync(
     string userId,
     string? status = null,
     CancellationToken cancellationToken = default)
        {
            var model = new ReturnRequestHistoryViewModel
            {
                StatusFilter = status
            };

            if (string.IsNullOrWhiteSpace(userId))
                return model;

            // Lấy tất cả yêu cầu để thống kê.
            var baseQuery = _dbContext.ReturnRequests
                .AsNoTracking()
                .Where(x => x.UserId == userId);

            var statistics = await baseQuery
                .GroupBy(x => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Pending = g.Count(x => x.Status == "Pending"),
                    Processing = g.Count(x => x.Status == "Processing"),
                    Completed = g.Count(x => x.Status == "Completed")
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (statistics != null)
            {
                model.TotalRequests = statistics.Total;
                model.PendingRequests = statistics.Pending;
                model.ProcessingRequests = statistics.Processing;
                model.CompletedRequests = statistics.Completed;
            }

            // Lọc trạng thái.
            var query = baseQuery;

            if (!string.IsNullOrWhiteSpace(status))
            {
                status = status.Trim();

                query = query.Where(x => x.Status == status);
            }

            var requests = await query
                .OrderByDescending(x => x.RequestedAt)
                .Select(x => new
                {
                    x.Id,
                    x.RequestCode,
                    OrderCode = x.Order.OrderCode,
                    x.RequestType,
                    x.Reason,
                    x.Status,
                    x.RequestedAt,

                    TotalItems = x.Items.Count(),

                    TotalReturnAmount = x.Items.Sum(i =>
                        (decimal?)(i.UnitPrice * i.ReturnQuantity)) ?? 0,

                    FirstItem = x.Items
                        .OrderBy(i => i.Id)
                        .Select(i => new
                        {
                            i.ProductName,
                            i.ImageUrl
                        })
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            model.Requests = requests.Select(x =>
                new ReturnRequestHistoryItemViewModel
                {
                    Id = x.Id,
                    RequestCode = x.RequestCode,
                    OrderCode = x.OrderCode,
                    RequestType = x.RequestType,
                    RequestTypeLabel = GetRequestTypeLabel(x.RequestType),
                    Reason = x.Reason,
                    ReasonLabel = GetReturnReasonLabel(x.Reason),
                    Status = x.Status,
                    StatusLabel = GetReturnStatusLabel(x.Status),
                    StatusColor = GetReturnStatusColor(x.Status),
                    RequestedAt = x.RequestedAt,
                    TotalItems = x.TotalItems,
                    TotalReturnAmount = x.TotalReturnAmount,
                    FirstProductName = x.FirstItem?.ProductName ?? "Sản phẩm",
                    FirstProductImage = x.FirstItem?.ImageUrl
                })
                .ToList();

            return model;
        }
        private static string GetRequestTypeLabel(string type)
        {
            return type switch
            {
                "Refund" => "Yêu cầu hoàn tiền",
                "Exchange" => "Yêu cầu đổi sản phẩm",
                _ => type
            };
        }

        private static string GetReturnReasonLabel(string reason)
        {
            return reason switch
            {
                "Damaged" => "Sản phẩm bị hư hỏng",
                "WrongProduct" => "Giao sai sản phẩm",
                "MissingItem" => "Thiếu sản phẩm",
                "QualityIssue" => "Vấn đề chất lượng",
                "NotAsDescribed" => "Không đúng mô tả",
                "Other" => "Lý do khác",
                _ => reason
            };
        }

        private static string GetReturnStatusLabel(string status)
        {
            return status switch
            {
                "Pending" => "Chờ xác nhận",
                "Processing" => "Đang xử lý",
                "Approved" => "Đã duyệt",
                "Rejected" => "Từ chối",
                "Completed" => "Hoàn tất",
                "Cancelled" => "Đã hủy",
                _ => "Không xác định"
            };
        }

        private static string GetReturnStatusColor(string status)
        {
            return status switch
            {
                "Completed" or "Approved" => "success",
                "Rejected" or "Cancelled" => "danger",
                "Processing" => "info",
                "Pending" => "warning",
                _ => "secondary"
            };
        }

        public async Task<ServiceResult<ReturnRequestResult>> CreateAsync(
            CreateReturnRequestRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Dữ liệu yêu cầu không hợp lệ.");

            if (string.IsNullOrWhiteSpace(request.UserId) ||
                string.IsNullOrWhiteSpace(request.OrderCode))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Thông tin đơn hàng không hợp lệ.");
            }

            if (request.RequestType is not ("Refund" or "Exchange"))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Hình thức xử lý không hợp lệ.");
            }

            var allowedReasons = new[]
            {
            "Damaged",
            "WrongProduct",
            "MissingItem",
            "QualityIssue",
            "NotAsDescribed",
            "Other"
        };

            if (!allowedReasons.Contains(request.Reason))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Lý do đổi trả không hợp lệ.");
            }

            if (request.Reason == "Other" &&
                string.IsNullOrWhiteSpace(request.Description))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Vui lòng mô tả lý do đổi trả.");
            }

            if (request.Description?.Length > 1000)
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Mô tả không được vượt quá 1000 ký tự.");
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Vui lòng chọn sản phẩm cần đổi trả.");
            }

            if (request.Items.Any(x =>
                x.OrderItemId <= 0 || x.ReturnQuantity < 1))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Sản phẩm hoặc số lượng đổi trả không hợp lệ.");
            }

            // Không cho phép gửi trùng OrderItemId trong cùng yêu cầu.
            if (request.Items
                .GroupBy(x => x.OrderItemId)
                .Any(x => x.Count() > 1))
            {
                return ServiceResult<ReturnRequestResult>.Fail(
                    "Danh sách sản phẩm bị trùng.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Tìm đơn hàng thuộc khách hàng hiện tại.
                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(
                        x => x.OrderCode == request.OrderCode &&
                             x.UserId == request.UserId,
                        cancellationToken);

                if (order == null)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Không tìm thấy đơn hàng.");
                }

                // 2. Chỉ đơn đã hoàn thành mới được đổi trả.
                if (order.Status != OrderStatus.Completed)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Chỉ đơn hàng đã giao thành công mới được yêu cầu đổi trả.");
                }

                // 3. Kiểm tra yêu cầu đổi trả đã tồn tại.
                var hasRequest = await _dbContext.ReturnRequests
                    .AnyAsync(
                        x => x.OrderId == order.Id,
                        cancellationToken);

                if (hasRequest)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Đơn hàng đã có yêu cầu đổi trả.");
                }

                // 4. Lấy thời điểm đơn hàng chuyển sang Completed.
                var receivedAt = await _dbContext.OrderHistories
                    .Where(x =>
                        x.OrderId == order.Id &&
                        x.Status == OrderStatus.Completed)
                    .OrderByDescending(x => x.CreatedAt)
                    .Select(x => (DateTime?)x.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (receivedAt == null)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Không tìm thấy thời gian nhận hàng của đơn hàng.");
                }

                var now = DateTime.UtcNow;
                var returnDeadline = receivedAt.Value.AddDays(7);

                if (now > returnDeadline)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Đơn hàng đã hết thời hạn yêu cầu đổi trả.");
                }

                // 5. Lấy các OrderItem thuộc đơn hàng.
                var orderItemIds = request.Items
                    .Select(x => x.OrderItemId)
                    .ToList();

                var purchasedItems = await _dbContext.OrderItems
                    .Where(x =>
                        x.OrderId == order.Id &&
                        orderItemIds.Contains(x.Id))
                    .ToListAsync(cancellationToken);

                // Đảm bảo tất cả sản phẩm đều thuộc đơn hàng.
                if (purchasedItems.Count != orderItemIds.Count)
                {
                    return ServiceResult<ReturnRequestResult>.Fail(
                        "Sản phẩm không thuộc đơn hàng này.");
                }

                // 6. Kiểm tra số lượng yêu cầu.
                foreach (var selected in request.Items)
                {
                    var purchasedItem = purchasedItems
                        .First(x => x.Id == selected.OrderItemId);

                    if (selected.ReturnQuantity > purchasedItem.Quantity)
                    {
                        return ServiceResult<ReturnRequestResult>.Fail(
                            $"Số lượng đổi trả của sản phẩm {purchasedItem.ProductName} không hợp lệ.");
                    }
                }

                // 7. Tạo yêu cầu đổi trả.
                var requestCode =
                    $"RTN-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..28];

                var returnRequest = new ReturnRequest
                {
                    RequestCode = requestCode,
                    OrderId = order.Id,
                    UserId = request.UserId,
                    RequestType = request.RequestType,
                    Reason = request.Reason,
                    Description = request.Description?.Trim(),
                    Status = "Pending",
                    RequestedAt = now,
                    Items = request.Items.Select(selected =>
                    {
                        var purchasedItem = purchasedItems
                            .First(x => x.Id == selected.OrderItemId);

                        return new ReturnRequestItem
                        {
                            OrderItemId = purchasedItem.Id,
                            ProductName = purchasedItem.ProductName,
                            VariantName = purchasedItem.VariantName,
                            UnitPrice = purchasedItem.Price,
                            PurchasedQuantity = purchasedItem.Quantity,
                            ReturnQuantity = selected.ReturnQuantity
                        };
                    }).ToList()
                };

                _dbContext.ReturnRequests.Add(returnRequest);

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<ReturnRequestResult>.Success(
                    new ReturnRequestResult
                    {
                        RequestCode = returnRequest.RequestCode,
                        Status = returnRequest.Status
                    });
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<ReturnRequestResult>.Fail(
                    "Yêu cầu đổi trả đã được gửi hoặc dữ liệu không thể lưu. Vui lòng tải lại trang.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
