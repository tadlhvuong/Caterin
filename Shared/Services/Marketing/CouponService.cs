using Microsoft.EntityFrameworkCore;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;
using Shared.Enums.Marketing;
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
    public sealed class CouponService : ICouponService
    {
        private readonly AppDbContext _context;

        public CouponService(AppDbContext context)
        {
            _context = context;
        }


        public async Task<ServiceResult<CouponDataTableResponse>> GetDataTableAsync(
            CouponDataTableRequest request,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            // Validate request.
            if (request.Status.HasValue &&
                !Enum.IsDefined(typeof(CouponStatus), request.Status.Value))
            {
                return ServiceResult<CouponDataTableResponse>.Fail(
                    "Trạng thái Coupon không hợp lệ.");
            }

            if (request.DiscountType.HasValue &&
                !Enum.IsDefined(typeof(CouponDiscountType), request.DiscountType.Value))
            {
                return ServiceResult<CouponDataTableResponse>.Fail(
                    "Loại giảm giá không hợp lệ.");
            }

            // Base query.
            var query = _context.Coupons
                .AsNoTracking()
                .Where(x => !x.IsDeleted);

            // Total records before filtering.
            var recordsTotal = await query.CountAsync(cancellationToken);

            // Search.
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var keyword = request.Search.Trim();

                query = query.Where(x =>
                    x.Code.Contains(keyword) ||
                    x.Name.Contains(keyword));
            }

            // Filter discount type.
            if (request.DiscountType.HasValue)
            {
                query = query.Where(x =>
                    x.DiscountType == request.DiscountType.Value);
            }

            // Filter publish status.
            if (request.IsPublished.HasValue)
            {
                query = query.Where(x =>
                    x.IsPublished == request.IsPublished.Value);
            }

            // Filter featured status.
            if (request.IsFeatured.HasValue)
            {
                query = query.Where(x =>
                    x.IsFeatured == request.IsFeatured.Value);
            }

            // Usage query: Applied + Reserved.
            var consumedUsageQuery = _context.CouponUsages
                .Where(x =>
                    x.Status == CouponUsageStatus.Applied ||
                    x.Status == CouponUsageStatus.Reserved);

            // Filter Coupon status.
            if (request.Status.HasValue)
            {
                switch (request.Status.Value)
                {
                    case CouponStatus.Draft:
                        query = query.Where(x => !x.IsPublished);
                        break;

                    case CouponStatus.Expired:
                        query = query.Where(x =>
                            x.IsPublished &&
                            x.EndAt <= now);
                        break;

                    case CouponStatus.Exhausted:
                        query = query.Where(x =>
                            x.IsPublished &&
                            x.EndAt > now &&
                            x.UsageLimit.HasValue &&
                            consumedUsageQuery.Count(u =>
                                u.CouponId == x.Id) >= x.UsageLimit.Value);
                        break;

                    case CouponStatus.Scheduled:
                        query = query.Where(x =>
                            x.IsPublished &&
                            x.StartAt > now &&
                            x.EndAt > now &&
                            (!x.UsageLimit.HasValue ||
                             consumedUsageQuery.Count(u =>
                                 u.CouponId == x.Id) < x.UsageLimit.Value));
                        break;

                    case CouponStatus.Active:
                        query = query.Where(x =>
                            x.IsPublished &&
                            x.StartAt <= now &&
                            x.EndAt > now &&
                            (!x.UsageLimit.HasValue ||
                             consumedUsageQuery.Count(u =>
                                 u.CouponId == x.Id) < x.UsageLimit.Value));
                        break;
                }
            }

            // Total records after filtering.
            var recordsFiltered = await query.CountAsync(cancellationToken);

            // Sorting.
            var descending = string.Equals(
                request.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

            query = request.SortColumn?.Trim().ToLowerInvariant() switch
            {
                "code" => descending
                    ? query.OrderByDescending(x => x.Code).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.Code).ThenBy(x => x.Id),

                "name" => descending
                    ? query.OrderByDescending(x => x.Name).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.Name).ThenBy(x => x.Id),

                "discounttype" => descending
                    ? query.OrderByDescending(x => x.DiscountType).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.DiscountType).ThenBy(x => x.Id),

                "discountvalue" => descending
                    ? query.OrderByDescending(x => x.DiscountValue).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.DiscountValue).ThenBy(x => x.Id),

                "startat" => descending
                    ? query.OrderByDescending(x => x.StartAt).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.StartAt).ThenBy(x => x.Id),

                "endat" => descending
                    ? query.OrderByDescending(x => x.EndAt).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.EndAt).ThenBy(x => x.Id),

                "usedcount" => descending
                    ? query.OrderByDescending(x =>
                        _context.CouponUsages.Count(u =>
                            u.CouponId == x.Id &&
                            u.Status == CouponUsageStatus.Applied))
                        .ThenByDescending(x => x.Id)
                    : query.OrderBy(x =>
                        _context.CouponUsages.Count(u =>
                            u.CouponId == x.Id &&
                            u.Status == CouponUsageStatus.Applied))
                        .ThenBy(x => x.Id),

                "sortorder" => descending
                    ? query.OrderByDescending(x => x.SortOrder).ThenByDescending(x => x.Id)
                    : query.OrderBy(x => x.SortOrder).ThenBy(x => x.Id),

                _ => query
                    .OrderBy(x => x.SortOrder)
                    .ThenByDescending(x => x.Id)
            };

            // Pagination.
            var start = Math.Max(0, request.Start);

            var length = request.Length <= 0
                ? 10
                : Math.Min(request.Length, 100);

            // Get current page.
            var coupons = await query
                .Skip(start)
                .Take(length)
                .Select(x => new
                {
                    x.Id,
                    x.Code,
                    x.Name,
                    x.DiscountType,
                    x.DiscountValue,
                    x.MaximumDiscountAmount,
                    x.MinimumOrderAmount,
                    x.StartAt,
                    x.EndAt,
                    x.UsageLimit,
                    x.IsPublished,
                    x.IsFeatured,
                    x.SortOrder,

                    // Successfully applied usages.
                    UsedCount = _context.CouponUsages.Count(u =>
                        u.CouponId == x.Id &&
                        u.Status == CouponUsageStatus.Applied),

                    // Applied + Reserved usages.
                    ConsumedCount = consumedUsageQuery.Count(u =>
                        u.CouponId == x.Id)
                })
                .ToListAsync(cancellationToken);

            // Map response.
            var data = coupons.Select(x => new CouponListResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                DiscountType = x.DiscountType,
                DiscountValue = x.DiscountValue,
                MaximumDiscountAmount = x.MaximumDiscountAmount,
                MinimumOrderAmount = x.MinimumOrderAmount,
                StartAt = x.StartAt,
                EndAt = x.EndAt,
                UsageLimit = x.UsageLimit,
                UsedCount = x.UsedCount,
                IsPublished = x.IsPublished,
                IsFeatured = x.IsFeatured,
                SortOrder = x.SortOrder,

                Status = CalculateStatus(
                    x.IsPublished,
                    x.StartAt,
                    x.EndAt,
                    x.UsageLimit,
                    x.ConsumedCount,
                    now)
            }).ToList();

            return ServiceResult<CouponDataTableResponse>.Success(
                new CouponDataTableResponse
                {
                    Draw = request.Draw,
                    RecordsTotal = recordsTotal,
                    RecordsFiltered = recordsFiltered,
                    Data = data
                });
        }


        public async Task<ServiceResult<int>> CreateAsync(
            CouponRequest request,
            CancellationToken cancellationToken = default)
        {
            var code = request.Code.Trim().ToUpperInvariant();
            var validationError = ValidateCouponRequest(request);

            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // Kiểm tra mã Coupon trùng.
                var codeExists = await _context.Coupons
    .AnyAsync(x =>
        x.Code.ToUpper() == code &&
        !x.IsDeleted,
        cancellationToken);

                if (codeExists)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult<int>.Fail(
                        "Mã Coupon đã tồn tại.");
                }

                // Kiểm tra Product và Category.
                var scopeResult = await ValidateScopeAsync(
                    request.ProductIds,
                    request.CategoryIds,
                    cancellationToken);

                if (scopeResult is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult<int>.Fail(scopeResult);
                }

                var coupon = new Coupon
                {
                    Code = code,
                    Name = request.Name.Trim(),
                    Description = request.Description?.Trim(),

                    DiscountType = request.DiscountType,
                    DiscountValue = request.DiscountValue,
                    MaximumDiscountAmount = request.MaximumDiscountAmount,
                    MinimumOrderAmount = request.MinimumOrderAmount,
                    MaximumShippingDiscount = request.MaximumShippingDiscount,

                    StartAt = ConvertToUtc(request.StartAt),
                    EndAt = ConvertToUtc(request.EndAt),

                    UsageLimit = request.UsageLimit,
                    UsageLimitPerUser = request.UsageLimitPerUser,

                    CanCombineWithPromotions = request.CanCombineWithPromotions,
                    IsPublished = request.IsPublished,
                    IsFeatured = request.IsFeatured,
                    SortOrder = request.SortOrder,

                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                SyncScope(coupon, request.ProductIds, request.CategoryIds);

                _context.Coupons.Add(coupon);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(
                    coupon.Id,
                    "Tạo Coupon thành công.");
            }
            catch (OperationCanceledException)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(
                    "Không thể lưu Coupon. Vui lòng kiểm tra dữ liệu.");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(
                    "Đã xảy ra lỗi khi tạo Coupon.");
            }
        }

        public async Task<ServiceResult<int>> UpdateAsync(
            CouponRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Id <= 0)
            {
                return ServiceResult<int>.Fail(
                    "Coupon không hợp lệ.");
            }

            var code = request.Code.Trim().ToUpperInvariant();
            var validationError = ValidateCouponRequest(request);

            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var coupon = await _context.Coupons
                    .Include(x => x.CouponProducts)
                    .Include(x => x.CouponCategories)
                    .FirstOrDefaultAsync(
                        x => x.Id == request.Id && !x.IsDeleted,
                        cancellationToken);

                if (coupon is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult<int>.Fail(
                        "Không tìm thấy Coupon.");
                }
                // Kiểm tra Coupon đã có lượt sử dụng hoặc đang được giữ chỗ.
                var hasUsage = await _context.CouponUsages
                    .AnyAsync(
                        x => x.CouponId == coupon.Id &&
                             (x.Status == CouponUsageStatus.Applied ||
                              x.Status == CouponUsageStatus.Reserved),
                        cancellationToken);

                if (hasUsage)
                {
                    var isCoreDataChanged =
                        coupon.Code != code ||
                        coupon.DiscountType != request.DiscountType ||
                        coupon.DiscountValue != request.DiscountValue ||
                        coupon.MaximumDiscountAmount != request.MaximumDiscountAmount ||
                        coupon.MaximumShippingDiscount != request.MaximumShippingDiscount ||
                        !coupon.CouponProducts
                            .Select(x => x.ProductId)
                            .OrderBy(x => x)
                            .SequenceEqual(request.ProductIds.Distinct().OrderBy(x => x)) ||
                        !coupon.CouponCategories
                            .Select(x => x.CategoryId)
                            .OrderBy(x => x)
                            .SequenceEqual(request.CategoryIds.Distinct().OrderBy(x => x));

                    if (isCoreDataChanged)
                    {
                        await transaction.RollbackAsync(cancellationToken);

                        return ServiceResult<int>.Fail(
                            "Không thể thay đổi mã, loại giảm giá, giá trị giảm hoặc phạm vi áp dụng vì Coupon đã có lượt sử dụng hoặc đang được giữ chỗ.");
                    }
                }
                // Kiểm tra mã trùng với Coupon khác.
                var codeExists = await _context.Coupons.AnyAsync(x =>
        x.Id != request.Id &&
        x.Code.ToUpper() == code &&
        !x.IsDeleted,
        cancellationToken);

                if (codeExists)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult<int>.Fail(
                        "Mã Coupon đã tồn tại.");
                }

                var scopeResult = await ValidateScopeAsync(
                    request.ProductIds,
                    request.CategoryIds,
                    cancellationToken);

                if (scopeResult is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return ServiceResult<int>.Fail(scopeResult);
                }
                var usageQuery = _context.CouponUsages
    .Where(x =>
        x.CouponId == coupon.Id &&
        (x.Status == CouponUsageStatus.Applied ||
         x.Status == CouponUsageStatus.Reserved));

                // Tổng lượt đã sử dụng hoặc đang giữ chỗ.
                var consumedCount = await usageQuery.CountAsync(cancellationToken);

                // Không cho giảm tổng giới hạn thấp hơn số lượt hiện tại.
                if (request.UsageLimit.HasValue &&
                    request.UsageLimit.Value < consumedCount)
                {
                    await transaction.RollbackAsync(CancellationToken.None);

                    return ServiceResult<int>.Fail(
                        "Giới hạn sử dụng không được nhỏ hơn số lượt đã sử dụng hoặc đang giữ chỗ.");
                }

                // Không cho giảm giới hạn mỗi người thấp hơn lượt sử dụng
                // hiện tại của bất kỳ người dùng nào.
                if (request.UsageLimitPerUser.HasValue)
                {
                    var exceedsPerUserLimit = await usageQuery
                        .GroupBy(x => x.UserId)
                        .AnyAsync(
                            group => group.Count() > request.UsageLimitPerUser.Value,
                            cancellationToken);

                    if (exceedsPerUserLimit)
                    {
                        await transaction.RollbackAsync(CancellationToken.None);

                        return ServiceResult<int>.Fail(
                            "Giới hạn sử dụng mỗi người không được nhỏ hơn số lượt người dùng đã sử dụng hoặc đang giữ chỗ.");
                    }
                }
                coupon.Code = code;
                coupon.Name = request.Name.Trim();
                coupon.Description = request.Description?.Trim();

                coupon.DiscountType = request.DiscountType;
                coupon.DiscountValue = request.DiscountValue;
                coupon.MaximumDiscountAmount = request.MaximumDiscountAmount;
                coupon.MinimumOrderAmount = request.MinimumOrderAmount;
                coupon.MaximumShippingDiscount = request.MaximumShippingDiscount;

                coupon.StartAt = ConvertToUtc(request.StartAt);
                coupon.EndAt = ConvertToUtc(request.EndAt);

                coupon.UsageLimit = request.UsageLimit;
                coupon.UsageLimitPerUser = request.UsageLimitPerUser;

                coupon.CanCombineWithPromotions = request.CanCombineWithPromotions;
                coupon.IsPublished = request.IsPublished;
                coupon.IsFeatured = request.IsFeatured;
                coupon.SortOrder = request.SortOrder;

                coupon.UpdatedAt = DateTime.UtcNow;

                // Đồng bộ lại Product và Category.
                SyncScope(
                    coupon,
                    request.ProductIds,
                    request.CategoryIds);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(
                    coupon.Id,
                    "Cập nhật Coupon thành công.");
            }
            catch (OperationCanceledException)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(
                    "Không thể cập nhật Coupon. Vui lòng kiểm tra dữ liệu.");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(
                    "Đã xảy ra lỗi khi cập nhật Coupon.");
            }
        }
        private static DateTime ConvertToUtc(DateTime value)
        {
            var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "SE Asia Standard Time"
                    : "Asia/Ho_Chi_Minh");

            return TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
                vietnamTimeZone);
        }
        private async Task<string?> ValidateScopeAsync(
            List<int> productIds,
            List<int> categoryIds,
            CancellationToken cancellationToken)
        {
            var distinctProductIds = productIds.Distinct().ToList();
            var distinctCategoryIds = categoryIds.Distinct().ToList();

            if (distinctProductIds.Any(x => x <= 0) ||
                distinctCategoryIds.Any(x => x <= 0))
            {
                return "Danh sách sản phẩm hoặc danh mục không hợp lệ.";
            }

            if (distinctProductIds.Count != 0)
            {
                var validProductCount = await _context.Products
                    .CountAsync(
                        x => distinctProductIds.Contains(x.Id) &&
                             !x.IsDeleted,
                        cancellationToken);

                if (validProductCount != distinctProductIds.Count)
                {
                    return "Một hoặc nhiều sản phẩm không tồn tại hoặc đã bị xóa.";
                }
            }

            if (distinctCategoryIds.Count != 0)
            {
                var validCategoryCount = await _context.ProductCategories
                    .CountAsync(
                        x => distinctCategoryIds.Contains(x.Id) &&
                             !x.IsDeleted,
                        cancellationToken);

                if (validCategoryCount != distinctCategoryIds.Count)
                {
                    return "Một hoặc nhiều danh mục không tồn tại hoặc đã bị xóa.";
                }
            }

            return null;
        }

        private static void SyncScope(
    Coupon coupon,
    List<int> productIds,
    List<int> categoryIds)
        {
            coupon.CouponProducts.Clear();
            coupon.CouponCategories.Clear();

            foreach (var productId in productIds.Distinct())
            {
                coupon.CouponProducts.Add(new CouponProduct
                {
                    Coupon = coupon,
                    ProductId = productId
                });
            }

            foreach (var categoryId in categoryIds.Distinct())
            {
                coupon.CouponCategories.Add(new CouponCategory
                {
                    Coupon = coupon,
                    CategoryId = categoryId
                });
            }
        }


        public async Task<ServiceResult<CouponResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult<CouponResponse>.Fail(
                    "Coupon không hợp lệ.");
            }

            var coupon = await _context.Coupons
                .AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted)
                .Select(x => new CouponResponse
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Description = x.Description,

                    DiscountType = x.DiscountType,
                    DiscountValue = x.DiscountValue,
                    MaximumDiscountAmount = x.MaximumDiscountAmount,
                    MinimumOrderAmount = x.MinimumOrderAmount,
                    MaximumShippingDiscount = x.MaximumShippingDiscount,

                    StartAt = x.StartAt,
                    EndAt = x.EndAt,

                    UsageLimit = x.UsageLimit,
                    UsageLimitPerUser = x.UsageLimitPerUser,

                    UsedCount = x.CouponUsages.Count(
                        u => u.Status == CouponUsageStatus.Applied),

                    CanCombineWithPromotions = x.CanCombineWithPromotions,
                    IsPublished = x.IsPublished,
                    IsFeatured = x.IsFeatured,
                    SortOrder = x.SortOrder,

                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt,

                    ProductIds = x.CouponProducts
                        .Select(p => p.ProductId)
                        .ToList(),

                    CategoryIds = x.CouponCategories
                        .Select(c => c.CategoryId)
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (coupon is null)
            {
                return ServiceResult<CouponResponse>.Fail(
                    "Không tìm thấy Coupon.");
            }

            return ServiceResult<CouponResponse>.Success(coupon);
        }


        public async Task<ServiceResult<List<CouponListResponse>>> GetListAsync(
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var coupons = await _context.Coupons
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .Select(x => new
                {
                    x.Id,
                    x.Code,
                    x.Name,
                    x.DiscountType,
                    x.DiscountValue,
                    x.MaximumDiscountAmount,
                    x.MinimumOrderAmount,
                    x.StartAt,
                    x.EndAt,
                    x.UsageLimit,
                    x.IsPublished,
                    x.IsFeatured,
                    x.SortOrder,

                    UsedCount = x.CouponUsages.Count(
                        u => u.Status == CouponUsageStatus.Applied),

                    ConsumedCount = x.CouponUsages.Count(
                        u => u.Status == CouponUsageStatus.Applied ||
                             u.Status == CouponUsageStatus.Reserved)
                })
                .OrderBy(x => x.SortOrder)
                .ThenByDescending(x => x.Id)
                .ToListAsync(cancellationToken);

            var result = coupons.Select(x => new CouponListResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,

                DiscountType = x.DiscountType,
                DiscountValue = x.DiscountValue,
                MaximumDiscountAmount = x.MaximumDiscountAmount,
                MinimumOrderAmount = x.MinimumOrderAmount,

                StartAt = x.StartAt,
                EndAt = x.EndAt,

                UsageLimit = x.UsageLimit,
                UsedCount = x.UsedCount,

                IsPublished = x.IsPublished,
                IsFeatured = x.IsFeatured,
                SortOrder = x.SortOrder,

                Status = CalculateStatus(
                    x.IsPublished,
                    x.StartAt,
                    x.EndAt,
                    x.UsageLimit,
                    x.ConsumedCount,
                    now)
            }).ToList();

            return ServiceResult<List<CouponListResponse>>.Success(result);
        }

        public async Task<ServiceResult> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult.Fail("Coupon không hợp lệ.");
            }

            var coupon = await _context.Coupons
                .FirstOrDefaultAsync(
                    x => x.Id == id && !x.IsDeleted,
                    cancellationToken);

            if (coupon is null)
            {
                return ServiceResult.Fail("Không tìm thấy Coupon.");
            }

            // Không cho xóa nếu đang có lượt sử dụng được giữ chỗ.
            var hasReservedUsage = await _context.CouponUsages
                .AnyAsync(
                    x => x.CouponId == coupon.Id &&
                         x.Status == CouponUsageStatus.Reserved,
                    cancellationToken);

            if (hasReservedUsage)
            {
                return ServiceResult.Fail(
                    "Không thể xóa Coupon vì đang có đơn hàng giữ chỗ sử dụng Coupon.");
            }

            // Xóa mềm, bảo toàn lịch sử sử dụng.
            coupon.IsDeleted = true;
            coupon.IsPublished = false;
            coupon.IsFeatured = false;
            coupon.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.SuccessMessage(
                "Đã xóa Coupon thành công.");
        }


        public async Task<ServiceResult> TogglePublishAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return ServiceResult.Fail("Coupon không hợp lệ.");
            }

            var coupon = await _context.Coupons
                .FirstOrDefaultAsync(
                    x => x.Id == id && !x.IsDeleted,
                    cancellationToken);

            if (coupon is null)
            {
                return ServiceResult.Fail("Không tìm thấy Coupon.");
            }

            // Đang xuất bản thì chuyển sang tắt.
            if (coupon.IsPublished)
            {
                coupon.IsPublished = false;
                coupon.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                return ServiceResult.SuccessMessage(
                    "Đã ngừng xuất bản Coupon.");
            }

            // Kiểm tra trước khi xuất bản.
            var now = DateTime.UtcNow;

            if (coupon.StartAt >= coupon.EndAt)
            {
                return ServiceResult.Fail(
                    "Thời gian áp dụng Coupon không hợp lệ.");
            }

            if (coupon.EndAt <= now)
            {
                return ServiceResult.Fail(
                    "Không thể xuất bản Coupon đã hết hạn.");
            }

            if (!Enum.IsDefined(typeof(CouponDiscountType), coupon.DiscountType))
            {
                return ServiceResult.Fail(
                    "Loại giảm giá không hợp lệ.");
            }

            if (coupon.MaximumDiscountAmount < 0 ||
                coupon.MinimumOrderAmount < 0 ||
                coupon.MaximumShippingDiscount < 0)
            {
                return ServiceResult.Fail(
                    "Các giá trị giảm giá và điều kiện đơn hàng không hợp lệ.");
            }

            if (coupon.DiscountType == CouponDiscountType.Percentage &&
                (coupon.DiscountValue <= 0 || coupon.DiscountValue > 100))
            {
                return ServiceResult.Fail(
                    "Phần trăm giảm giá phải lớn hơn 0 và không vượt quá 100%.");
            }

            if (coupon.DiscountType == CouponDiscountType.FixedAmount &&
                coupon.DiscountValue <= 0)
            {
                return ServiceResult.Fail(
                    "Số tiền giảm phải lớn hơn 0.");
            }

            if (coupon.DiscountType == CouponDiscountType.FreeShipping &&
                coupon.DiscountValue != 0)
            {
                return ServiceResult.Fail(
                    "Coupon miễn phí vận chuyển không được có giá trị giảm giá.");
            }

            var consumedCount = await _context.CouponUsages
                .CountAsync(
                    x => x.CouponId == coupon.Id &&
                         (x.Status == CouponUsageStatus.Applied ||
                          x.Status == CouponUsageStatus.Reserved),
                    cancellationToken);

            if (coupon.UsageLimit.HasValue &&
                consumedCount >= coupon.UsageLimit.Value)
            {
                return ServiceResult.Fail(
                    "Coupon đã hết lượt sử dụng.");
            }

            coupon.IsPublished = true;
            coupon.UpdatedAt = now;

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.SuccessMessage(
                "Đã xuất bản Coupon thành công.");
        }

        private const int SelectPageSize = 20;

        public async Task<ServiceResult<SelectOptionDataResponse>> SearchProductsAsync(
            string? search,
            int page,
            List<int>? ids = null,
            CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);

            var query = _context.Products
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    !x.Category.IsDeleted &&
                    x.Category.IsActive);

            // Lấy các sản phẩm đã được chọn khi sửa Coupon.
            if (ids is { Count: > 0 })
            {
                var selectedIds = ids
                    .Where(x => x > 0)
                    .Distinct()
                    .ToList();

                var selectedProducts = await query
                    .Where(x => selectedIds.Contains(x.Id))
                    .OrderBy(x => x.DisplayOrder)
                    .ThenBy(x => x.Name)
                    .Select(x => new SelectOptionResponse
                    {
                        Id = x.Id,
                        Text = x.Name
                    })
                    .ToListAsync(cancellationToken);

                return ServiceResult<SelectOptionDataResponse>.Success(
                    new SelectOptionDataResponse
                    {
                        Results = selectedProducts,
                        Pagination = new SelectOptionPagination
                        {
                            More = false
                        }
                    });
            }

            // Tìm kiếm sản phẩm.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, $"%{keyword}%"));
            }

            var total = await query.CountAsync(cancellationToken);

            var products = await query
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .Skip((page - 1) * SelectPageSize)
                .Take(SelectPageSize)
                .Select(x => new SelectOptionResponse
                {
                    Id = x.Id,
                    Text = x.Name
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<SelectOptionDataResponse>.Success(
                new SelectOptionDataResponse
                {
                    Results = products,
                    Pagination = new SelectOptionPagination
                    {
                        More = page * SelectPageSize < total
                    }
                });
        }

        public async Task<ServiceResult<SelectOptionDataResponse>> SearchCategoriesAsync(
            string? search,
            int page,
            List<int>? ids = null,
            CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);

            var query = _context.ProductCategories
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.IsActive);

            // Lấy các danh mục đã được chọn khi sửa Coupon.
            if (ids is { Count: > 0 })
            {
                var selectedIds = ids
                    .Where(x => x > 0)
                    .Distinct()
                    .ToList();

                var selectedCategories = await query
                    .Where(x => selectedIds.Contains(x.Id))
                    .OrderBy(x => x.DisplayOrder)
                    .ThenBy(x => x.Name)
                    .Select(x => new SelectOptionResponse
                    {
                        Id = x.Id,
                        Text = x.Name
                    })
                    .ToListAsync(cancellationToken);

                return ServiceResult<SelectOptionDataResponse>.Success(
                    new SelectOptionDataResponse
                    {
                        Results = selectedCategories,
                        Pagination = new SelectOptionPagination
                        {
                            More = false
                        }
                    });
            }

            // Tìm kiếm danh mục.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, $"%{keyword}%"));
            }

            var total = await query.CountAsync(cancellationToken);

            var categories = await query
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .Skip((page - 1) * SelectPageSize)
                .Take(SelectPageSize)
                .Select(x => new SelectOptionResponse
                {
                    Id = x.Id,
                    Text = x.Name
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<SelectOptionDataResponse>.Success(
                new SelectOptionDataResponse
                {
                    Results = categories,
                    Pagination = new SelectOptionPagination
                    {
                        More = page * SelectPageSize < total
                    }
                });
        }

        private static CouponStatus CalculateStatus(
            bool isPublished,
            DateTime startAt,
            DateTime endAt,
            int? usageLimit,
            int consumedCount,
            DateTime now)
        {
            if (!isPublished)
                return CouponStatus.Draft;

            if (now >= endAt)
                return CouponStatus.Expired;

            if (usageLimit.HasValue &&
                consumedCount >= usageLimit.Value)
            {
                return CouponStatus.Exhausted;
            }

            if (now < startAt)
                return CouponStatus.Scheduled;

            return CouponStatus.Active;
        }

        private static decimal CalculateDiscount(
    Coupon coupon,
    decimal eligibleAmount)
        {
            if (eligibleAmount <= 0)
                return 0;

            decimal discount = coupon.DiscountType switch
            {
                CouponDiscountType.Percentage =>
                    eligibleAmount * coupon.DiscountValue / 100m,

                CouponDiscountType.FixedAmount =>
                    coupon.DiscountValue,

                CouponDiscountType.FreeShipping => 0,

                _ => 0
            };

            if (coupon.DiscountType == CouponDiscountType.Percentage &&
                coupon.MaximumDiscountAmount.HasValue)
            {
                discount = Math.Min(
                    discount,
                    coupon.MaximumDiscountAmount.Value);
            }

            return Math.Round(
                Math.Min(discount, eligibleAmount),
                0,
                MidpointRounding.AwayFromZero);
        }

        private async Task<bool> CanUserUseCouponAsync(
    Coupon coupon,
    string userId,
    CancellationToken cancellationToken)
        {
            var usages = coupon.CouponUsages;

            var totalUsed = usages.Count(x =>
                x.Status == CouponUsageStatus.Applied ||
                x.Status == CouponUsageStatus.Reserved);

            if (coupon.UsageLimit.HasValue &&
                totalUsed >= coupon.UsageLimit.Value)
            {
                return false;
            }

            if (coupon.UsageLimitPerUser.HasValue)
            {
                var userUsed = usages.Count(x =>
                    x.UserId == userId &&
                    (x.Status == CouponUsageStatus.Applied ||
                     x.Status == CouponUsageStatus.Reserved));

                if (userUsed >= coupon.UsageLimitPerUser.Value)
                    return false;
            }

            return true;
        }

        public async Task<ServiceResult<CouponApplyResponse>> ApplyToCartAsync(
    string userId,
    CouponApplyRequest request,
    CancellationToken cancellationToken = default)
        {
            // 1. Validate input
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Người dùng không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Vui lòng nhập mã Coupon.");
            }

            var code = request.Code.Trim().ToUpperInvariant();
            var now = DateTime.UtcNow;

            // 2. Lấy Coupon
            var coupon = await _context.Coupons
                .AsNoTracking()
                .Include(x => x.CouponProducts)
                .Include(x => x.CouponCategories)
                .FirstOrDefaultAsync(
                    x => x.Code.ToUpper() == code && !x.IsDeleted,
                    cancellationToken);

            if (coupon is null)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Mã Coupon không tồn tại hoặc không hợp lệ.");
            }

            // 3. Kiểm tra trạng thái Coupon
            if (!coupon.IsPublished)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Coupon hiện không được kích hoạt.");
            }

            if (now < coupon.StartAt)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Coupon chưa đến thời gian sử dụng.");
            }

            if (now > coupon.EndAt)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Coupon đã hết hạn.");
            }

            // 4. Kiểm tra giới hạn sử dụng toàn hệ thống
            var validStatuses = new[]
            {
        CouponUsageStatus.Applied,
        CouponUsageStatus.Reserved
    };

            var totalUsed = await _context.CouponUsages
                .CountAsync(
                    x => x.CouponId == coupon.Id &&
                         validStatuses.Contains(x.Status),
                    cancellationToken);

            if (coupon.UsageLimit.HasValue &&
                totalUsed >= coupon.UsageLimit.Value)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Coupon đã hết lượt sử dụng.");
            }

            // 5. Kiểm tra giới hạn sử dụng của người dùng
            if (coupon.UsageLimitPerUser.HasValue)
            {
                var userUsed = await _context.CouponUsages
                    .CountAsync(
                        x => x.CouponId == coupon.Id &&
                             x.UserId == userId &&
                             validStatuses.Contains(x.Status),
                        cancellationToken);

                if (userUsed >= coupon.UsageLimitPerUser.Value)
                {
                    return ServiceResult<CouponApplyResponse>.Fail(
                        "Bạn đã sử dụng hết lượt cho phép của Coupon này.");
                }
            }

            // 6. Lấy Cart của người dùng
            var cart = await _context.Carts
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .Select(x => new
                {
                    Items = x.CartItems.Select(item => new
                    {
                        item.ProductVariantId,
                        item.Quantity,

                        Price = item.ProductVariant.Price,

                        ProductId = item.ProductVariant.ProductId,

                        CategoryId = item.ProductVariant.Product.CategoryId,

                        ProductDeleted = item.ProductVariant.Product.IsDeleted,

                        CategoryDeleted = item.ProductVariant.Product.Category.IsDeleted,

                        CategoryActive = item.ProductVariant.Product.Category.IsActive,

                        VariantActive = item.ProductVariant.IsActive
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (cart is null || cart.Items.Count == 0)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Giỏ hàng đang trống.");
            }

            // 7. Kiểm tra sản phẩm trong Cart
            if (cart.Items.Any(x =>
                x.Quantity <= 0 ||
                x.Price < 0 ||
                x.ProductDeleted ||
                x.CategoryDeleted ||
                !x.CategoryActive ||
                !x.VariantActive))
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Giỏ hàng có sản phẩm không còn khả dụng. Vui lòng kiểm tra lại.");
            }

            // 8. Tính tổng giá trị giỏ hàng
            var subTotal = cart.Items.Sum(x =>
                x.Price * x.Quantity);

            if (subTotal <= 0)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Giá trị giỏ hàng không hợp lệ.");
            }

            // 9. Kiểm tra giá trị đơn hàng tối thiểu
            if (coupon.MinimumOrderAmount.HasValue &&
                subTotal < coupon.MinimumOrderAmount.Value)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    $"Đơn hàng cần đạt tối thiểu {coupon.MinimumOrderAmount.Value:N0}đ để sử dụng Coupon.");
            }

            // 10. Xác định phạm vi sản phẩm được áp dụng
            var couponProductIds = coupon.CouponProducts
                .Select(x => x.ProductId)
                .ToHashSet();

            var couponCategoryIds = coupon.CouponCategories
                .Select(x => x.CategoryId)
                .ToHashSet();

            var hasProductScope = couponProductIds.Count > 0;
            var hasCategoryScope = couponCategoryIds.Count > 0;

            // Nếu cả hai phạm vi đều rỗng thì áp dụng toàn bộ sản phẩm.
            var eligibleItems = cart.Items
                .Where(item =>
                    (!hasProductScope && !hasCategoryScope) ||
                    (hasProductScope &&
                     couponProductIds.Contains(item.ProductId)) ||
                    (hasCategoryScope &&
                     couponCategoryIds.Contains(item.CategoryId)))
                .ToList();

            if (eligibleItems.Count == 0)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Không có sản phẩm nào trong giỏ hàng đủ điều kiện sử dụng Coupon.");
            }

            // 11. Tính giá trị sản phẩm đủ điều kiện
            var eligibleAmount = eligibleItems.Sum(x =>
                x.Price * x.Quantity);

            if (eligibleAmount <= 0)
            {
                return ServiceResult<CouponApplyResponse>.Fail(
                    "Giá trị sản phẩm đủ điều kiện không hợp lệ.");
            }

            // 12. Tính số tiền giảm
            decimal discountAmount = 0;

            var freeShippingApplied = false;

            switch (coupon.DiscountType)
            {
                case CouponDiscountType.Percentage:
                    {
                        discountAmount =
                            eligibleAmount * coupon.DiscountValue / 100m;

                        if (coupon.MaximumDiscountAmount.HasValue)
                        {
                            discountAmount = Math.Min(
                                discountAmount,
                                coupon.MaximumDiscountAmount.Value);
                        }

                        break;
                    }

                case CouponDiscountType.FixedAmount:
                    {
                        discountAmount = coupon.DiscountValue;
                        break;
                    }

                case CouponDiscountType.FreeShipping:
                    {
                        // Cart chưa có thông tin phí vận chuyển.
                        // Quyền miễn phí vận chuyển sẽ được áp dụng ở Checkout.
                        freeShippingApplied = true;
                        discountAmount = 0;
                        break;
                    }

                default:
                    {
                        return ServiceResult<CouponApplyResponse>.Fail(
                            "Loại Coupon không hợp lệ.");
                    }
            }

            // Không giảm vượt quá giá trị sản phẩm đủ điều kiện
            discountAmount = Math.Min(
                discountAmount,
                eligibleAmount);

            discountAmount = Math.Round(
                discountAmount,
                0,
                MidpointRounding.AwayFromZero);

            // 13. Tính tổng tiền sau giảm
            // ShippingAmount = 0 vì Cart chưa tính phí vận chuyển.
            var shippingAmount = 0m;

            var totalAmount = Math.Max(
                0,
                subTotal - discountAmount + shippingAmount);

            // 14. Tạo response
            var response = new CouponApplyResponse
            {
                CouponId = coupon.Id,
                Code = coupon.Code,
                Name = coupon.Name,

                SubTotal = subTotal,
                EligibleAmount = eligibleAmount,
                DiscountAmount = discountAmount,

                ShippingAmount = shippingAmount,
                FreeShippingApplied = freeShippingApplied,

                TotalAmount = totalAmount,

                Message = freeShippingApplied
                    ? "Áp dụng Coupon miễn phí vận chuyển thành công."
                    : "Áp dụng Coupon thành công."
            };

            return ServiceResult<CouponApplyResponse>.Success(
                response,
                response.Message);

        }

        private static string? ValidateCouponRequest(CouponRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
                return "Mã Coupon không được để trống.";

            if (string.IsNullOrWhiteSpace(request.Name))
                return "Tên Coupon không được để trống.";

            if (!Enum.IsDefined(typeof(CouponDiscountType), request.DiscountType))
                return "Loại giảm giá không hợp lệ.";

            if (request.EndAt <= request.StartAt)
                return "Thời gian kết thúc phải sau thời gian bắt đầu.";

            if (request.DiscountValue < 0)
                return "Giá trị giảm giá không hợp lệ.";

            if (request.MaximumDiscountAmount < 0 ||
                request.MinimumOrderAmount < 0 ||
                request.MaximumShippingDiscount < 0)
                return "Các giá trị tiền không được âm.";

            if (request.UsageLimit <= 0 && request.UsageLimit.HasValue)
                return "Giới hạn sử dụng phải lớn hơn 0.";

            if (request.UsageLimitPerUser <= 0 &&
                request.UsageLimitPerUser.HasValue)
                return "Giới hạn sử dụng mỗi người phải lớn hơn 0.";

            if (request.UsageLimit.HasValue &&
                request.UsageLimitPerUser.HasValue &&
                request.UsageLimitPerUser.Value > request.UsageLimit.Value)
                return "Giới hạn sử dụng mỗi người không được vượt quá tổng lượt sử dụng.";

            switch (request.DiscountType)
            {
                case CouponDiscountType.Percentage:
                    if (request.DiscountValue <= 0 ||
                        request.DiscountValue > 100)
                        return "Phần trăm giảm giá phải lớn hơn 0 và không vượt quá 100%.";

                    if (request.MaximumShippingDiscount.HasValue)
                        return "Coupon giảm theo phần trăm không sử dụng giới hạn giảm phí vận chuyển.";

                    break;

                case CouponDiscountType.FixedAmount:
                    if (request.DiscountValue <= 0)
                        return "Số tiền giảm phải lớn hơn 0.";

                    if (request.MaximumDiscountAmount.HasValue ||
                        request.MaximumShippingDiscount.HasValue)
                        return "Coupon giảm số tiền cố định không sử dụng giới hạn giảm giá bổ sung.";

                    break;

                case CouponDiscountType.FreeShipping:
                    if (request.DiscountValue != 0)
                        return "Coupon miễn phí vận chuyển phải có giá trị giảm giá bằng 0.";

                    if (request.MaximumDiscountAmount.HasValue)
                        return "Coupon miễn phí vận chuyển không sử dụng giới hạn giảm giá sản phẩm.";

                    break;
            }

            return null;
        }


        public async Task<ServiceResult<List<CouponListResponse>>> GetFeaturedCouponsAsync(
    CancellationToken cancellationToken = default)
        {
            var now = DateTime.SpecifyKind(
    TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow,
        TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows()
                ? "SE Asia Standard Time"
                : "Asia/Ho_Chi_Minh")),
    DateTimeKind.Unspecified);

            var query = _context.Coupons
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    x.IsPublished &&
                    x.IsFeatured &&
                    x.StartAt <= now &&
                    x.EndAt > now);

            query = query.Where(c =>
                !c.UsageLimit.HasValue ||
                _context.CouponUsages.Count(u =>
                    u.CouponId == c.Id &&
                    (u.Status == CouponUsageStatus.Applied ||
                     u.Status == CouponUsageStatus.Reserved))
                < c.UsageLimit.Value);

            var coupons = await query
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.EndAt)
                .Select(x => new CouponListResponse
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    DiscountType = x.DiscountType,
                    DiscountValue = x.DiscountValue,
                    MaximumDiscountAmount = x.MaximumDiscountAmount,
                    MinimumOrderAmount = x.MinimumOrderAmount,
                    StartAt = x.StartAt,
                    EndAt = x.EndAt,
                    UsageLimit = x.UsageLimit,
                    UsedCount = _context.CouponUsages.Count(u =>
                        u.CouponId == x.Id &&
                        u.Status == CouponUsageStatus.Applied),
                    IsPublished = x.IsPublished,
                    IsFeatured = x.IsFeatured,
                    SortOrder = x.SortOrder,
                    Status = CouponStatus.Active
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<CouponListResponse>>.Success(coupons);
        }
    }
}
