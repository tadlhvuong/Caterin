using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.Common;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;
using Shared.Enums;
using Shared.Interfaces.Marketing;
using Shared.Requests.Marketing;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.Responses.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Marketing
{
    public class FlashSaleService : IFlashSaleService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<FlashSaleService> _logger;

        public FlashSaleService(AppDbContext context, ILogger<FlashSaleService> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static string GetFlashSaleStatus(DateTime startAt, DateTime endAt, DateTime now)
        {
            if (now < startAt)
                return "Upcoming";

            if (now >= endAt)
                return "Ended";

            return "Ongoing";
        }

        public async Task<ServiceResult<FlashSaleDataTableResponse>>
    GetDataTableAsync(
        FlashSaleDataTableRequest request,
        CancellationToken cancellationToken = default)
        {
            var now = CommonHelper.GetVietnamNow();
            // Query gốc: chỉ lấy Flash Sale chưa xóa.
            var query = _context.FlashSales
                .AsNoTracking()
                .Where(x => !x.IsDeleted);

            // Tổng số bản ghi trước khi lọc.
            var recordsTotal = await query.CountAsync(cancellationToken);

            // Lọc trạng thái công bố.
            if (request.HasProducts.HasValue)
            {
                query = request.HasProducts.Value
        ? query.Where(x => x.Items.Any())
        : query.Where(x => !x.Items.Any());
            }

            // Lọc trạng thái thời gian.
            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                switch (request.Status.Trim())
                {
                    case "Upcoming":
                        query = query.Where(x => x.StartAt > now);
                        break;

                    case "Ongoing":
                        query = query.Where(
                            x => x.StartAt <= now && x.EndAt > now);
                        break;

                    case "Ended":
                        query = query.Where(x => x.EndAt <= now);
                        break;
                }
            }

            // Tìm kiếm.
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var keyword = $"%{request.Search.Trim()}%";

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, keyword));
            }

            // Tổng số bản ghi sau khi lọc.
            var recordsFiltered = await query.CountAsync(cancellationToken);

            // Sắp xếp.
            var isDescending = string.Equals(
                request.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

            query = request.SortColumn?.Trim().ToLowerInvariant() switch
            {
                "name" => isDescending
                    ? query.OrderByDescending(x => x.Name).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.Name).ThenBy(x => x.Id),

                "startat" => isDescending
                    ? query.OrderByDescending(x => x.StartAt).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.StartAt).ThenBy(x => x.Id),

                "endat" => isDescending
                    ? query.OrderByDescending(x => x.EndAt).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.EndAt).ThenBy(x => x.Id),

                "ispublished" => isDescending
                    ? query.OrderByDescending(x => x.IsPublished).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.IsPublished).ThenBy(x => x.Id),

                "createdat" => isDescending
                    ? query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),

                _ => query.OrderByDescending(x => x.CreatedAt)
                    .ThenBy(x => x.Id)
            };

            // Phân trang.
            var start = Math.Max(0, request.Start);
            var length = request.Length <= 0
                ? 10
                : Math.Min(request.Length, 100);

            var data = await query
                .Skip(start)
                .Take(length)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.StartAt,
                    x.EndAt,
                    x.IsPublished,
                    x.CreatedAt,

                    TotalItems = x.Items.Count(),

                    TotalQuantity = x.Items
                        .Sum(i => (int?)i.QuantityLimit) ?? 0,

                    SoldQuantity = x.Items
                        .Sum(i => (int?)i.SoldQuantity) ?? 0
                })
                .ToListAsync(cancellationToken);

            // Mapping Response.
            var response = new FlashSaleDataTableResponse
            {
                Draw = request.Draw,
                RecordsTotal = recordsTotal,
                RecordsFiltered = recordsFiltered,

                Data = data.Select(x => new FlashSaleDataTableItemResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    StartAt = x.StartAt,
                    EndAt = x.EndAt,
                    IsPublished = x.IsPublished,
                    CreatedAt = x.CreatedAt,

                    Status = GetFlashSaleStatus(
                        x.StartAt,
                        x.EndAt,
                        now),
                    CanEdit = now < x.StartAt,
                    CanDelete = now < x.StartAt,
                    TotalItems = x.TotalItems,
                    TotalQuantity = x.TotalQuantity,
                    SoldQuantity = x.SoldQuantity
                }).ToList()
            };

            return ServiceResult<FlashSaleDataTableResponse>.Success(response);
        }



        public async Task<ServiceResult<FlashSaleDetailResponse>>
            GetByIdAsync(
                int id,
                CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult<FlashSaleDetailResponse>.Fail(
                    "Chương trình Flash Sale không hợp lệ.");
            }

            var now = CommonHelper.GetVietnamNow();

            var flashSale = await _context.FlashSales
                .AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Description,
                    x.StartAt,
                    x.EndAt,
                    x.IsPublished,

                    Items = x.Items.Select(i => new
                    {
                        i.Id,

                        ProductId = i.ProductVariant.ProductId,
                        i.ProductVariantId,

                        ProductName = i.ProductVariant.Product.Name,
                        VariantName = i.ProductVariant.Name,
                        Sku = i.ProductVariant.Sku,

                        OriginalPrice = i.ProductVariant.Price,

                        i.SalePrice,
                        i.QuantityLimit,
                        i.SoldQuantity,
                        i.ReservedQuantity,
                        i.IsActive,

                        // OrderLimit dùng chung cho tất cả Variant của Product.
                        OrderLimit = _context.FlashSaleProducts
                            .Where(p =>
                                p.EventId == i.EventId &&
                                p.ProductId == i.ProductVariant.ProductId)
                            .Select(p => (int?)p.OrderLimit)
                            .FirstOrDefault(),

                        // Tồn kho khả dụng tại kho chính.
                        StockQuantity = _context.InventoryStocks
                            .Where(s =>
                                s.ProductVariantId == i.ProductVariantId &&
                                s.WarehouseId == WarehouseConstants.MainWarehouseId)
                            .Select(s =>
                                (int?)(s.AvailableQuantity - s.ReservedQuantity))
                            .Sum() ?? 0,

                        // Ưu tiên ảnh Variant, fallback ảnh Product.
                        ImagePath =
                            _context.ProductVariantMedias
                                .Where(m => m.ProductVariantId == i.ProductVariantId)
                                .OrderBy(m => m.DisplayOrder)
                                .Select(m => m.MediaFile.StoragePath)
                                .FirstOrDefault()
                            ??
                            _context.ProductMedias
                                .Where(m => m.ProductId == i.ProductVariant.ProductId)
                                .OrderByDescending(m => m.IsPrimary)
                                .ThenBy(m => m.DisplayOrder)
                                .Select(m => m.MediaFile.StoragePath)
                                .FirstOrDefault()
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (flashSale == null)
            {
                return ServiceResult<FlashSaleDetailResponse>.Fail(
                    "Không tìm thấy chương trình Flash Sale.");
            }

            var response = new FlashSaleDetailResponse
            {
                Id = flashSale.Id,
                Name = flashSale.Name,
                Description = flashSale.Description,
                StartAt = flashSale.StartAt,
                EndAt = flashSale.EndAt,
                IsPublished = flashSale.IsPublished,
                CanEdit = now < flashSale.StartAt,
                CanDelete = now < flashSale.StartAt,
                Status = GetFlashSaleStatus(
                    flashSale.StartAt,
                    flashSale.EndAt,
                    now),

                Items = flashSale.Items.Select(i =>
                    new FlashSaleItemResponse
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        ProductVariantId = i.ProductVariantId,

                        ProductName = i.ProductName,
                        VariantName = i.VariantName,
                        Sku = i.Sku,
                        ImageUrl = GetUploadUrl(i.ImagePath),

                        OriginalPrice = i.OriginalPrice,
                        SalePrice = i.SalePrice,

                        QuantityLimit = i.QuantityLimit,
                        SoldQuantity = i.SoldQuantity,
                        ReservedQuantity = i.ReservedQuantity,

                        AvailableQuantity = i.QuantityLimit
                            - i.SoldQuantity
                            - i.ReservedQuantity,

                        OrderLimit = i.OrderLimit,
                        IsActive = i.IsActive,
                        StockQuantity = i.StockQuantity
                    }).ToList()
            };

            return ServiceResult<FlashSaleDetailResponse>.Success(response);
        }


        public async Task<ServiceResult<int>> CreateAsync(
     FlashSaleCreateRequest request,
     CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return ServiceResult<int>.Fail(
                    "Tên chương trình Flash Sale không được để trống.");
            }

            var timeResult = await GetFlashSaleTimeRangeAsync(
                request.Date,
                request.TimeSlotId,
                cancellationToken);

            if (timeResult.Error != null)
            {
                return ServiceResult<int>.Fail(timeResult.Error);
            }

            var startAt = timeResult.StartAt!.Value;
            var endAt = timeResult.EndAt!.Value;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa lịch chung để tránh tạo trùng đồng thời.
                await LockFlashSaleScheduleAsync(cancellationToken);

                // Giờ Việt Nam dùng cho kiểm tra lịch nghiệp vụ.
                var now = CommonHelper.GetVietnamNow();

                // UTC dùng cho thời gian ghi nhận hệ thống.
                var nowUtc = DateTime.UtcNow;

                if (startAt <= now)
                {
                    return ServiceResult<int>.Fail("Thời gian bắt đầu phải lớn hơn thời gian hiện tại.");
                }

                // Kiểm tra trùng lịch trên toàn bộ Flash Sale.
                // Bao gồm cả chương trình chưa công bố.
                var hasScheduleConflict = await _context.FlashSales
                    .AnyAsync(x =>
                        !x.IsDeleted &&
                        x.StartAt < endAt &&
                        x.EndAt > startAt,
                        cancellationToken);

                if (hasScheduleConflict)
                {
                    return ServiceResult<int>.Fail("Khung giờ này đã có chương trình Flash Sale khác.");
                }

                var flashSale = new FlashSale
                {
                    Name = request.Name.Trim(),
                    Description = request.Description?.Trim(),

                    TimeSlotId = request.TimeSlotId,

                    StartAt = startAt,
                    EndAt = endAt,

                    IsPublished = request.IsPublished,
                    IsDeleted = false,

                    CreatedAt = nowUtc
                };

                _context.FlashSales.Add(flashSale);
                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(flashSale.Id);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        public async Task<ServiceResult<bool>> UpdateAsync(
    FlashSaleUpdateRequest request,
    CancellationToken cancellationToken = default)
        {
            if (request.Id <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Thông tin chương trình Flash Sale không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return ServiceResult<bool>.Fail(
                    "Tên chương trình Flash Sale không được để trống.");
            }

            var timeResult = await GetFlashSaleTimeRangeAsync(
                request.Date,
                request.TimeSlotId,
                cancellationToken,
                flashSaleId: request.Id);

            if (timeResult.Error != null)
            {
                return ServiceResult<bool>.Fail(timeResult.Error);
            }

            var startAt = timeResult.StartAt!.Value;
            var endAt = timeResult.EndAt!.Value;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Luôn khóa lịch chung trước.
                await LockFlashSaleScheduleAsync(cancellationToken);

                // Khóa chương trình.
                await LockFlashSaleAsync(
                    request.Id,
                    cancellationToken);

                // Lấy danh sách Variant thuộc chương trình.
                var variantIds = await _context.FlashSaleItems
                    .AsNoTracking()
                    .Where(x => x.EventId == request.Id)
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(cancellationToken);

                // Khóa lần lượt các Variant theo thứ tự tăng dần.
                foreach (var variantId in variantIds)
                {
                    await LockFlashSaleVariantAsync(
                        variantId,
                        cancellationToken);
                }

                // Truy vấn lại chương trình sau khi đã khóa.
                var flashSale = await _context.FlashSales
                    .Include(x => x.Items)
                    .FirstOrDefaultAsync(
                        x => x.Id == request.Id && !x.IsDeleted,
                        cancellationToken);

                if (flashSale == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy chương trình Flash Sale.");
                }

                // Giờ Việt Nam dùng cho kiểm tra lịch nghiệp vụ.
                var now = CommonHelper.GetVietnamNow();

                // UTC dùng cho thời gian ghi nhận hệ thống.
                var nowUtc = DateTime.UtcNow;

                var hasTransactions = flashSale.Items.Any(x =>
                    x.SoldQuantity > 0 ||
                    x.ReservedQuantity > 0);

                var hasScheduleChanges =
                    flashSale.StartAt != startAt ||
                    flashSale.EndAt != endAt;

                // Không thay đổi lịch khi đã phát sinh giao dịch.
                if (hasTransactions && hasScheduleChanges)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể thay đổi thời gian chương trình đã phát sinh giao dịch.");
                }

                // Không thay đổi lịch sau khi chương trình đã bắt đầu.
                if (flashSale.StartAt <= now)
                {
                    return ServiceResult<bool>.Fail("Không thể chỉnh sửa chương trình Flash Sale đã bắt đầu.");
                }

                // Lịch mới phải nằm trong tương lai.
                if (hasScheduleChanges && startAt <= now)
                {
                    return ServiceResult<bool>.Fail(
                        "Thời gian bắt đầu phải lớn hơn thời gian hiện tại.");
                }

                // Kiểm tra lịch trùng với tất cả chương trình khác.
                // Không phụ thuộc sản phẩm hoặc trạng thái công bố.
                if (hasScheduleChanges)
                {
                    var hasScheduleConflict = await _context.FlashSales
                        .AnyAsync(x =>
                            x.Id != flashSale.Id &&
                            !x.IsDeleted &&
                            x.StartAt < endAt &&
                            x.EndAt > startAt,
                            cancellationToken);

                    if (hasScheduleConflict)
                    {
                        return ServiceResult<bool>.Fail(
                            "Khung giờ này đã có chương trình Flash Sale khác.");
                    }
                }

                // Không công bố chương trình đã bắt đầu hoặc kết thúc.
                if (!flashSale.IsPublished &&
                    request.IsPublished &&
                    (startAt <= now || endAt <= now))
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể công bố chương trình đã bắt đầu hoặc kết thúc.");
                }

                // Cập nhật thông tin.
                flashSale.Name = request.Name.Trim();
                flashSale.Description = request.Description?.Trim();

                flashSale.TimeSlotId = request.TimeSlotId;

                flashSale.StartAt = startAt;
                flashSale.EndAt = endAt;

                flashSale.IsPublished = request.IsPublished;
                flashSale.UpdatedAt = nowUtc;

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<bool>.Success(true);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        private async Task<(
      DateTime? StartAt,
      DateTime? EndAt,
      string? Error)> GetFlashSaleTimeRangeAsync(
      DateTime date,
      int timeSlotId,
      CancellationToken cancellationToken = default,
      int? flashSaleId = null)
        {
            if (date == default || timeSlotId <= 0)
            {
                return (null, null, "Ngày hoặc khung giờ không hợp lệ.");
            }

            // Lấy khung giờ được chọn.
            // Cho phép dùng khung giờ hiện tại của Flash Sale
            // kể cả khi khung giờ đó đã bị ngừng kích hoạt.
            var timeSlot = await _context.FlashSaleTimeSlots
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == timeSlotId &&
                    (
                        x.IsActive ||
                        (flashSaleId.HasValue &&
                         _context.FlashSales.Any(f =>
                             f.Id == flashSaleId.Value &&
                             !f.IsDeleted &&
                             f.TimeSlotId == x.Id))
                    ),
                    cancellationToken);

            if (timeSlot == null)
            {
                return (null, null,
                    "Khung giờ không tồn tại hoặc đã ngừng sử dụng.");
            }

            if (timeSlot.EndTime <= timeSlot.StartTime)
            {
                return (null, null, "Cấu hình khung giờ không hợp lệ.");
            }

            // Ghép ngày và giờ theo giờ Việt Nam.
            // Không chuyển sang UTC.
            var localDate = DateTime.SpecifyKind(
                date.Date,
                DateTimeKind.Unspecified);

            var startAt = DateTime.SpecifyKind(
                localDate.Add(timeSlot.StartTime.ToTimeSpan()),
                DateTimeKind.Unspecified);

            var endAt = DateTime.SpecifyKind(
                localDate.Add(timeSlot.EndTime.ToTimeSpan()),
                DateTimeKind.Unspecified);

            return (startAt, endAt, null);
        }

        private async Task LockFlashSaleScheduleAsync(
    CancellationToken cancellationToken = default)
        {
            var lockKey = "flash-sale-schedule:global";

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                cancellationToken);
        }
        public async Task<ServiceResult<int>> AddItemAsync(
            FlashSaleItemCreateRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.EventId <= 0 || request.ProductVariantId <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Thông tin chương trình hoặc biến thể không hợp lệ.");
            }

            if (request.OrderLimit.HasValue && request.OrderLimit <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Giới hạn đặt hàng phải lớn hơn 0.");
            }


            if (request.SalePrice <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Giá Flash Sale phải lớn hơn 0");
            }

            if (request.QuantityLimit <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Số lượng Flash Sale phải lớn hơn 0.");
            }
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa chương trình để đồng bộ với UpdateAsync và DeleteAsync.
                await LockFlashSaleAsync(
                    request.EventId,
                    cancellationToken);

                var flashSale = await _context.FlashSales
                    .FirstOrDefaultAsync(
                        x => x.Id == request.EventId && !x.IsDeleted,
                        cancellationToken);

                if (flashSale == null)
                {
                    return ServiceResult<int>.Fail(
                        "Không tìm thấy chương trình Flash Sale.");
                }

                // Khóa Variant để đồng bộ với Checkout và các thao tác khác.
                await LockFlashSaleVariantAsync(
                    request.ProductVariantId,
                    cancellationToken);

                var now = CommonHelper.GetVietnamNow();
                var nowUtc = DateTime.UtcNow;

                if (flashSale.StartAt <= now)
                {
                    return ServiceResult<int>.Fail(
                        "Không thể thêm sản phẩm vào chương trình đã bắt đầu.");
                }

                if (flashSale.EndAt <= flashSale.StartAt)
                {
                    return ServiceResult<int>.Fail(
                        "Thời gian chương trình không hợp lệ.");
                }

                var variant = await _context.ProductVariants
                    .AsNoTracking()
                    .Where(x =>
                        x.Id == request.ProductVariantId &&
                        x.IsActive &&
                        !x.Product.IsDeleted &&
                        x.Product.Status == ProductStatus.Active)
                    .Select(x => new
                    {
                        x.Id,
                        x.ProductId,
                        x.Price
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (variant == null)
                {
                    return ServiceResult<int>.Fail(
                        "Sản phẩm hoặc biến thể không tồn tại hoặc không còn kinh doanh.");
                }

                if (
                    request.SalePrice >= variant.Price)
                {
                    return ServiceResult<int>.Fail(
                        "Giá Flash Sale phải thấp hơn giá bán hiện tại.");
                }
                if (request.IsActive)
                {
                    var stockQuantity = await _context.InventoryStocks
                        .Where(s =>
                            s.ProductVariantId == variant.Id &&
                            s.WarehouseId == WarehouseConstants.MainWarehouseId)
                        .Select(s => (int?)(s.AvailableQuantity - s.ReservedQuantity))
                        .SumAsync(cancellationToken) ?? 0;

                    if (stockQuantity < request.QuantityLimit)
                    {
                        return ServiceResult<int>.Fail(
                            "Tồn kho khả dụng không đủ để kích hoạt biến thể Flash Sale.");
                    }
                }
                // Kiểm tra Variant đã tồn tại trong chương trình.
                var alreadyExists = await _context.FlashSaleItems
                    .AnyAsync(x =>
                        x.EventId == request.EventId &&
                        x.ProductVariantId == request.ProductVariantId,
                        cancellationToken);

                if (alreadyExists)
                {
                    return ServiceResult<int>.Fail(
                        "Biến thể đã tồn tại trong chương trình Flash Sale.");
                }

                // Kiểm tra lịch trùng với chương trình khác.
                var hasScheduleConflict = await _context.FlashSaleItems
                    .AnyAsync(x =>
                        x.ProductVariantId == request.ProductVariantId &&
                        x.EventId != request.EventId &&
                        !x.FlashSale.IsDeleted &&
                        x.FlashSale.StartAt < flashSale.EndAt &&
                        x.FlashSale.EndAt > flashSale.StartAt,
                        cancellationToken);

                if (hasScheduleConflict)
                {
                    return ServiceResult<int>.Fail(
                        "Biến thể đã tham gia một chương trình Flash Sale khác trong khoảng thời gian này.");
                }

                // Lấy hoặc tạo giới hạn đặt hàng chung của Product.
                var flashSaleProduct = await _context.FlashSaleProducts
                    .FirstOrDefaultAsync(x =>
                        x.EventId == request.EventId &&
                        x.ProductId == variant.ProductId,
                        cancellationToken);

                if (flashSaleProduct == null)
                {
                    flashSaleProduct = new FlashSaleProduct
                    {
                        EventId = request.EventId,
                        ProductId = variant.ProductId,
                        OrderLimit = request.OrderLimit,
                        CreatedAt = nowUtc
                    };

                    _context.FlashSaleProducts.Add(flashSaleProduct);
                }
                else if (flashSaleProduct.OrderLimit != request.OrderLimit)
                {
                    return ServiceResult<int>.Fail(
                        "Giới hạn đặt hàng của các biến thể thuộc cùng sản phẩm phải giống nhau.");
                }

                // Variant mới mặc định chưa kích hoạt.
                var item = new FlashSaleItem
                {
                    EventId = request.EventId,
                    ProductVariantId = request.ProductVariantId,
                    SalePrice = request.SalePrice,
                    QuantityLimit = request.QuantityLimit,
                    SoldQuantity = 0,
                    ReservedQuantity = 0,
                    IsActive = request.IsActive,
                    CreatedAt = nowUtc
                };

                _context.FlashSaleItems.Add(item);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(item.Id);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<ServiceResult<bool>> UpdateItemAsync(
            FlashSaleItemUpdateRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Id <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Sản phẩm trong chương trình Flash Sale không hợp lệ.");
            }

            // Lấy thông tin khóa ban đầu.
            var itemInfo = await _context.FlashSaleItems
                .AsNoTracking()
                .Where(x =>
                    x.Id == request.Id &&
                    !x.FlashSale.IsDeleted)
                .Select(x => new
                {
                    x.EventId,
                    x.ProductVariantId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (itemInfo == null)
            {
                return ServiceResult<bool>.Fail(
                    "Không tìm thấy sản phẩm trong chương trình Flash Sale.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa chương trình trước.
                await LockFlashSaleAsync(
                    itemInfo.EventId,
                    cancellationToken);

                // Khóa Variant.
                await LockFlashSaleVariantAsync(
                    itemInfo.ProductVariantId,
                    cancellationToken);

                // Truy vấn lại Item sau khi đã khóa.
                var item = await _context.FlashSaleItems
                    .Include(x => x.FlashSale)
                    .Include(x => x.ProductVariant)
                        .ThenInclude(x => x.Product)
                    .FirstOrDefaultAsync(
                        x => x.Id == request.Id &&
                             !x.FlashSale.IsDeleted,
                        cancellationToken);

                if (item == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy sản phẩm trong chương trình Flash Sale.");
                }

                var now = CommonHelper.GetVietnamNow();

                // Không cập nhật khi chương trình đã bắt đầu.
                if (item.FlashSale.StartAt <= now)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể cập nhật sản phẩm khi chương trình đã bắt đầu.");
                }

                // Kiểm tra số lượng.
                if (request.QuantityLimit <= 0)
                {
                    return ServiceResult<bool>.Fail(
                        "Số lượng Flash Sale phải lớn hơn 0.");
                }

                var committedQuantity =
                    item.SoldQuantity + item.ReservedQuantity;

                if (request.QuantityLimit < committedQuantity)
                {
                    return ServiceResult<bool>.Fail(
                        "Số lượng giới hạn không được nhỏ hơn số lượng đã bán và đang giữ chỗ.");
                }

                // Không đổi giá khi đã phát sinh giao dịch.
                if (committedQuantity > 0 &&
                    request.SalePrice != item.SalePrice)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể thay đổi giá Flash Sale khi đã phát sinh giao dịch.");
                }

                // Giá Flash Sale luôn phải hợp lệ.
                if (request.SalePrice <= 0 ||
                    request.SalePrice >= item.ProductVariant.Price)
                {
                    return ServiceResult<bool>.Fail(
                        "Giá Flash Sale phải lớn hơn 0 và thấp hơn giá bán hiện tại.");
                }

                // Chỉ kiểm tra điều kiện kinh doanh và tồn kho khi bật.
                if (request.IsActive)
                {
                    if (!item.ProductVariant.IsActive ||
                        item.ProductVariant.Product == null ||
                        item.ProductVariant.Product.IsDeleted ||
                        item.ProductVariant.Product.Status != ProductStatus.Active)
                    {
                        return ServiceResult<bool>.Fail(
                            "Sản phẩm hoặc biến thể không còn kinh doanh.");
                    }

                    // Tồn kho khả dụng tại kho chính.
                    var stockQuantity = await _context.InventoryStocks
                        .Where(x =>
                            x.ProductVariantId == item.ProductVariantId &&
                            x.WarehouseId == WarehouseConstants.MainWarehouseId)
                        .Select(x => (int?)(x.AvailableQuantity - x.ReservedQuantity))
                        .SumAsync(cancellationToken) ?? 0;

                    // Số lượng Flash Sale còn cần đáp ứng.
                    var remainingQuantity =
                        request.QuantityLimit - committedQuantity;

                    if (stockQuantity < remainingQuantity)
                    {
                        return ServiceResult<bool>.Fail(
                            $"Tồn kho không đủ. Còn có thể bán {stockQuantity:N0}, " +
                            $"nhưng Flash Sale cần thêm {remainingQuantity:N0}.");
                    }
                }

                // Cập nhật.
                item.SalePrice = request.SalePrice;
                item.QuantityLimit = request.QuantityLimit;
                item.IsActive = request.IsActive;

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<bool>.Success(true);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<ServiceResult<bool>> RemoveItemAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Sản phẩm trong chương trình Flash Sale không hợp lệ.");
            }

            // Lấy thông tin khóa ban đầu.
            var itemInfo = await _context.FlashSaleItems
                .AsNoTracking()
                .Where(x =>
                    x.Id == id &&
                    !x.FlashSale.IsDeleted)
                .Select(x => new
                {
                    x.EventId,
                    x.ProductVariantId,
                    ProductId = x.ProductVariant.ProductId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (itemInfo == null)
            {
                return ServiceResult<bool>.Fail(
                    "Không tìm thấy sản phẩm trong chương trình Flash Sale.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa chương trình trước.
                await LockFlashSaleAsync(
                    itemInfo.EventId,
                    cancellationToken);

                // Khóa Variant.
                await LockFlashSaleVariantAsync(
                    itemInfo.ProductVariantId,
                    cancellationToken);

                // Truy vấn lại Item sau khi đã khóa.
                var item = await _context.FlashSaleItems
                    .Include(x => x.FlashSale)
                    .FirstOrDefaultAsync(
                        x => x.Id == id &&
                             !x.FlashSale.IsDeleted,
                        cancellationToken);

                if (item == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy sản phẩm trong chương trình Flash Sale.");
                }

                var now = DateTime.UtcNow;

                // Không xóa sản phẩm khi chương trình đã bắt đầu.
                if (item.FlashSale.StartAt <= now)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể xóa sản phẩm khi chương trình đã bắt đầu.");
                }

                // Không xóa sản phẩm đã bán hoặc đang giữ chỗ.
                if (item.SoldQuantity > 0 ||
                    item.ReservedQuantity > 0)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể xóa sản phẩm đã phát sinh giao dịch hoặc đang được giữ chỗ.");
                }

                // Kiểm tra còn Variant nào khác của Product
                // trong cùng chương trình hay không.
                var hasOtherVariants = await _context.FlashSaleItems
                    .AnyAsync(x =>
                        x.Id != item.Id &&
                        x.EventId == itemInfo.EventId &&
                        x.ProductVariant.ProductId == itemInfo.ProductId,
                        cancellationToken);

                _context.FlashSaleItems.Remove(item);

                // Nếu đây là Variant cuối cùng thì xóa Product tương ứng.
                if (!hasOtherVariants)
                {
                    var flashSaleProduct = await _context.FlashSaleProducts
                        .FirstOrDefaultAsync(x =>
                            x.EventId == itemInfo.EventId &&
                            x.ProductId == itemInfo.ProductId,
                            cancellationToken);

                    if (flashSaleProduct != null)
                    {
                        _context.FlashSaleProducts.Remove(flashSaleProduct);
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<bool>.Success(true);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }


        private async Task LockFlashSaleVariantAsync(
    int productVariantId,
    CancellationToken cancellationToken)
        {
            var lockKey = $"flash-sale-variant:{productVariantId}";

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                cancellationToken);
        }
        private async Task LockFlashSaleAsync(
    int flashSaleId,
    CancellationToken cancellationToken = default)
        {
            var lockKey = $"flash-sale:{flashSaleId}";

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                cancellationToken);
        }
        public async Task<ServiceResult<bool>> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Chương trình Flash Sale không hợp lệ.");
            }
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                // Khóa chương trình trước.
                await LockFlashSaleAsync(
                    id,
                    cancellationToken);

                // Lấy danh sách Variant thuộc chương trình.
                var variantIds = await _context.FlashSaleItems
                    .AsNoTracking()
                    .Where(x => x.EventId == id)
                    .Select(x => x.ProductVariantId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(cancellationToken);

                // Khóa tất cả Variant theo thứ tự tăng dần.
                foreach (var variantId in variantIds)
                {
                    await LockFlashSaleVariantAsync(
                        variantId,
                        cancellationToken);
                }

                // Truy vấn lại chương trình sau khi đã khóa.
                var flashSale = await _context.FlashSales
                    .Include(x => x.Items)
                    .FirstOrDefaultAsync(
                        x => x.Id == id && !x.IsDeleted,
                        cancellationToken);

                if (flashSale == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy chương trình Flash Sale.");
                }

                var now = CommonHelper.GetVietnamNow();
                var nowUtc = DateTime.UtcNow;

                // Không xóa chương trình đã bắt đầu.
                if (flashSale.StartAt <= now)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể xóa chương trình Flash Sale đã bắt đầu.");
                }

                // Không xóa chương trình đã phát sinh giao dịch.
                var hasTransactions = flashSale.Items.Any(x =>
                    x.SoldQuantity > 0 ||
                    x.ReservedQuantity > 0);

                if (hasTransactions)
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể xóa chương trình đã phát sinh giao dịch hoặc đang có sản phẩm được giữ chỗ.");
                }

                // Xóa mềm.
                flashSale.IsDeleted = true;
                flashSale.IsPublished = false;
                flashSale.UpdatedAt = nowUtc;

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<bool>.Success(true);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private static string? GetUploadUrl(string? storagePath)
        {
            if (string.IsNullOrWhiteSpace(storagePath))
                return null;

            var path = storagePath.TrimStart('/');

            if (path.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                return "/" + path;

            return "/uploads/" + path;
        }

        public async Task<ServiceResult<FlashSaleVariantDataTableResponse>>
    GetAvailableVariantsAsync(
        FlashSaleVariantDataTableRequest request,
        CancellationToken cancellationToken = default)
        {
            if (request.FlashSaleId <= 0)
            {
                return ServiceResult<FlashSaleVariantDataTableResponse>.Fail(
                    "Chương trình Flash Sale không hợp lệ.");
            }

            if (request.ProductId <= 0)
            {
                return ServiceResult<FlashSaleVariantDataTableResponse>.Fail(
                    "Sản phẩm không hợp lệ.");
            }

            var now = CommonHelper.GetVietnamNow();
            var flashSaleExists = await _context.FlashSales
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == request.FlashSaleId &&
                    !x.IsDeleted &&
                    x.StartAt > now,
                    cancellationToken);

            if (!flashSaleExists)
            {
                return ServiceResult<FlashSaleVariantDataTableResponse>.Fail(
                    "Không tìm thấy chương trình hoặc chương trình đã bắt đầu.");
            }

            var query = _context.ProductVariants
    .AsNoTracking()
    .Where(x =>
        x.ProductId == request.ProductId &&
        x.IsActive &&
        !x.Product.IsDeleted &&
        x.Product.Status == ProductStatus.Active &&
        x.Price > 0 &&
        !_context.FlashSaleItems.Any(item =>
            item.EventId == request.FlashSaleId &&
            item.ProductVariantId == x.Id));

            var recordsTotal = await query.CountAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var keyword = request.Search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Product.Name, $"%{keyword}%") ||
                    EF.Functions.ILike(x.Name, $"%{keyword}%") ||
                    EF.Functions.ILike(x.Sku, $"%{keyword}%"));
            }

            var recordsFiltered = await query.CountAsync(cancellationToken);

            var sortColumn = request.SortColumn?.Trim().ToLowerInvariant();

            var sortDescending = string.Equals(
                request.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

            query = sortColumn switch
            {
                "productname" => sortDescending
                    ? query.OrderByDescending(x => x.Product.Name).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.Product.Name).ThenBy(x => x.Id),

                "variantname" => sortDescending
                    ? query.OrderByDescending(x => x.Name).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.Name).ThenBy(x => x.Id),

                "sku" => sortDescending
                    ? query.OrderByDescending(x => x.Sku).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.Sku).ThenBy(x => x.Id),

                "price" => sortDescending
                    ? query.OrderByDescending(x => x.Price).ThenBy(x => x.Id)
                    : query.OrderBy(x => x.Price).ThenBy(x => x.Id),

                _ => query.OrderBy(x => x.Product.Name)
                    .ThenBy(x => x.Name)
                    .ThenBy(x => x.Id)
            };

            var start = Math.Max(0, request.Start);

            var length = request.Length <= 0
                ? 10
                : Math.Min(request.Length, 100);

            var variants = await query
                .Skip(start)
                .Take(length)
                .Select(x => new
                {
                    x.Id,
                    ProductId = x.Product.Id,
                    ProductName = x.Product.Name,
                    VariantName = x.Name,
                    Sku = x.Sku,
                    OriginalPrice = x.Price,
                    StockQuantity = _context.InventoryStocks
    .Where(s =>
        s.ProductVariantId == x.Id &&
        s.WarehouseId == WarehouseConstants.MainWarehouseId)
    .Select(s =>
        (int?)(s.AvailableQuantity - s.ReservedQuantity))
    .Sum() ?? 0,
                    ImagePath =
                        _context.ProductVariantMedias
                            .Where(m => m.ProductVariantId == x.Id)
                            .OrderBy(m => m.DisplayOrder)
                            .Select(m => m.MediaFile.StoragePath)
                            .FirstOrDefault()
                        ??
                        _context.ProductMedias
                            .Where(m => m.ProductId == x.ProductId)
                            .OrderByDescending(m => m.IsPrimary)
                            .ThenBy(m => m.DisplayOrder)
                            .Select(m => m.MediaFile.StoragePath)
                            .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            var response = new FlashSaleVariantDataTableResponse
            {
                Draw = request.Draw,
                RecordsTotal = recordsTotal,
                RecordsFiltered = recordsFiltered,
                Data = variants.Select(x => new FlashSaleVariantDataTableItemResponse
                {
                    Id = x.Id,
                    ProductId = x.ProductId,
                    ProductName = x.ProductName,
                    VariantName = x.VariantName,
                    Sku = x.Sku,
                    OriginalPrice = x.OriginalPrice,
                    StockQuantity = x.StockQuantity,
                    ImageUrl = GetUploadUrl(x.ImagePath)
                }).ToList()
            };

            return ServiceResult<FlashSaleVariantDataTableResponse>.Success(response);
        }

        public async Task<ServiceResult<bool>> UpdateProductOrderLimitAsync(
            FlashSaleProductUpdateRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.EventId <= 0 || request.ProductId <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Thông tin chương trình hoặc sản phẩm không hợp lệ.");
            }

            if (request.OrderLimit.HasValue && request.OrderLimit <= 0)
            {
                return ServiceResult<bool>.Fail(
                    "Giới hạn đặt hàng phải lớn hơn 0.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                await LockFlashSaleAsync(
                    request.EventId,
                    cancellationToken);

                var flashSale = await _context.FlashSales
                    .FirstOrDefaultAsync(
                        x => x.Id == request.EventId && !x.IsDeleted,
                        cancellationToken);

                if (flashSale == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy chương trình Flash Sale.");
                }

                if (flashSale.StartAt <= CommonHelper.GetVietnamNow())
                {
                    return ServiceResult<bool>.Fail(
                        "Không thể cập nhật giới hạn đặt hàng khi chương trình đã bắt đầu.");
                }

                var flashSaleProduct = await _context.FlashSaleProducts
                    .FirstOrDefaultAsync(x =>
                        x.EventId == request.EventId &&
                        x.ProductId == request.ProductId,
                        cancellationToken);

                if (flashSaleProduct == null)
                {
                    return ServiceResult<bool>.Fail(
                        "Không tìm thấy sản phẩm trong chương trình Flash Sale.");
                }

                flashSaleProduct.OrderLimit = request.OrderLimit;

                var productValid = await _context.Products
    .AnyAsync(x =>
        x.Id == request.ProductId &&
        !x.IsDeleted &&
        x.Status == ProductStatus.Active,
        cancellationToken);

                if (!productValid)
                {
                    return ServiceResult<bool>.Fail(
                        "Sản phẩm không tồn tại hoặc không còn kinh doanh.");
                }

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<bool>.Success(true);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }


        public async Task<ServiceResult<List<FlashSaleTimeSlotResponse>>> GetAvailableTimeSlotsAsync(
            DateTime date,
            int? flashSaleId = null,
            CancellationToken cancellationToken = default)
        {
            if (date == default || (flashSaleId.HasValue && flashSaleId.Value <= 0))
            {
                return ServiceResult<List<FlashSaleTimeSlotResponse>>.Fail(
                    "Ngày hoặc thông tin chương trình không hợp lệ.");
            }

            // Kiểm tra chương trình nếu đang chỉnh sửa.
            if (flashSaleId.HasValue)
            {
                var exists = await _context.FlashSales
                    .AnyAsync(
                        x => x.Id == flashSaleId.Value && !x.IsDeleted,
                        cancellationToken);

                if (!exists)
                {
                    return ServiceResult<List<FlashSaleTimeSlotResponse>>.Fail(
                        "Không tìm thấy chương trình Flash Sale.");
                }
            }

            var localDate = DateTime.SpecifyKind(
                date.Date,
                DateTimeKind.Unspecified);

            // Đầu ngày và cuối ngày theo giờ Việt Nam.
            var dayStart = localDate;
            var dayEnd = dayStart.AddDays(1);

            // Lấy lịch đã được sử dụng trong ngày.
            var existingSchedules = await _context.FlashSales
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    (!flashSaleId.HasValue || x.Id != flashSaleId.Value) &&
                    x.StartAt < dayEnd &&
                    x.EndAt > dayStart)
                .Select(x => new
                {
                    x.StartAt,
                    x.EndAt
                })
                .ToListAsync(cancellationToken);

            // Lấy danh sách khung giờ đang hoạt động.
            var timeSlots = await _context.FlashSaleTimeSlots
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.StartTime)
                .ToListAsync(cancellationToken);

            var now = CommonHelper.GetVietnamNow();

            var result = new List<FlashSaleTimeSlotResponse>();

            foreach (var slot in timeSlots)
            {
                if (slot.EndTime <= slot.StartTime)
                    continue;

                var startAt = DateTime.SpecifyKind(
                    localDate.Add(slot.StartTime.ToTimeSpan()),
                    DateTimeKind.Unspecified);

                var endAt = DateTime.SpecifyKind(
                    localDate.Add(slot.EndTime.ToTimeSpan()),
                    DateTimeKind.Unspecified);

                // Không hiển thị khung giờ đã bắt đầu.
                if (startAt <= now)
                    continue;

                // Không hiển thị khung giờ bị chương trình khác chiếm.
                var isOccupied = existingSchedules.Any(x =>
                    x.StartAt < endAt &&
                    x.EndAt > startAt);

                if (isOccupied)
                    continue;

                result.Add(new FlashSaleTimeSlotResponse
                {
                    Id = slot.Id,
                    Name = slot.Name,
                    StartTime = slot.StartTime.ToString("HH:mm"),
                    EndTime = slot.EndTime.ToString("HH:mm"),
                    DisplayName = $"{slot.Name} ({slot.StartTime:HH:mm} - {slot.EndTime:HH:mm})"
                });
            }

            return ServiceResult<List<FlashSaleTimeSlotResponse>>.Success(result);
        }

    }
}
