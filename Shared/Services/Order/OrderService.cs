using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;
using Shared.Data.Entities.Order;
using Shared.Data.Entities.Payment;
using Shared.Data.Entities.Review;
using Shared.DTOs.Identity;
using Shared.DTOs.Order;
using Shared.DTOs.Payment;
using Shared.DTOs.Product;
using Shared.DTOs.Profile;
using Shared.DTOs.ReturnRequest;
using Shared.Enums;
using Shared.Enums.Marketing;
using Shared.Interfaces.Checkout;
using Shared.Interfaces.Core;
using Shared.Requests.Checkout;
using Shared.Requests.Order;
using Shared.Requests.Product.Review;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.AppSetting;
using System.Linq;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Services.Order
{
    public class OrderService : IOrderService
    {

        private readonly AppDbContext _dbContext;
        private readonly ICheckoutPricingService _checkoutPricingService;
        private readonly AppSettings  _appSettings;
        private readonly ILogger<OrderService> _logger;
        public OrderService(AppDbContext dbContext, ICheckoutPricingService checkoutPricingService,
            IOptions<AppSettings> appSettings, ILogger<OrderService> logger)
        {
            _dbContext = dbContext;
            _checkoutPricingService = checkoutPricingService;
            _appSettings = appSettings.Value;
            _logger = logger;
        }

        //ADMIN

        public async Task<PagedResult<OrderListItemResult>> GetOrdersAsync(
            OrderDataTableRequest request)
        {
            // 1. Query đơn hàng.
            var query = _dbContext.Orders
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            var totalCount = await query.CountAsync();

            // 2. Tìm kiếm.
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x =>
                    x.OrderCode.Contains(search));
            }

            // 3. Lọc trạng thái.
            if (request.OrderStatus.HasValue &&
                Enum.IsDefined((OrderStatus)request.OrderStatus.Value))
            {
                var status = (OrderStatus)request.OrderStatus.Value;

                query = query.Where(x => x.Status == status);
            }

            var filteredCount = await query.CountAsync();

            // 4. Sắp xếp.
            var sortColumn = request.SortColumn?.ToLowerInvariant();
            var isDescending = string.Equals(
                request.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

            query = sortColumn switch
            {
                "ordercode" => isDescending
                    ? query.OrderByDescending(x => x.OrderCode).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.OrderCode).ThenByDescending(x => x.Id),

                "status" => isDescending
                    ? query.OrderByDescending(x => x.Status).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.Status).ThenByDescending(x => x.Id),

                "totalamount" => isDescending
                    ? query.OrderByDescending(x => x.TotalAmount).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.TotalAmount).ThenByDescending(x => x.Id),

                "itemcount" => isDescending
                    ? query.OrderByDescending(x => x.Items.Count).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.Items.Count).ThenByDescending(x => x.Id),

                _ => isDescending
                    ? query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.CreatedAt).ThenByDescending(x => x.Id)
            };

            // 5. Giới hạn phân trang.
            var start = Math.Max(0, request.Start);
            var pageSize = Math.Clamp(request.Length, 1, 100);

            // 6. Lấy dữ liệu.
            var items = await query
                .Skip(start)
                .Take(pageSize)
                .Select(x => new OrderListItemResult
                {
                    Id = x.Id,
                    Order = x.OrderCode,
                    Date = x.CreatedAt,
                    Time = x.CreatedAt.ToString("HH:mm"),
                    Customer = x.User != null
                        ? x.User.UserName
                        : "Khách vãng lai",

                    Email = x.User != null
                        ? x.User.Email
                        : null,

                    Avatar = x.User != null
                        ? x.User.Avatar
                        : null,

                    PaymentStatus = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => (PaymentStatus?)p.Status)
                        .FirstOrDefault() ?? x.PaymentStatus,

                    Method = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.PaymentMethod != null
                            ? p.PaymentMethod.Name
                            : null)
                        .FirstOrDefault() ?? "Chưa xác định",

                    MethodNumber = "—",

                    Status = x.Status,
                    TotalAmount = x.TotalAmount,
                    ItemCount = x.Items.Count
                })
                .ToListAsync();

            return new PagedResult<OrderListItemResult>
            {
                Items = items,
                Page = start / pageSize + 1,
                PageSize = pageSize,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }

        public async Task<OrderDetailsDto?> GetDetailsAsync(
    int orderId,
    CancellationToken cancellationToken = default)
        {
            var order = await _dbContext.Orders
                .AsNoTracking()
                .Where(x => x.Id == orderId)
                .Select(x => new OrderDetailsDto
                {
                    Id = x.Id,
                    OrderCode = x.OrderCode,

                    Status = x.Status,

                    SubTotal = x.SubTotal,
                    DiscountAmount = x.DiscountAmount,
                    TotalAmount = x.TotalAmount,

                    CreatedAt = x.CreatedAt,

                    PaymentMethodId = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => (int?)p.PaymentMethodId)
                        .FirstOrDefault(),

                    PaymentStatus = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.Status)
                        .FirstOrDefault(),

                    PaymentMethodCode = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.PaymentMethod.Code)
                        .FirstOrDefault(),

                    PaymentMethod = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.PaymentMethod.Name)
                        .FirstOrDefault(),

                    PaymentMethodName = x.Payments
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.PaymentMethod.Name)
                        .FirstOrDefault(),

                    ShippingAddress = x.Address == null
                        ? null
                        : new OrderAddressDto
                        {
                            FullName = x.Address.ReceiverName,
                            Phone = x.Address.Phone,
                            Address = x.Address.AddressLine,
                            Ward = x.Address.Ward,
                            District = x.Address.District,
                            Province = x.Address.Province
                        },

                    Items = x.Items
                        .Select(i => new OrderItemDto
                        {
                            Id = i.Id,
                            ProductId = i.ProductId,
                            ProductVariantId = i.ProductVariantId,
                            ProductName = i.ProductName,
                            VariantName = i.VariantName,
                            ProductImage = i.ProductImage,
                            UnitPrice = i.Price,
                            Quantity = i.Quantity,
                            TotalPrice = i.Total
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (order == null)
                return null;

            order.CanPay =
                order.Status == OrderStatus.Pending &&
                order.PaymentStatus == PaymentStatus.Pending &&
                (
                    string.Equals(
                        order.PaymentMethodCode,
                        _appSettings.Payment.VnPayCode,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    string.Equals(
                        order.PaymentMethodCode,
                        _appSettings.Payment.BankTransferCode,
                        StringComparison.OrdinalIgnoreCase)
                );

            return order;
        }

        //CUSTOMER
        public async Task<PagedResult<OrderListItemResult>> GetMyOrdersAsync(
    string userId,
    string? keyword,
    OrderStatus? status,
    int page,
    int pageSize,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("UserId không hợp lệ.", nameof(userId));

            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);

            var query = _dbContext.Orders
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    !x.IsDeleted);

            // Tổng số đơn trước khi lọc
            var totalCount = await query.CountAsync(cancellationToken);

            // Tìm kiếm mã đơn hàng
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.OrderCode.Contains(keyword));
            }

            // Lọc trạng thái
            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            // Tổng số đơn sau khi lọc
            var filteredCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new OrderListItemResult
                {
                    Id = x.Id,
                    Order = x.OrderCode,
                    Date = x.CreatedAt.Date,
                    Time = x.CreatedAt.ToString("HH:mm"),
                    Customer = x.Address != null
                        ? x.Address.ReceiverName
                        : string.Empty,
                    Email = null,
                    Avatar = null,
                    PaymentStatus = x.PaymentStatus,
                    Status = x.Status,
                    Method = null,
                    MethodNumber = null,
                    TotalAmount = x.TotalAmount,
                    ItemCount = x.Items.Count()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<OrderListItemResult>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }

        public async Task<OrderDetailsDto?> GetDetailsByCodeAsync(
    string orderCode,
    string userId,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var order = await _dbContext.Orders
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Address)
                .Include(x => x.Items)
                    .ThenInclude(x => x.ProductVariant)
                .Include(x => x.Histories)
                .Include(x => x.Payments)
                    .ThenInclude(x => x.PaymentMethod)
                .FirstOrDefaultAsync(x =>
                    x.OrderCode == orderCode.Trim() &&
                    x.UserId == userId &&
                    !x.IsDeleted,
                    cancellationToken);

            if (order == null)
                return null;

            var payment = order.Payments
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            var paymentMethod = payment?.PaymentMethod;

            var model = new OrderDetailsDto
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                Status = order.Status,
                PaymentStatus = payment?.Status ?? order.PaymentStatus,

                PaymentMethodId = payment?.PaymentMethodId,
                PaymentMethodCode = paymentMethod?.Code,
                PaymentMethod = paymentMethod?.Name,
                PaymentMethodName = paymentMethod?.Name,

                SubTotal = order.SubTotal,
                ShippingFee = order.ShippingAmount,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt,

                ShippingAddress = order.Address == null
                    ? null
                    : new OrderAddressDto
                    {
                        FullName = order.Address.ReceiverName,
                        Phone = order.Address.Phone,
                        Address = order.Address.AddressLine,
                        Ward = order.Address.Ward,
                        District = order.Address.District,
                        Province = order.Address.Province
                    },

                Items = order.Items.Select(item => new OrderItemDto
                {
                    Id = item.Id,
                    ProductId = item.ProductVariant.ProductId,
                    ProductName = item.ProductName,
                    ProductImage = null,
                    UnitPrice = item.Price,
                    Quantity = item.Quantity,
                    TotalPrice = item.Total
                }).ToList()
            };

            model.CanPay =
                model.Status == OrderStatus.Pending &&
                model.PaymentStatus == PaymentStatus.Pending &&
                (
                    string.Equals(
                        model.PaymentMethodCode,
                        _appSettings.Payment.VnPayCode,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    string.Equals(
                        model.PaymentMethodCode,
                        _appSettings.Payment.BankTransferCode,
                        StringComparison.OrdinalIgnoreCase)
                );

            return model;
        }

        public async Task<ProductReviewViewModel?> GetProductReviewViewModelAsync(
    string orderCode,
    string userId,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var order = await _dbContext.Orders
                .AsNoTracking()
                .Include(x => x.Items)
                    .ThenInclude(x => x.ProductVariant)
                .FirstOrDefaultAsync(x =>
                    x.OrderCode == orderCode &&
                    x.UserId == userId &&
                    !x.IsDeleted &&
                    x.Status == OrderStatus.Completed,
                    cancellationToken);

            if (order == null || order.Items.Count == 0)
                return null;

            var orderItemIds = order.Items
                .Select(x => x.Id)
                .ToList();

            // Lấy các đánh giá đã tồn tại của những sản phẩm trong đơn
            var reviews = await _dbContext.ProductReviews
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    orderItemIds.Contains(x.OrderItemId))
                .Select(x => new
                {
                    x.OrderItemId,
                    x.Rating,
                    x.Title,
                    x.Content
                })
                .ToListAsync(cancellationToken);

            var reviewLookup = reviews.ToDictionary(
                x => x.OrderItemId);

            var model = new ProductReviewViewModel
            {
                OrderCode = order.OrderCode,
                OrderCreatedAt = order.CreatedAt,

                Items = order.Items
                    .Select(item =>
                    {
                        reviewLookup.TryGetValue(
                            item.Id,
                            out var review);

                        return new ProductReviewItemViewModel
                        {
                            OrderItemId = item.Id,
                            ProductId = item.ProductVariant.ProductId,
                            ProductName = item.ProductName,
                            VariantName = item.VariantName,
                            ImageUrl = null,
                            PurchasedQuantity = item.Quantity,

                            IsReviewed = review != null,
                            Rating = review?.Rating ?? 0,
                            Title = review?.Title,
                            Comment = review?.Content ?? string.Empty
                        };
                    })
                    .ToList()
            };

            return model;
        }

        public async Task<OrderDetailsDto?> GetTrackingAsync(
    string orderCode,
    string contact,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(contact))
            {
                return null;
            }

            orderCode = orderCode.Trim();
            contact = contact.Trim();

            var order = await _dbContext.Orders
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Address)
                .Include(x => x.Items)
                .Include(x => x.Histories)
                .Include(x => x.Payments)
                    .ThenInclude(x => x.PaymentMethod)
                .FirstOrDefaultAsync(x =>
                    x.OrderCode == orderCode &&
                    x.Address != null &&
                    x.Address.Phone == contact &&
                    !x.IsDeleted,
                    cancellationToken);

            if (order == null)
                return null;

            var payment = order.Payments
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            var paymentMethod = payment?.PaymentMethod;

            var model = new OrderDetailsDto
            {
                Id = order.Id,
                OrderCode = order.OrderCode,

                Status = order.Status,
                PaymentStatus = payment?.Status ?? order.PaymentStatus,

                PaymentMethodId = payment?.PaymentMethodId,
                PaymentMethodCode = paymentMethod?.Code,
                PaymentMethod = paymentMethod?.Name,
                PaymentMethodName = paymentMethod?.Name,

                SubTotal = order.SubTotal,
                ShippingFee = order.ShippingAmount,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,

                CreatedAt = order.CreatedAt,
                Note = order.Note,

                CarrierName = null,
                TrackingNumber = null,
                EstimatedDeliveryAt = null,

                ShippingAddress = new OrderAddressDto
                {
                    FullName = order.Address!.ReceiverName,
                    Phone = order.Address.Phone,
                    Address = order.Address.AddressLine,
                    Ward = order.Address.Ward,
                    District = order.Address.District,
                    Province = order.Address.Province
                },

                Items = order.Items.Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductVariantId = i.ProductVariantId,
                    ProductName = i.ProductName,
                    VariantName = i.VariantName,
                    ProductImage = i.ProductImage,
                    UnitPrice = i.Price,
                    Quantity = i.Quantity,
                    TotalPrice = i.Total
                }).ToList(),

                Histories = order.Histories
                    .OrderBy(x => x.CreatedAt)
                    .Select(x => new OrderHistoryDto
                    {
                        Status = x.Status,
                        Note = x.Note,
                        CreatedAt = x.CreatedAt
                    }).ToList()
            };

            model.CanPay =
                model.Status == OrderStatus.Pending &&
                model.PaymentStatus == PaymentStatus.Pending &&
                (
                    string.Equals(
                        model.PaymentMethodCode,
                        _appSettings.Payment.VnPayCode,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    string.Equals(
                        model.PaymentMethodCode,
                        _appSettings.Payment.BankTransferCode,
                        StringComparison.OrdinalIgnoreCase)
                );

            return model;
        }

        public async Task<ServiceResult> SubmitProductReviewsAsync(
    string orderCode,
    string userId,
    List<SubmitProductReviewRequest> reviews,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Fail(
                    "Thông tin đơn hàng không hợp lệ.");
            }

            if (reviews == null || reviews.Count == 0)
            {
                return ServiceResult.Fail(
                    "Vui lòng đánh giá ít nhất một sản phẩm.");
            }

            // Kiểm tra dữ liệu đầu vào
            if (reviews.Any(x =>
                x.OrderItemId <= 0 ||
                x.Rating < 1 ||
                x.Rating > 5 ||
                string.IsNullOrWhiteSpace(x.Comment) ||
                x.Comment.Trim().Length > 2000 ||
                (x.Title?.Trim().Length ?? 0) > 200))
            {
                return ServiceResult.Fail(
                    "Thông tin đánh giá không hợp lệ.");
            }

            // Không cho phép gửi trùng OrderItemId
            if (reviews.Select(x => x.OrderItemId).Distinct().Count()
                != reviews.Count)
            {
                return ServiceResult.Fail(
                    "Dữ liệu đánh giá bị trùng lặp.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa theo đơn hàng để tránh hai request đánh giá đồng thời.
                await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({$"product-review:{orderCode}:{userId}"}, 0))",
                    cancellationToken);

                // 1. Kiểm tra đơn hàng thuộc người dùng và đã hoàn thành
                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(x =>
                        x.OrderCode == orderCode &&
                        x.UserId == userId &&
                        !x.IsDeleted &&
                        x.Status == OrderStatus.Completed,
                        cancellationToken);

                if (order == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy đơn hàng hoặc đơn hàng chưa hoàn thành.");
                }

                var orderItemIds = reviews
                    .Select(x => x.OrderItemId)
                    .ToList();

                // 2. Lấy các sản phẩm thực tế thuộc đơn hàng
                var orderItems = await _dbContext.OrderItems
                    .Include(x => x.ProductVariant)
                    .Where(x =>
                        x.OrderId == order.Id &&
                        orderItemIds.Contains(x.Id))
                    .ToListAsync(cancellationToken);

                if (orderItems.Count != orderItemIds.Count)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Có sản phẩm không thuộc đơn hàng này.");
                }

                // 3. Kiểm tra đánh giá đã tồn tại
                var existingReviewIds = await _dbContext.ProductReviews
                    .Where(x =>
                        x.UserId == userId &&
                        orderItemIds.Contains(x.OrderItemId))
                    .Select(x => x.OrderItemId)
                    .ToListAsync(cancellationToken);

                if (existingReviewIds.Count > 0)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Một hoặc nhiều sản phẩm đã được đánh giá trước đó.");
                }

                // 4. Tạo đánh giá
                var now = DateTime.UtcNow;

                var orderItemLookup = orderItems.ToDictionary(x => x.Id);

                var productReviews = reviews.Select(item =>
                {
                    var orderItem = orderItemLookup[item.OrderItemId];

                    return new ProductReview
                    {
                        ProductId = orderItem.ProductVariant.ProductId,
                        OrderItemId = orderItem.Id,
                        UserId = userId,
                        Rating = item.Rating,
                        Title = string.IsNullOrWhiteSpace(item.Title)
                            ? null
                            : item.Title.Trim(),
                        Content = item.Comment.Trim(),
                        IsApproved = false,
                        IsVerifiedPurchase = true,
                        HelpfulCount = 0,
                        CreatedAt = now
                    };
                }).ToList();

                await _dbContext.ProductReviews.AddRangeAsync(
                    productReviews,
                    cancellationToken);

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success(
                    "Đánh giá sản phẩm thành công.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult.Fail(
                    "Không thể lưu đánh giá. Có thể sản phẩm đã được đánh giá trước đó.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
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

            var baseQuery = _dbContext.ReturnRequests
                .AsNoTracking()
                .Where(x => x.UserId == userId);

            // Thống kê tất cả yêu cầu, không phụ thuộc bộ lọc.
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
                model.StatusFilter = status;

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
        public async Task<OrderListViewModel> GetClientOrdersAsync(
    string userId,
    string? search,
    OrderStatus? status,
    int page = 1,
    int pageSize = 10,
    CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            search = search?.Trim();

            var query = _dbContext.Orders
                .AsNoTracking()
                .Where(o =>
                    o.UserId == userId &&
                    !o.IsDeleted);

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(o =>
                    o.OrderCode.Contains(search) ||
                    o.Items.Any(i => i.ProductName.Contains(search)));
            }

            // Filter status
            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            // Total records
            var totalRecords = await query.CountAsync(cancellationToken);

            // Get orders
            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new OrderListItemDto
                {
                    Id = o.Id,
                    OrderCode = o.OrderCode,
                    Status = o.Status,
                    PaymentStatus = o.PaymentStatus,
                    TotalAmount = o.TotalAmount,
                    CreatedAt = o.CreatedAt,

                    TotalQuantity = o.Items.Sum(i => (int?)i.Quantity) ?? 0,

                    FirstProductName = o.Items
                        .OrderBy(i => i.Id)
                        .Select(i => i.ProductName)
                        .FirstOrDefault(),

                    FirstProductImage = o.Items
                        .OrderBy(i => i.Id)
                        .Select(i => i.ProductImage)
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            return new OrderListViewModel
            {
                Orders = orders,
                Search = search,
                Status = status,
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };
        }
        public async Task<OrderDetailsDto?> GetMyOrderDetailsAsync(
    int id,
    string userId,
    CancellationToken cancellationToken = default)
        {
            var order = await _dbContext.Orders
                .AsNoTracking()
                .Include(o => o.Address)
                .Include(o => o.Items)
                .Include(o => o.Histories)
                .Include(o => o.Payments)
                .ThenInclude(p => p.PaymentMethod)
                .FirstOrDefaultAsync(o =>
                    o.Id == id &&
                    o.UserId == userId &&
                    !o.IsDeleted,
                    cancellationToken);

            if (order == null)
                return null;
            var payment = order.Payments
    .OrderByDescending(p => p.CreatedAt)
    .FirstOrDefault();
            var availablePaymentMethods = await _dbContext.PaymentMethods
    .AsNoTracking()
    .Where(p => p.IsActive)
    .OrderBy(p => p.Name)
    .Select(p => new PaymentMethodOptionDto
    {
        Id = p.Id,
        Name = p.Name,
        Code = p.Code
    })
    .ToListAsync(cancellationToken);
            var result =  new OrderDetailsDto
            {
                Id = order.Id,
                OrderCode = order.OrderCode,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                PaymentMethodId = payment?.PaymentMethodId,
                PaymentMethodName = payment?.PaymentMethod?.Name,
                PaymentMethodCode = payment?.PaymentMethod?.Code,
                AvailablePaymentMethods = availablePaymentMethods,
                SubTotal = order.SubTotal,
                ShippingFee = order.ShippingAmount,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,

                CreatedAt = order.CreatedAt,
                Note = order.Note,

                ShippingAddress = order.Address == null
                    ? null
                    : new OrderAddressDto
                    {
                        FullName = order.Address.ReceiverName,
                        Phone = order.Address.Phone,
                        Address = order.Address.AddressLine,
                        Ward = order.Address.Ward,
                        Province = order.Address.Province
                    },

                Items = order.Items
                    .Select(i => new OrderItemDto
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        ProductVariantId = i.ProductVariantId,
                        ProductName = i.ProductName,
                        VariantName = i.VariantName,
                        ProductImage = i.ProductImage,
                        UnitPrice = i.Price,
                        Quantity = i.Quantity,
                        TotalPrice = i.Total
                    })
                    .ToList(),

                Histories = order.Histories
                    .OrderBy(h => h.CreatedAt)
                    .Select(h => new OrderHistoryDto
                    {
                        Status = h.Status,
                        Note = h.Note,
                        CreatedAt = h.CreatedAt
                    })
                    .ToList()
            };
            return result;
        }


        public async Task<PaymentMethodOptionDto?> ChangePaymentMethodAsync(
            int orderId,
            string userId,
            int paymentMethodId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Khóa đơn hàng để tránh xử lý đồng thời.
                await AcquireAdvisoryLockAsync(
                    $"order:{orderId}",
                    cancellationToken);

                // 2. Kiểm tra quyền sở hữu và trạng thái Order.
                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(o =>
                        o.Id == orderId &&
                        o.UserId == userId &&
                        !o.IsDeleted,
                        cancellationToken);

                if (order == null ||
                    order.Status != OrderStatus.Pending ||
                    order.PaymentStatus != PaymentStatus.Pending)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }

                // 3. Lấy Payment duy nhất của Order.
                var payment = await _dbContext.Payments
                    .Include(p => p.PaymentMethod)
                    .Include(p => p.Transactions)
                    .SingleOrDefaultAsync(
                        p => p.OrderId == order.Id,
                        cancellationToken);

                if (payment == null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }

                // 4. Payment phải đang Pending.
                if (payment.Status != PaymentStatus.Pending)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }

                // 5. Nếu đã chọn phương thức hiện tại thì không cần cập nhật.
                if (payment.PaymentMethodId == paymentMethodId)
                {
                    if (payment.PaymentMethod == null)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return null;
                    }

                    await transaction.CommitAsync(cancellationToken);

                    return new PaymentMethodOptionDto
                    {
                        Id = payment.PaymentMethod.Id,
                        Name = payment.PaymentMethod.Name,
                        Code = payment.PaymentMethod.Code
                    };
                }

                // 6. Không cho đổi nếu đã phát sinh giao dịch.
                if (payment.PaidAt != null ||
                    !string.IsNullOrWhiteSpace(payment.TransactionCode) ||
                    payment.Transactions.Any())
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }

                // 7. Lấy phương thức thanh toán mới.
                var newMethod = await _dbContext.PaymentMethods
                    .FirstOrDefaultAsync(p =>
                        p.Id == paymentMethodId &&
                        p.IsActive,
                        cancellationToken);

                if (newMethod == null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }

                var oldMethodName =
                    payment.PaymentMethod?.Name ?? "Không xác định";

                var now = DateTime.UtcNow;

                // 8. Cập nhật Payment.
                payment.PaymentMethodId = newMethod.Id;

                // 9. Ghi lịch sử thay đổi phương thức.
                _dbContext.PaymentHistories.Add(new PaymentHistory
                {
                    OrderId = order.Id,
                    OldStatus = payment.Status,
                    NewStatus = payment.Status,
                    Note = $"Khách hàng đổi phương thức thanh toán từ {oldMethodName} sang {newMethod.Name}.",
                    CreatedBy = userId,
                    CreatedAt = now
                });

                order.UpdatedAt = now;

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return new PaymentMethodOptionDto
                {
                    Id = newMethod.Id,
                    Name = newMethod.Name,
                    Code = newMethod.Code
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi đổi phương thức thanh toán OrderId: {OrderId}, UserId: {UserId}",
                    orderId,
                    userId);

                return null;
            }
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
        private static string GetOrderStatusLabel(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "Chờ xác nhận",
                OrderStatus.Confirmed => "Đã xác nhận",
                OrderStatus.Processing => "Đang xử lý",
                OrderStatus.Shipping => "Đang giao hàng",
                OrderStatus.Completed => "Đã giao hàng",
                OrderStatus.Cancelled => "Đã hủy",
                OrderStatus.Returned => "Đã hoàn trả",
                _ => "Không xác định"
            };
        }


        public async Task<ServiceResult<int>> CreateAsync(
            CreateOrderRequest request,
            CancellationToken cancellationToken = default)
        {
            // 1. Kiểm tra request.
            if (request == null)
            {
                return ServiceResult<int>.Fail(
                    "Thông tin đặt hàng không hợp lệ.");
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return ServiceResult<int>.Fail(
                    "Giỏ hàng không có sản phẩm.");
            }

            if (request.Items.Count > 100)
            {
                return ServiceResult<int>.Fail(
                    "Giỏ hàng vượt quá số lượng sản phẩm cho phép.");
            }

            if (request.Items.Any(x =>
                x == null ||
                x.ProductVariantId <= 0 ||
                x.Quantity <= 0 ||
                x.Quantity > 999))
            {
                return ServiceResult<int>.Fail(
                    "Thông tin sản phẩm hoặc số lượng không hợp lệ.");
            }

            if (request.PaymentMethodId <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Vui lòng chọn phương thức thanh toán.");
            }

            var shippingAddress = request.ShippingAddress;

            if (shippingAddress == null ||
                string.IsNullOrWhiteSpace(shippingAddress.FullName) ||
                string.IsNullOrWhiteSpace(shippingAddress.Phone) ||
                string.IsNullOrWhiteSpace(shippingAddress.Address) ||
                string.IsNullOrWhiteSpace(shippingAddress.Ward) ||
                string.IsNullOrWhiteSpace(shippingAddress.Province) ||
                string.IsNullOrWhiteSpace(shippingAddress.ProvinceCode) ||
                string.IsNullOrWhiteSpace(shippingAddress.WardCode))
            {
                return ServiceResult<int>.Fail(
                    "Vui lòng cung cấp đầy đủ thông tin nhận hàng.");
            }

            // 2. Chuẩn hóa dữ liệu.
            shippingAddress.FullName = shippingAddress.FullName.Trim();
            shippingAddress.Phone = shippingAddress.Phone.Trim();
            shippingAddress.NotificationEmail = shippingAddress.NotificationEmail;
            shippingAddress.Address = shippingAddress.Address.Trim();
            shippingAddress.Ward = shippingAddress.Ward.Trim();
            shippingAddress.Province = shippingAddress.Province.Trim();

            request.Note = string.IsNullOrWhiteSpace(request.Note)
                ? null
                : request.Note.Trim();

            request.CouponCode = string.IsNullOrWhiteSpace(request.CouponCode)
                ? null
                : request.CouponCode.Trim();

            var now = CommonHelper.GetVietnamNow();
            var nowUtc = DateTime.UtcNow;

            // 3. Gom các variant trùng nhau.
            // Dùng long để tránh tràn số khi cộng Quantity.
            var groupedItems = request.Items
                .GroupBy(x => x.ProductVariantId)
                .Select(g => new
                {
                    ProductVariantId = g.Key,
                    Quantity = g.Sum(x => (long)x.Quantity)
                })
                .ToList();

            if (groupedItems.Any(x =>
                x.ProductVariantId <= 0 ||
                x.Quantity <= 0 ||
                x.Quantity > 999))
            {
                return ServiceResult<int>.Fail(
                    "Tổng số lượng sản phẩm không hợp lệ.");
            }

            var requestedItems = groupedItems
                .Select(x => new CheckoutPricingItemRequest
                {
                    ProductVariantId = x.ProductVariantId,
                    Quantity = (int)x.Quantity
                })
                .ToList();

            // 4. Mở transaction.
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);
            if (request.UpdateSavedShippingAddress)
            {
                if (string.IsNullOrWhiteSpace(request.UserId) ||
                    !request.SelectedShippingAddressId.HasValue)
                {
                    return await FailAsync("Không thể cập nhật địa chỉ giao hàng.");
                }

                var savedAddress = await _dbContext.ShippingAddresses
                    .FirstOrDefaultAsync(x =>
                        x.Id == request.SelectedShippingAddressId.Value &&
                        x.UserId == request.UserId,
                        cancellationToken);

                if (savedAddress == null)
                {
                    return await FailAsync("Địa chỉ giao hàng không tồn tại hoặc không thuộc tài khoản của bạn.");
                }

                savedAddress.RecipientName = shippingAddress.FullName;
                savedAddress.Phone = shippingAddress.Phone;
                savedAddress.AddressLine = shippingAddress.AddressLine
                    ?? shippingAddress.Address;

                savedAddress.ProvinceCode = shippingAddress.ProvinceCode ?? string.Empty;
                savedAddress.WardCode = shippingAddress.WardCode ?? string.Empty;
                savedAddress.Province = shippingAddress.Province ?? string.Empty;
                savedAddress.Ward = shippingAddress.Ward ?? string.Empty;
                savedAddress.UpdatedAt = DateTime.UtcNow;
            }
            // Dùng chung cho các nhánh thất bại bên trong transaction.
            async Task<ServiceResult<int>> FailAsync(string message)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(message);
            }

            try
            {
                // 5. Kiểm tra phương thức thanh toán.
                var paymentMethod = await _dbContext.PaymentMethods
      .AsNoTracking()
      .FirstOrDefaultAsync(
          x => x.Id == request.PaymentMethodId && x.IsActive,
          cancellationToken);

                if (paymentMethod == null)
                {
                    return await FailAsync(
                        "Phương thức thanh toán không hợp lệ hoặc đã ngừng hoạt động.");
                }

                var paymentMethodCode = paymentMethod.Code?.Trim();

                var supportedCodes = new[]
                {
    _appSettings.Payment.CashOnDeliveryCode,
    _appSettings.Payment.BankTransferCode,
    _appSettings.Payment.VnPayCode,
    _appSettings.Payment.MomoCode
};

                if (string.IsNullOrWhiteSpace(paymentMethodCode) ||
                    !supportedCodes.Any(code =>
                        !string.IsNullOrWhiteSpace(code) &&
                        string.Equals(
                            code.Trim(),
                            paymentMethodCode,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    return await FailAsync(
                        "Phương thức thanh toán hiện chưa được hỗ trợ.");
                }

                var isCod = string.Equals(
                    paymentMethodCode,
                    _appSettings.Payment.CashOnDeliveryCode,
                    StringComparison.OrdinalIgnoreCase);

                // 6. Chuẩn bị request tính giá.
                var pricingRequest = new CheckoutPricingRequest
                {
                    ShippingMethodId = request.ShippingMethodId,
                    ProvinceCode = shippingAddress.ProvinceCode,
                    CouponCode = request.CouponCode,
                    Items = requestedItems
                };

                var productVariantIds = requestedItems
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                // 7. Khóa Coupon.
                if (!string.IsNullOrWhiteSpace(request.CouponCode))
                {
                    var couponCode = request.CouponCode.ToUpperInvariant();

                    await AcquireAdvisoryLockAsync(
                        $"coupon:{couponCode}",
                        cancellationToken);
                }

                // 8. Khóa các Promotion đang hoạt động.
                var activePromotionIds = await _dbContext.Promotions
                    .AsNoTracking()
                    .Where(x =>
                        x.IsPublished &&
                        !x.IsDeleted &&
                        x.StartAt <= now &&
                        x.EndAt > now)
                    .Select(x => x.Id)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(cancellationToken);

                foreach (var promotionId in activePromotionIds)
                {
                    await AcquireAdvisoryLockAsync(
                        $"promotion:{promotionId}",
                        cancellationToken);
                }

                // 9. Lấy Flash Sale đang hoạt động của các variant.
                var flashSaleKeys = await _dbContext.FlashSaleItems
                    .AsNoTracking()
                    .Where(x =>
                        productVariantIds.Contains(x.ProductVariantId) &&
                        x.IsActive &&
                        x.FlashSale.IsPublished &&
                        !x.FlashSale.IsDeleted &&
                        x.FlashSale.StartAt <= now &&
                        x.FlashSale.EndAt > now)
                    .Select(x => new
                    {
                        x.EventId,
                        x.ProductVariantId
                    })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var flashSaleEventIds = flashSaleKeys
                    .Select(x => x.EventId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                // 10. Khóa Flash Sale theo EventId.
                foreach (var eventId in flashSaleEventIds)
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale:{eventId}",
                        cancellationToken);
                }

                // 11. Khóa Flash Sale theo VariantId.
                foreach (var variantId in flashSaleKeys
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x))
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale-variant:{variantId}",
                        cancellationToken);
                }

                // 12. Khóa giới hạn mua theo tài khoản.
                if (!string.IsNullOrWhiteSpace(request.UserId))
                {
                    foreach (var eventId in flashSaleEventIds)
                    {
                        await AcquireAdvisoryLockAsync(
                            $"flash-sale-customer:{eventId}:{request.UserId}",
                            cancellationToken);
                    }
                }

                // 13. Tính lại giá từ server.
                var pricingResult =
                    await _checkoutPricingService.CalculateAsync(
                        request.UserId,
                        pricingRequest,
                        cancellationToken);

                if (!pricingResult.Succeeded ||
                    pricingResult.Data == null)
                {
                    return await FailAsync(
                        pricingResult.Message ??
                        "Không thể tính giá đơn hàng.");
                }

                var pricing = pricingResult.Data;

                if (!pricing.CanCheckout)
                {
                    return await FailAsync(
                        pricing.Warnings.Count > 0
                            ? string.Join(" ", pricing.Warnings)
                            : "Một số sản phẩm hiện không thể đặt hàng.");
                }

                if (pricing.Items == null || pricing.Items.Count == 0)
                {
                    return await FailAsync(
                        "Không có sản phẩm hợp lệ để tạo đơn hàng.");
                }

                // Kiểm tra dữ liệu giá trả về.
                if (pricing.FinalAmount < 0 ||
                    pricing.Subtotal < 0 ||
                    pricing.ShippingFee < 0 ||
                    pricing.FinalShippingFee < 0 ||
                    pricing.TotalDiscount < 0)
                {
                    return await FailAsync(
                        "Thông tin tính giá đơn hàng không hợp lệ.");
                }

                // 14. Kiểm tra số lượng sản phẩm được tính giá.
                var pricedQuantities = pricing.Items
                    .Where(x => !x.IsGift)
                    .GroupBy(x => x.ProductVariantId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.Quantity));

                if (pricedQuantities.Count != requestedItems.Count)
                {
                    return await FailAsync(
                        "Danh sách sản phẩm Checkout đã thay đổi. Vui lòng kiểm tra lại.");
                }

                foreach (var item in requestedItems)
                {
                    if (!pricedQuantities.TryGetValue(
                            item.ProductVariantId,
                            out var pricedQuantity) ||
                        pricedQuantity != item.Quantity)
                    {
                        return await FailAsync(
                            "Số lượng sản phẩm đã thay đổi. Vui lòng kiểm tra lại giỏ hàng.");
                    }
                }

                // 15. Giữ quota Flash Sale.
                // FlashSaleId trong CheckoutPricingItemResponse hiện đang
                // mang giá trị EventId theo CalculateAsync.
                var flashSaleRequirements = pricing.Items
                    .Where(x =>
                        !x.IsGift &&
                        x.FlashSaleId.HasValue &&
                        x.FlashSaleQuantity > 0)
                    .GroupBy(x => new
                    {
                        EventId = x.FlashSaleId!.Value,
                        x.ProductVariantId
                    })
                    .Select(g => new
                    {
                        g.Key.EventId,
                        g.Key.ProductVariantId,
                        Quantity = g.Sum(x => x.FlashSaleQuantity)
                    })
                    .OrderBy(x => x.EventId)
                    .ThenBy(x => x.ProductVariantId)
                    .ToList();

                foreach (var item in flashSaleRequirements)
                {
                    var affectedRows = await _dbContext.FlashSaleItems
                        .Where(x =>
                            x.EventId == item.EventId &&
                            x.ProductVariantId == item.ProductVariantId &&
                            x.IsActive &&
                            x.FlashSale.IsPublished &&
                            !x.FlashSale.IsDeleted &&
                            x.FlashSale.StartAt <= now &&
                            x.FlashSale.EndAt > now &&
                            x.SoldQuantity +
                            x.ReservedQuantity +
                            item.Quantity <= x.QuantityLimit)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.ReservedQuantity,
                                x => x.ReservedQuantity + item.Quantity),
                            cancellationToken);

                    if (affectedRows != 1)
                    {
                        _logger.LogWarning(
                            "Không thể giữ quota Flash Sale. EventId: {EventId}, VariantId: {VariantId}, Rows: {Rows}",
                            item.EventId,
                            item.ProductVariantId,
                            affectedRows);

                        return await FailAsync(
                            "Số lượng Flash Sale vừa thay đổi. Vui lòng kiểm tra lại đơn hàng.");
                    }
                }

                // 16. Gom số lượng cần giữ kho.
                // Bao gồm sản phẩm mua và quà tặng.
                var warehouseId = WarehouseConstants.MainWarehouseId;

                var stockRequirements = pricing.Items
                    .GroupBy(x => x.ProductVariantId)
                    .Select(g => new
                    {
                        ProductVariantId = g.Key,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .OrderBy(x => x.ProductVariantId)
                    .ToList();

                // 17. Giữ tồn kho bằng UPDATE có điều kiện.
                foreach (var item in stockRequirements)
                {
                    if (item.ProductVariantId <= 0 || item.Quantity <= 0)
                    {
                        return await FailAsync(
                            "Thông tin tồn kho sản phẩm không hợp lệ.");
                    }

                    var affectedRows = await _dbContext.InventoryStocks
                        .Where(x =>
                            x.ProductVariantId == item.ProductVariantId &&
                            x.WarehouseId == warehouseId &&
                            x.AvailableQuantity - x.ReservedQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.ReservedQuantity,
                                x => x.ReservedQuantity + item.Quantity),
                            cancellationToken);

                    if (affectedRows != 1)
                    {
                        _logger.LogWarning(
                            "Không thể giữ tồn kho. VariantId: {VariantId}, Quantity: {Quantity}, Rows: {Rows}",
                            item.ProductVariantId,
                            item.Quantity,
                            affectedRows);

                        return await FailAsync(
                            "Một hoặc nhiều sản phẩm không còn đủ tồn kho.");
                    }
                }

                // 18. Kiểm tra Coupon được áp dụng.
                var appliedCoupon = pricing.AppliedDiscounts
                    .FirstOrDefault(x =>
                        string.Equals(
                            x.Type,
                            "Coupon",
                            StringComparison.OrdinalIgnoreCase));

                int? couponId = appliedCoupon?.ReferenceId;

                // 19. Tạo Order.
                var order = new OrderEntity
                {
                    OrderCode = await GenerateOrderCodeAsync(),
                    UserId = request.UserId,

                    CouponId = couponId,
                    CouponCode = couponId.HasValue
                        ? request.CouponCode
                        : null,

                    ShippingMethodId = pricing.ShippingMethodId,

                    Status = OrderStatus.Pending,
                    PaymentStatus = PaymentStatus.Pending,

                    SubTotal = pricing.Subtotal,

                    // Lưu phí vận chuyển gốc.
                    // DiscountAmount đã bao gồm giảm giá vận chuyển.
                    ShippingAmount = pricing.ShippingFee,
                    ShippingDiscount = pricing.ShippingDiscount,
                    FinalShippingAmount = pricing.FinalShippingFee,

                    DiscountAmount = pricing.TotalDiscount,
                    TotalAmount = pricing.FinalAmount,

                    Note = request.Note,

                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc,

                    Address = new OrderAddress
                    {
                        ReceiverName = shippingAddress.FullName,
                        Phone = shippingAddress.Phone,
                        AddressLine = shippingAddress.Address,
                        ProvinceCode = shippingAddress.ProvinceCode,
                        WardCode = shippingAddress.WardCode,
                        Ward = shippingAddress.Ward,
                        Province = shippingAddress.Province
                    }
                };

                // 20. Hàm phân bổ giảm giá theo tỷ trọng.
                (decimal First, decimal Second) AllocateDiscount(
                    decimal discount,
                    decimal firstBase,
                    decimal secondBase)
                {
                    var total = firstBase + secondBase;

                    if (discount <= 0 || total <= 0)
                    {
                        return (0m, 0m);
                    }

                    var first = Math.Round(
                        discount * firstBase / total,
                        2,
                        MidpointRounding.AwayFromZero);

                    first = Math.Clamp(first, 0m, firstBase);

                    var second = discount - first;

                    if (second > secondBase)
                    {
                        var excess = second - secondBase;

                        second = secondBase;
                        first += excess;
                    }

                    return (first, second);
                }

                // 21. Tạo OrderItem.
                foreach (var item in pricing.Items)
                {
                    if (item.ProductVariantId <= 0 ||
                        item.Quantity <= 0)
                    {
                        return await FailAsync(
                            "Thông tin sản phẩm trong Checkout không hợp lệ.");
                    }

                    // 21.1. Quà tặng.
                    if (item.IsGift)
                    {
                        if (item.PromotionId == null ||
                            item.GiftValue < 0)
                        {
                            return await FailAsync(
                                "Thông tin quà tặng không hợp lệ.");
                        }

                        order.Items.Add(new OrderItem
                        {
                            ProductVariantId = item.ProductVariantId,
                            WarehouseId = warehouseId,

                            FlashSaleId = null,
                            IsGift = true,
                            PromotionId = item.PromotionId,

                            ProductName = item.ProductName,
                            VariantName = item.VariantName,

                            Price = 0m,
                            Quantity = item.Quantity,
                            Total = 0m,

                            GiftValue = item.GiftValue,

                            FlashSaleDiscount = 0m,
                            PromotionDiscount = 0m,
                            CouponDiscount = 0m,

                            CreatedAt = nowUtc
                        });

                        continue;
                    }

                    // 21.2. Kiểm tra số lượng tách dòng.
                    if (item.FlashSaleQuantity < 0 ||
                        item.NormalPriceQuantity < 0 ||
                        item.FlashSaleQuantity + item.NormalPriceQuantity != item.Quantity)
                    {
                        return await FailAsync(
                            "Số lượng sản phẩm sau khi tính Flash Sale không hợp lệ.");
                    }

                    if (item.PromotionDiscount < 0 ||
                        item.CouponDiscount < 0 ||
                        item.FlashSaleDiscount < 0)
                    {
                        return await FailAsync(
                            "Thông tin giảm giá sản phẩm không hợp lệ.");
                    }

                    // 21.3. Tính giá trị trước Promotion và Coupon.
                    decimal flashSaleBase = 0m;
                    decimal normalBase = 0m;

                    if (item.FlashSaleQuantity > 0)
                    {
                        if (!item.FlashSalePrice.HasValue ||
                            !item.FlashSaleId.HasValue ||
                            item.FlashSalePrice.Value <= 0 ||
                            item.FlashSalePrice.Value >= item.OriginalPrice)
                        {
                            return await FailAsync(
                                "Thông tin giá Flash Sale không hợp lệ.");
                        }

                        flashSaleBase =
                            item.FlashSalePrice.Value *
                            item.FlashSaleQuantity;
                    }

                    if (item.NormalPriceQuantity > 0)
                    {
                        if (item.NormalUnitPrice <= 0)
                        {
                            return await FailAsync(
                                "Giá sản phẩm không hợp lệ.");
                        }

                        normalBase =
                            item.NormalUnitPrice *
                            item.NormalPriceQuantity;
                    }

                    var baseTotal = flashSaleBase + normalBase;

                    if (baseTotal <= 0 ||
                        item.PromotionDiscount + item.CouponDiscount > baseTotal)
                    {
                        return await FailAsync(
                            "Tổng giá trị giảm giá sản phẩm không hợp lệ.");
                    }

                    // 21.4. Phân bổ Promotion trước.
                    var promotionAllocation = AllocateDiscount(
                        item.PromotionDiscount,
                        flashSaleBase,
                        normalBase);

                    var flashSalePromotionDiscount =
                        promotionAllocation.First;

                    var normalPromotionDiscount =
                        promotionAllocation.Second;

                    // 21.5. Phân bổ Coupon trên giá trị sau Promotion.
                    var flashSaleAfterPromotion =
                        flashSaleBase - flashSalePromotionDiscount;

                    var normalAfterPromotion =
                        normalBase - normalPromotionDiscount;

                    var couponAllocation = AllocateDiscount(
                        item.CouponDiscount,
                        flashSaleAfterPromotion,
                        normalAfterPromotion);

                    var flashSaleCouponDiscount =
                        couponAllocation.First;

                    var normalCouponDiscount =
                        couponAllocation.Second;

                    // 21.6. Dòng Flash Sale.
                    if (item.FlashSaleQuantity > 0)
                    {
                        var flashSaleTotal =
                            flashSaleBase -
                            flashSalePromotionDiscount -
                            flashSaleCouponDiscount;

                        if (flashSaleTotal < 0)
                        {
                            return await FailAsync(
                                "Tổng tiền dòng Flash Sale không hợp lệ.");
                        }

                        order.Items.Add(new OrderItem
                        {
                            ProductVariantId = item.ProductVariantId,
                            WarehouseId = warehouseId,

                            FlashSaleId = item.FlashSaleId,
                            IsGift = false,
                            PromotionId = item.PromotionId,

                            ProductName = item.ProductName,
                            VariantName = item.VariantName,

                            Price = item.FlashSalePrice.Value,
                            Quantity = item.FlashSaleQuantity,
                            Total = flashSaleTotal,

                            GiftValue = 0m,

                            // Chỉ ghi nhận mức giảm Flash Sale.
                            // Không trừ lại vì Price đã là giá Flash Sale.
                            FlashSaleDiscount = item.FlashSaleDiscount,

                            PromotionDiscount = flashSalePromotionDiscount,
                            CouponDiscount = flashSaleCouponDiscount,

                            CreatedAt = nowUtc
                        });
                    }

                    // 21.7. Dòng giá thường.
                    if (item.NormalPriceQuantity > 0)
                    {
                        var normalTotal =
                            normalBase -
                            normalPromotionDiscount -
                            normalCouponDiscount;

                        if (normalTotal < 0)
                        {
                            return await FailAsync(
                                "Tổng tiền dòng sản phẩm giá thường không hợp lệ.");
                        }

                        order.Items.Add(new OrderItem
                        {
                            ProductVariantId = item.ProductVariantId,
                            WarehouseId = warehouseId,

                            FlashSaleId = null,
                            IsGift = false,
                            PromotionId = item.PromotionId,

                            ProductName = item.ProductName,
                            VariantName = item.VariantName,

                            Price = item.NormalUnitPrice,
                            Quantity = item.NormalPriceQuantity,
                            Total = normalTotal,

                            GiftValue = 0m,

                            FlashSaleDiscount = 0m,

                            PromotionDiscount = normalPromotionDiscount,
                            CouponDiscount = normalCouponDiscount,

                            CreatedAt = nowUtc
                        });
                    }
                }

                if (order.Items.Count == 0)
                {
                    return await FailAsync(
                        "Không có sản phẩm hợp lệ để tạo đơn hàng.");
                }

                // 22. Đối chiếu tổng tiền sản phẩm.
                // Quà tặng có FinalAmount = 0 nên vẫn có thể cộng toàn bộ Items.
                var orderItemsTotal = order.Items.Sum(x => x.Total);
                var expectedItemsTotal = pricing.Items.Sum(x => x.FinalAmount);

                if (Math.Abs(orderItemsTotal - expectedItemsTotal) > 0.01m)
                {
                    _logger.LogError(
                        "Order item total mismatch. OrderCode: {OrderCode}, Actual: {Actual}, Expected: {Expected}",
                        order.OrderCode,
                        orderItemsTotal,
                        expectedItemsTotal);

                    return await FailAsync(
                        "Tổng tiền sản phẩm không khớp với kết quả tính giá.");
                }

                // 23. Đối chiếu tổng thanh toán gồm phí vận chuyển sau giảm.
                var expectedOrderTotal =
                    orderItemsTotal + pricing.FinalShippingFee;

                if (Math.Abs(order.TotalAmount - expectedOrderTotal) > 0.01m)
                {
                    _logger.LogError(
                        "Order total mismatch. OrderCode: {OrderCode}, Actual: {Actual}, Expected: {Expected}",
                        order.OrderCode,
                        order.TotalAmount,
                        expectedOrderTotal);

                    return await FailAsync(
                        "Tổng tiền đơn hàng không hợp lệ.");
                }

                // 24. Ghi lịch sử trạng thái đơn hàng.
                order.Histories.Add(new OrderHistory
                {
                    Status = OrderStatus.Pending,
                    Note = "Đơn hàng được tạo.",
                    CreatedAt = nowUtc
                });

                _dbContext.Orders.Add(order);

                await _dbContext.SaveChangesAsync(cancellationToken);

                // 25. Tạo Payment.
                var payment = new Data.Entities.Payment.Payment
                {
                    OrderId = order.Id,
                    PaymentMethodId = paymentMethod.Id,
                    Status = PaymentStatus.Pending,
                    Amount = pricing.FinalAmount,
                    TransactionCode = null,
                    PaidAt = null,
                    CreatedAt = nowUtc
                };

                _dbContext.Payments.Add(payment);

                // 26. Ghi lịch sử thanh toán.
                _dbContext.PaymentHistories.Add(new PaymentHistory
                {
                    OrderId = order.Id,
                    OldStatus = null,
                    NewStatus = PaymentStatus.Pending,
                    Note = $"Khởi tạo thanh toán bằng phương thức {paymentMethod.Name}.",
                    CreatedAt = nowUtc
                });

                // 27. Ghi nhận CouponUsage và PromotionUsage.
                foreach (var discount in pricing.AppliedDiscounts)
                {
                    if (!discount.ReferenceId.HasValue)
                    {
                        continue;
                    }

                    if (string.Equals(
                        discount.Type,
                        "Coupon",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        _dbContext.CouponUsages.Add(new CouponUsage
                        {
                            CouponId = discount.ReferenceId.Value,
                            UserId = request.UserId,
                            OrderId = order.Id,
                            DiscountAmount = discount.DiscountAmount,
                            Status = CouponUsageStatus.Reserved,
                            UsedAt = nowUtc
                        });
                    }
                    else if (string.Equals(
                        discount.Type,
                        "Promotion",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        _dbContext.PromotionUsages.Add(new PromotionUsage
                        {
                            PromotionId = discount.ReferenceId.Value,
                            UserId = request.UserId,
                            OrderId = order.Id,
                            DiscountAmount = discount.DiscountAmount,
                            Status = PromotionUsageStatus.Reserved,
                            CreatedAt = nowUtc
                        });
                    }
                }

                // 28. Xóa giỏ hàng thành viên.
                // CalculateAsync hiện lấy toàn bộ CartItems của thành viên,
                // vì vậy đây là luồng Checkout toàn bộ giỏ hàng.
                if (!string.IsNullOrWhiteSpace(request.UserId))
                {
                    var cart = await _dbContext.Carts
                        .Include(x => x.CartItems)
                        .FirstOrDefaultAsync(
                            x => x.UserId == request.UserId,
                            cancellationToken);

                    if (cart != null && cart.CartItems.Count > 0)
                    {
                        _dbContext.CartItems.RemoveRange(cart.CartItems);
                    }
                }

                // 29. Lưu tất cả dữ liệu còn lại và commit.
                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(order.Id);
            }
            catch (OperationCanceledException)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(CancellationToken.None);

                _logger.LogError(
                    ex,
                    "Lỗi khi tạo đơn hàng cho UserId: {UserId}",
                    request.UserId);

                return ServiceResult<int>.Fail(
                    "Có lỗi xảy ra khi tạo đơn hàng.");
            }
        }

        public async Task<ServiceResult> UpdateAsync(
    int id,
    UpdateOrderRequest request,
    CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                return ServiceResult.Fail(
                    "Thông tin cập nhật không hợp lệ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Khóa đơn hàng.
                await AcquireAdvisoryLockAsync(
                    $"order:{id}",
                    cancellationToken);

                // 2. Lấy đơn hàng và địa chỉ.
                var order = await _dbContext.Orders
                    .Include(x => x.Address)
                    .FirstOrDefaultAsync(
                        x => x.Id == id,
                        cancellationToken);

                if (order == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy đơn hàng.");
                }

                // 3. Chỉ cho phép sửa trước khi đóng gói.
                if (order.Status != OrderStatus.Pending &&
                    order.Status != OrderStatus.Confirmed)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Chỉ được cập nhật thông tin đơn hàng khi đơn chưa đóng gói.");
                }

                // 4. Chỉ cập nhật địa chỉ giao hàng.
                if (request.ShippingAddress != null)
                {
                    if (string.IsNullOrWhiteSpace(
                            request.ShippingAddress.FullName) ||
                        string.IsNullOrWhiteSpace(
                            request.ShippingAddress.Phone) ||
                        string.IsNullOrWhiteSpace(
                            request.ShippingAddress.Address))
                    {
                        await transaction.RollbackAsync(cancellationToken);

                        return ServiceResult.Fail(
                            "Thông tin người nhận và địa chỉ giao hàng không hợp lệ.");
                    }

                    if (order.Address == null)
                    {
                        order.Address = new OrderAddress();
                    }

                    order.Address.ReceiverName =
                        request.ShippingAddress.FullName.Trim();

                    order.Address.Phone =
                        request.ShippingAddress.Phone.Trim();
                    order.Address.NotificationEmail = request.ShippingAddress.NotificationEmail;
                    order.Address.AddressLine =
                        request.ShippingAddress.Address.Trim();

                    order.Address.Ward =
                        request.ShippingAddress.Ward?.Trim();

                    order.Address.District =
                        request.ShippingAddress.District?.Trim();

                    order.Address.Province =
                        request.ShippingAddress.Province?.Trim();
                }

                order.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi cập nhật đơn hàng OrderId: {OrderId}",
                    id);

                return ServiceResult.Fail(
                    "Có lỗi xảy ra khi cập nhật đơn hàng.");
            }
        }

        public async Task<ServiceResult> ChangeStatusAsync(
     int id,
     OrderStatus status,
     string? note = null,
     CancellationToken cancellationToken = default)
        {
            if (status == OrderStatus.Cancelled)
            {
                return ServiceResult.Fail(
                    "Vui lòng sử dụng chức năng hủy đơn hàng.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Khóa đơn hàng.
                await AcquireAdvisoryLockAsync(
                    $"order:{id}",
                    cancellationToken);

                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(
                        x => x.Id == id,
                        cancellationToken);

                if (order == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy đơn hàng.");
                }

                // 2. Kiểm tra trạng thái hiện tại.
                if (order.Status == status)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Đơn hàng đang ở trạng thái này.");
                }

                // 3. Kiểm tra quy tắc chuyển trạng thái.
                if (!IsValidStatusTransition(order.Status, status))
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không thể chuyển sang trạng thái đơn hàng được chọn.");
                }

                // 4. Hoàn thành đơn hàng phải đảm bảo đã thanh toán.
                if (status == OrderStatus.Completed &&
                    order.PaymentStatus != PaymentStatus.Paid)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không thể hoàn thành đơn hàng khi chưa thanh toán.");
                }

                var now = DateTime.UtcNow;

                var oldStatus = order.Status;

                // 5. Cập nhật trạng thái.
                order.Status = status;
                order.UpdatedAt = now;

                // 6. Ghi lịch sử.
                _dbContext.OrderHistories.Add(new OrderHistory
                {
                    OrderId = order.Id,
                    Status = status,
                    Note = note,
                    CreatedAt = now
                });

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi cập nhật trạng thái đơn hàng OrderId: {OrderId}",
                    id);

                return ServiceResult.Fail(
                    "Có lỗi xảy ra khi cập nhật trạng thái đơn hàng.");
            }
        }


        public async Task<ServiceResult> CancelAsync(
            int orderId,
            string? note = null,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Khóa đơn hàng.
                await AcquireAdvisoryLockAsync(
                    $"order:{orderId}",
                    cancellationToken);

                var order = await _dbContext.Orders
                    .Include(x => x.Items)
                    .FirstOrDefaultAsync(
                        x => x.Id == orderId,
                        cancellationToken);

                if (order == null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult.Fail("Không tìm thấy đơn hàng.");
                }

                // 2. Kiểm tra trạng thái đơn hàng.
                if (order.Status == OrderStatus.Cancelled)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult.Fail("Đơn hàng đã được hủy.");
                }

                if (order.Status != OrderStatus.Pending &&
                    order.Status != OrderStatus.Confirmed &&
                    order.Status != OrderStatus.Processing)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Trạng thái đơn hàng hiện tại không thể hủy.");
                }

                // 3. Lấy và kiểm tra Payment.
                var payment = await _dbContext.Payments
                    .FirstOrDefaultAsync(
                        x => x.OrderId == order.Id,
                        cancellationToken);

                if (payment == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy thông tin thanh toán của đơn hàng.");
                }

                if (payment.Status == PaymentStatus.Paid ||
                    payment.Status == PaymentStatus.PartiallyRefunded ||
                    payment.Status == PaymentStatus.Refunded)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Đơn hàng đã thanh toán, vui lòng sử dụng chức năng hoàn tiền.");
                }

                if (payment.Status == PaymentStatus.Processing)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Giao dịch đang được xử lý, vui lòng chờ kết quả thanh toán trước khi hủy đơn hàng.");
                }

                if (payment.Status != PaymentStatus.Pending &&
                    payment.Status != PaymentStatus.Failed &&
                    payment.Status != PaymentStatus.Cancelled)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Trạng thái thanh toán hiện tại không thể hủy.");
                }

                var now = DateTime.UtcNow;
                var oldPaymentStatus = payment.Status;
                var oldOrderStatus = order.Status;

                // 4. Gom số lượng tồn kho cần giải phóng.
                var stockRequirements = order.Items
                    .GroupBy(x => new
                    {
                        x.ProductVariantId,
                        x.WarehouseId
                    })
                    .Select(g => new
                    {
                        g.Key.ProductVariantId,
                        g.Key.WarehouseId,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();

                // 5. Gom số lượng Flash Sale cần giải phóng.
                var flashSaleRequirements = order.Items
                    .Where(x =>
                        !x.IsGift &&
                        x.FlashSaleId.HasValue)
                    .GroupBy(x => new
                    {
                        EventId = x.FlashSaleId!.Value,
                        x.ProductVariantId
                    })
                    .Select(g => new
                    {
                        g.Key.EventId,
                        g.Key.ProductVariantId,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();

                // 6. Khóa Flash Sale theo thứ tự cố định.
                foreach (var eventId in flashSaleRequirements
                    .Select(x => x.EventId)
                    .Distinct()
                    .OrderBy(x => x))
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale:{eventId}",
                        cancellationToken);
                }

                foreach (var variantId in flashSaleRequirements
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x))
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale-variant:{variantId}",
                        cancellationToken);
                }

                // 7. Giải phóng tồn kho.
                foreach (var item in stockRequirements)
                {
                    var affectedRows = await _dbContext.InventoryStocks
                        .Where(x =>
                            x.ProductVariantId == item.ProductVariantId &&
                            x.WarehouseId == item.WarehouseId &&
                            x.ReservedQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.ReservedQuantity,
                                x => x.ReservedQuantity - item.Quantity),
                            cancellationToken);

                    if (affectedRows != 1)
                    {
                        await transaction.RollbackAsync(cancellationToken);

                        return ServiceResult.Fail(
                            "Không thể giải phóng số lượng tồn kho của đơn hàng.");
                    }
                }

                // 8. Giải phóng Flash Sale quota.
                foreach (var item in flashSaleRequirements)
                {
                    var affectedRows = await _dbContext.FlashSaleItems
                        .Where(x =>
                            x.EventId == item.EventId &&
                            x.ProductVariantId == item.ProductVariantId &&
                            x.ReservedQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.ReservedQuantity,
                                x => x.ReservedQuantity - item.Quantity),
                            cancellationToken);

                    if (affectedRows != 1)
                    {
                        await transaction.RollbackAsync(cancellationToken);

                        return ServiceResult.Fail(
                            "Không thể giải phóng số lượng Flash Sale của đơn hàng.");
                    }
                }

                // 9. Hủy CouponUsage đang giữ.
                await _dbContext.CouponUsages
                    .Where(x =>
                        x.OrderId == order.Id &&
                        x.Status == CouponUsageStatus.Reserved)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            x => x.Status,
                            CouponUsageStatus.Cancelled),
                        cancellationToken);

                // 10. Hủy PromotionUsage đang giữ.
                await _dbContext.PromotionUsages
                    .Where(x =>
                        x.OrderId == order.Id &&
                        x.Status == PromotionUsageStatus.Reserved)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(
                                x => x.Status,
                                PromotionUsageStatus.Cancelled)
                            .SetProperty(
                                x => x.CancelledAt,
                                now),
                        cancellationToken);

                // 11. Cập nhật Payment.
                if (payment.Status != PaymentStatus.Cancelled)
                {
                    payment.Status = PaymentStatus.Cancelled;

                    _dbContext.PaymentHistories.Add(new PaymentHistory
                    {
                        OrderId = order.Id,
                        OldStatus = oldPaymentStatus,
                        NewStatus = PaymentStatus.Cancelled,
                        Note = string.IsNullOrWhiteSpace(note)
                            ? "Thanh toán bị hủy do đơn hàng được hủy."
                            : note.Trim(),
                        CreatedAt = now
                    });
                }

                // 12. Cập nhật Order.
                order.Status = OrderStatus.Cancelled;
                order.PaymentStatus = PaymentStatus.Cancelled;
                order.UpdatedAt = now;

                // 13. Ghi lịch sử đơn hàng.
                _dbContext.OrderHistories.Add(new OrderHistory
                {
                    OrderId = order.Id,
                    Status = OrderStatus.Cancelled,
                    Note = string.IsNullOrWhiteSpace(note)
                        ? $"Đơn hàng được hủy từ trạng thái {oldOrderStatus}."
                        : note.Trim(),
                    CreatedAt = now
                });

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi hủy đơn hàng OrderId: {OrderId}",
                    orderId);

                return ServiceResult.Fail(
                    "Có lỗi xảy ra khi hủy đơn hàng.");
            }
        }


        public async Task<ServiceResult> DeleteAsync(
    int id,
    CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                await AcquireAdvisoryLockAsync(
                    $"order:{id}",
                    cancellationToken);

                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(
                        x => x.Id == id,
                        cancellationToken);

                if (order == null || order.IsDeleted)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy đơn hàng.");
                }

                // Chỉ cho phép ẩn đơn đã hủy.
                if (order.Status != OrderStatus.Cancelled)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Chỉ được xóa đơn hàng đã hủy.");
                }

                // Không cho ẩn đơn có thanh toán chưa được xử lý.
                if (order.PaymentStatus == PaymentStatus.Pending ||
                    order.PaymentStatus == PaymentStatus.Processing)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không thể xóa đơn hàng khi thanh toán chưa được xử lý.");
                }

                order.IsDeleted = true;
                order.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi xóa mềm đơn hàng OrderId: {OrderId}",
                    id);

                return ServiceResult.Fail(
                    "Có lỗi xảy ra khi xóa đơn hàng.");
            }
        }

        public async Task<ServiceResult> ChangePaymentStatusAsync(
    int orderId,
    PaymentStatus status,
    string? note = null,
    CancellationToken cancellationToken = default)
        {
            if (status != PaymentStatus.Paid)
            {
                return ServiceResult.Fail(
                    "Trạng thái thanh toán không được hỗ trợ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // 1. Khóa đơn hàng.
                await AcquireAdvisoryLockAsync(
                    $"order:{orderId}",
                    cancellationToken);

                var order = await _dbContext.Orders
                    .Include(x => x.Items)
                    .FirstOrDefaultAsync(
                        x => x.Id == orderId,
                        cancellationToken);

                if (order == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail("Không tìm thấy đơn hàng.");
                }

                // 2. Lấy Payment.
                var payment = await _dbContext.Payments
                    .FirstOrDefaultAsync(
                        x => x.OrderId == order.Id,
                        cancellationToken);

                if (payment == null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không tìm thấy thông tin thanh toán của đơn hàng.");
                }

                // 3. Kiểm tra tính đồng nhất trạng thái.
                if (order.PaymentStatus == PaymentStatus.Paid)
                {
                    if (payment.Status == PaymentStatus.Paid)
                    {
                        await transaction.CommitAsync(cancellationToken);
                        return ServiceResult.Success();
                    }

                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Trạng thái thanh toán không đồng nhất với đơn hàng.");
                }

                if (order.Status == OrderStatus.Cancelled)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Đơn hàng đã bị hủy, không thể xác nhận thanh toán.");
                }

                if (order.PaymentStatus != PaymentStatus.Pending &&
                    order.PaymentStatus != PaymentStatus.Processing)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Trạng thái thanh toán của đơn hàng không hợp lệ.");
                }

                if (payment.Status != PaymentStatus.Pending &&
                    payment.Status != PaymentStatus.Processing)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Giao dịch thanh toán không ở trạng thái có thể xác nhận.");
                }

                var oldStatus = payment.Status;
                var now = DateTime.UtcNow;

                // 4. Gom số lượng Flash Sale cần xác nhận.
                var flashSaleRequirements = order.Items
                    .Where(x =>
                        !x.IsGift &&
                        x.FlashSaleId.HasValue)
                    .GroupBy(x => new
                    {
                        EventId = x.FlashSaleId!.Value,
                        x.ProductVariantId
                    })
                    .Select(g => new
                    {
                        g.Key.EventId,
                        g.Key.ProductVariantId,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();

                // 5. Khóa Flash Sale theo thứ tự cố định.
                foreach (var eventId in flashSaleRequirements
                    .Select(x => x.EventId)
                    .Distinct()
                    .OrderBy(x => x))
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale:{eventId}",
                        cancellationToken);
                }

                foreach (var variantId in flashSaleRequirements
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x))
                {
                    await AcquireAdvisoryLockAsync(
                        $"flash-sale-variant:{variantId}",
                        cancellationToken);
                }

                // 6. Chuyển Flash Sale Reserved -> Sold.
                var flashSaleConfirmed =
                    await ConfirmFlashSaleQuantityAsync(
                        order,
                        cancellationToken);

                if (!flashSaleConfirmed)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult.Fail(
                        "Không thể xác nhận số lượng Flash Sale của đơn hàng.");
                }

                // 7. Chuyển CouponUsage Reserved -> Applied.
                await _dbContext.CouponUsages
                    .Where(x =>
                        x.OrderId == order.Id &&
                        x.Status == CouponUsageStatus.Reserved)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            x => x.Status,
                            CouponUsageStatus.Applied),
                        cancellationToken);

                // 8. Chuyển PromotionUsage Reserved -> Applied.
                await _dbContext.PromotionUsages
                    .Where(x =>
                        x.OrderId == order.Id &&
                        x.Status == PromotionUsageStatus.Reserved)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(
                                x => x.Status,
                                PromotionUsageStatus.Applied)
                            .SetProperty(
                                x => x.AppliedAt,
                                now),
                        cancellationToken);

                // 9. Cập nhật Payment.
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt = now;

                // 10. Cập nhật Order.
                order.PaymentStatus = PaymentStatus.Paid;
                order.UpdatedAt = now;

                // 11. Ghi lịch sử thanh toán.
                _dbContext.PaymentHistories.Add(new PaymentHistory
                {
                    OrderId = order.Id,
                    OldStatus = oldStatus,
                    NewStatus = PaymentStatus.Paid,
                    Note = string.IsNullOrWhiteSpace(note)
                        ? "Thanh toán thành công."
                        : note.Trim(),
                    CreatedAt = now
                });

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Lỗi cập nhật thanh toán cho OrderId: {OrderId}",
                    orderId);

                return ServiceResult.Fail(
                    "Có lỗi xảy ra khi cập nhật trạng thái thanh toán.");
            }
        }

        private async Task<string> GenerateOrderCodeAsync()
        {
            var prefix = $"ORD{DateTime.UtcNow:yyyyMM}";

            var lastCode = await _dbContext.Orders
                .Where(x => x.OrderCode.StartsWith(prefix))
                .OrderByDescending(x => x.Id)
                .Select(x => x.OrderCode)
                .FirstOrDefaultAsync();

            var sequence = 1;

            if (!string.IsNullOrEmpty(lastCode))
            {
                var numberPart = lastCode.Substring(prefix.Length);

                if (int.TryParse(numberPart, out var number))
                {
                    sequence = number + 1;
                }
            }

            return $"{prefix}{sequence:D4}";
        }
        private Task<decimal> CalculateShippingFeeAsync(
    CreateOrderRequest request)
        {
            return Task.FromResult(0m);
        }
        private Task<decimal> CalculateDiscountAsync(
    CreateOrderRequest request,
    decimal subTotal)
        {
            return Task.FromResult(0m);
        }
        private static bool IsValidStatusTransition(
     OrderStatus currentStatus,
     OrderStatus newStatus)
        {
            return currentStatus switch
            {
                OrderStatus.Pending =>
                    newStatus == OrderStatus.Confirmed,

                OrderStatus.Confirmed =>
                    newStatus == OrderStatus.Processing,

                OrderStatus.Processing =>
                    newStatus == OrderStatus.Packed,

                OrderStatus.Packed =>
                    newStatus == OrderStatus.Shipping,

                OrderStatus.Shipping =>
                    newStatus == OrderStatus.Completed,

                _ => false
            };
        }
        private async Task<bool> ConfirmFlashSaleQuantityAsync(
    OrderEntity order,
    CancellationToken cancellationToken = default)
        {
            var flashSaleItems = order.Items
                .Where(x =>
                    !x.IsGift &&
                    x.FlashSaleId.HasValue)
                .GroupBy(x => new
                {
                    EventId = x.FlashSaleId!.Value,
                    x.ProductVariantId
                })
                .Select(g => new
                {
                    g.Key.EventId,
                    g.Key.ProductVariantId,
                    Quantity = g.Sum(x => x.Quantity)
                })
                .OrderBy(x => x.EventId)
                .ThenBy(x => x.ProductVariantId)
                .ToList();

            foreach (var item in flashSaleItems)
            {
                var affectedRows = await _dbContext.FlashSaleItems
                    .Where(x =>
                        x.EventId == item.EventId &&
                        x.ProductVariantId == item.ProductVariantId &&
                        x.ReservedQuantity >= item.Quantity)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(
                                x => x.ReservedQuantity,
                                x => x.ReservedQuantity - item.Quantity)
                            .SetProperty(
                                x => x.SoldQuantity,
                                x => x.SoldQuantity + item.Quantity),
                        cancellationToken);

                if (affectedRows != 1)
                {
                    return false;
                }
            }

            return true;
        }

        private async Task AcquireAdvisoryLockAsync(
    string key,
    CancellationToken cancellationToken = default)
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
                cancellationToken);
        }

        private void SetPaymentActions(OrderDetailsDto model)
        {
            var isVnPay = string.Equals(
                model.PaymentMethodCode,
                _appSettings.Payment.VnPayCode,
                StringComparison.OrdinalIgnoreCase);

            var isBankTransfer = string.Equals(
                model.PaymentMethodCode,
                _appSettings.Payment.BankTransferCode,
                StringComparison.OrdinalIgnoreCase);

            var isPendingOrder = model.Status == OrderStatus.Pending;

            model.IsPaymentPaid =
                model.PaymentStatus == PaymentStatus.Paid;

            model.IsPaymentProcessing =
                model.PaymentStatus == PaymentStatus.Processing;

            model.CanRetryPayment =
                isPendingOrder &&
                !model.IsPaymentPaid &&
                !model.IsPaymentProcessing &&
                model.PaymentStatus == PaymentStatus.Failed &&
                isVnPay;

            model.CanPay =
                isPendingOrder &&
                model.PaymentStatus == PaymentStatus.Pending &&
                (isVnPay || isBankTransfer);
        }
    }
}
