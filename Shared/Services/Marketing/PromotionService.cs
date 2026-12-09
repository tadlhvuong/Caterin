using Microsoft.EntityFrameworkCore;
using Shared.Common;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;
using Shared.Enums;
using Shared.Enums.Marketing;
using Shared.Interfaces.Marketing;
using Shared.Requests.Marketing;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.Responses.Marketing;
using System.Threading;

namespace Shared.Services.Marketing
{
    public sealed class PromotionService : IPromotionService
    {
        private readonly AppDbContext _context;

        private const int SelectPageSize = 20;
        private const int MaxPageSize = 100;

        public PromotionService(AppDbContext context)
        {
            _context = context;
        }

        private static string[] ValidatePromotion(PromotionRequest request)
        {
            var errors = new List<string>();

            var productIds = request.ProductIds ?? [];
            var categoryIds = request.CategoryIds ?? [];
            var rewardProducts = request.RewardProducts ?? [];

            // Thông tin cơ bản
            if (string.IsNullOrWhiteSpace(request.Name))
                errors.Add("Vui lòng nhập tên chương trình khuyến mãi.");

            if (request.Name?.Trim().Length > 255)
                errors.Add("Tên chương trình không được vượt quá 255 ký tự.");

            if (request.Description?.Length > 1000)
                errors.Add("Mô tả không được vượt quá 1000 ký tự.");

            if (request.StartAt >= request.EndAt)
                errors.Add("Thời gian kết thúc phải sau thời gian bắt đầu.");

            // Giới hạn sử dụng
            if (request.UsageLimit is <= 0)
                errors.Add("Giới hạn sử dụng phải lớn hơn 0.");

            if (request.UsageLimitPerUser is <= 0)
                errors.Add("Giới hạn sử dụng mỗi người phải lớn hơn 0.");

            // Giá trị tiền
            if (request.DiscountValue < 0 ||
                request.MinimumOrderAmount is < 0 ||
                request.MaximumDiscountAmount is < 0 ||
                request.MaximumShippingDiscount is < 0)
            {
                errors.Add("Các giá trị tiền không được âm.");
            }

            // Loại khuyến mãi
            switch (request.PromotionType)
            {
                case PromotionType.Percentage:
                    if (request.DiscountValue <= 0 ||
                        request.DiscountValue > 100)
                    {
                        errors.Add("Phần trăm giảm giá phải lớn hơn 0 và không quá 100.");
                    }

                    if (request.MaximumShippingDiscount.HasValue)
                        errors.Add("Giảm theo phần trăm không sử dụng giới hạn giảm phí vận chuyển.");

                    break;

                case PromotionType.FixedAmount:
                    if (request.DiscountValue <= 0)
                        errors.Add("Số tiền giảm phải lớn hơn 0.");

                    if (request.MaximumShippingDiscount.HasValue)
                        errors.Add("Giảm số tiền cố định không sử dụng giới hạn giảm phí vận chuyển.");

                    break;

                case PromotionType.FreeShipping:
                    if (request.PromotionScope != PromotionScope.Order)
                        errors.Add("Miễn phí vận chuyển chỉ áp dụng cho phạm vi đơn hàng.");

                    if (request.DiscountValue != 0)
                        errors.Add("Khuyến mãi miễn phí vận chuyển không sử dụng DiscountValue.");

                    if (request.MaximumDiscountAmount.HasValue)
                        errors.Add("Miễn phí vận chuyển không sử dụng MaximumDiscountAmount.");

                    break;

                case PromotionType.BuyXGetY:
                    if (request.PromotionScope == PromotionScope.Order)
                        errors.Add("Khuyến mãi mua X tặng Y không áp dụng cho phạm vi đơn hàng.");

                    if (request.BuyQuantity is null or <= 0)
                        errors.Add("Số lượng sản phẩm cần mua phải lớn hơn 0.");

                    if (request.GetQuantity is null or <= 0)
                        errors.Add("Số lượng sản phẩm nhận phải lớn hơn 0.");

                    if (rewardProducts.Count == 0)
                        errors.Add("Vui lòng chọn ít nhất một sản phẩm quà tặng.");

                    if (rewardProducts.Any(x => x.ProductId <= 0 || x.Quantity <= 0))
                        errors.Add("Sản phẩm quà tặng hoặc số lượng không hợp lệ.");

                    if (request.DiscountValue != 0)
                        errors.Add("Khuyến mãi mua X tặng Y không sử dụng DiscountValue.");

                    if (request.MaximumDiscountAmount.HasValue ||
                        request.MaximumShippingDiscount.HasValue)
                    {
                        errors.Add("Khuyến mãi mua X tặng Y không sử dụng giới hạn giảm giá hoặc phí vận chuyển.");
                    }

                    break;

                default:
                    errors.Add("Loại khuyến mãi không hợp lệ.");
                    break;
            }

            // Phạm vi áp dụng
            switch (request.PromotionScope)
            {
                case PromotionScope.Order:
                case PromotionScope.AllProducts:
                    if (productIds.Count > 0 || categoryIds.Count > 0)
                        errors.Add("Phạm vi đơn hàng hoặc toàn bộ sản phẩm không được chọn riêng sản phẩm hoặc danh mục.");
                    break;

                case PromotionScope.Products:
                    if (productIds.Count == 0)
                        errors.Add("Vui lòng chọn ít nhất một sản phẩm.");

                    if (categoryIds.Count > 0)
                        errors.Add("Phạm vi sản phẩm không được chọn kèm danh mục.");
                    break;

                case PromotionScope.Categories:
                    if (categoryIds.Count == 0)
                        errors.Add("Vui lòng chọn ít nhất một danh mục.");

                    if (productIds.Count > 0)
                        errors.Add("Phạm vi danh mục không được chọn kèm sản phẩm.");
                    break;

                default:
                    errors.Add("Phạm vi khuyến mãi không hợp lệ.");
                    break;
            }

            // Danh sách ID
            if (productIds.Any(x => x <= 0) ||
                categoryIds.Any(x => x <= 0))
            {
                errors.Add("Danh sách sản phẩm hoặc danh mục không hợp lệ.");
            }

            if (productIds.Distinct().Count() != productIds.Count)
                errors.Add("Danh sách sản phẩm có dữ liệu trùng lặp.");

            if (categoryIds.Distinct().Count() != categoryIds.Count)
                errors.Add("Danh sách danh mục có dữ liệu trùng lặp.");

            if (rewardProducts.GroupBy(x => x.ProductId).Any(x => x.Count() > 1))
                errors.Add("Danh sách sản phẩm quà tặng không được trùng lặp.");

            // Các trường chỉ dành riêng cho BuyXGetY
            if (request.PromotionType != PromotionType.BuyXGetY)
            {
                if (request.BuyQuantity.HasValue || request.GetQuantity.HasValue)
                    errors.Add("BuyQuantity và GetQuantity chỉ áp dụng cho khuyến mãi mua X tặng Y.");

                if (rewardProducts.Count > 0)
                    errors.Add("Danh sách sản phẩm quà tặng chỉ áp dụng cho khuyến mãi mua X tặng Y.");
            }

            return errors.ToArray();
        }
        private async Task<string?> ValidateRequestAsync(
    PromotionRequest request,
    CancellationToken cancellationToken = default)
        {
            // FreeShipping chỉ áp dụng phạm vi Order.
            if (request.PromotionType == PromotionType.FreeShipping &&
                request.PromotionScope != PromotionScope.Order)
            {
                return "Khuyến mãi miễn phí vận chuyển chỉ hỗ trợ phạm vi đơn hàng.";
            }

            // BuyXGetY chỉ áp dụng phạm vi Products.
            if (request.PromotionType == PromotionType.BuyXGetY &&
                request.PromotionScope != PromotionScope.Products)
            {
                return "Khuyến mãi mua X tặng Y chỉ hỗ trợ phạm vi sản phẩm.";
            }

            var errors = ValidatePromotion(request);

            if (errors.Length > 0)
                return errors[0];

            var productIds = request.ProductIds
                .Concat(request.RewardProducts.Select(x => x.ProductId))
                .Distinct()
                .ToList();

            if (!await ValidateProductsAsync(productIds, cancellationToken))
                return "Một hoặc nhiều sản phẩm không tồn tại, đã bị xóa hoặc không còn kinh doanh.";

            if (!await ValidateCategoriesAsync(request.CategoryIds, cancellationToken))
                return "Một hoặc nhiều danh mục không tồn tại, đã bị xóa hoặc không còn hoạt động.";

            return null;
        }
        private async Task<bool> ValidateProductsAsync(
    IEnumerable<int> productIds,
    CancellationToken cancellationToken = default)
        {
            var ids = productIds.Distinct().ToList();

            if (ids.Count == 0)
                return true;

            var count = await _context.Products
                .AsNoTracking()
                .CountAsync(x =>
                    ids.Contains(x.Id) &&
                    !x.IsDeleted &&
                    x.Status == ProductStatus.Active,
                    cancellationToken);

            return count == ids.Count;
        }

        private async Task<bool> ValidateCategoriesAsync(
     IEnumerable<int> categoryIds,
     CancellationToken cancellationToken = default)
        {
            var ids = categoryIds.Distinct().ToList();

            if (ids.Count == 0)
                return true;

            var count = await _context.ProductCategories
                .AsNoTracking()
                .CountAsync(x =>
                    ids.Contains(x.Id) &&
                    x.IsActive &&
                    !x.IsDeleted,
                    cancellationToken);

            return count == ids.Count;
        }

        public async Task<ServiceResult<int>> CreateAsync(PromotionRequest request, CancellationToken cancellationToken = default)
        {
            // 1. Validate Request
            var validationError = await ValidateRequestAsync(
    request, cancellationToken);

            if (validationError is not null)
                return ServiceResult<int>.Fail(validationError);

            // 2. Xác định loại khuyến mãi
            var isPercentageOrFixed =
                request.PromotionType == PromotionType.Percentage ||
                request.PromotionType == PromotionType.FixedAmount;

            var isFreeShipping =
                request.PromotionType == PromotionType.FreeShipping;

            var isBuyXGetY =
                request.PromotionType == PromotionType.BuyXGetY;

            // 3. Tạo Promotion
            await using var transaction =
     await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var promotion = new Promotion
                {
                    Name = request.Name.Trim(),
                    Description = request.Description?.Trim(),

                    PromotionType = request.PromotionType,
                    PromotionScope = request.PromotionScope,

                    // Giá trị giảm
                    DiscountValue = isPercentageOrFixed
                        ? request.DiscountValue
                        : 0,

                    MaximumDiscountAmount = isPercentageOrFixed
                        ? request.MaximumDiscountAmount
                        : null,

                    MinimumOrderAmount = request.MinimumOrderAmount,

                    MaximumShippingDiscount = isFreeShipping
                        ? request.MaximumShippingDiscount
                        : null,

                    // Buy X Get Y
                    BuyQuantity = isBuyXGetY
                        ? request.BuyQuantity
                        : null,

                    GetQuantity = isBuyXGetY
                        ? request.GetQuantity
                        : null,

                    // Thời gian áp dụng
                    StartAt = NormalizeUtc(request.StartAt),
                    EndAt = NormalizeUtc(request.EndAt),

                    // Giới hạn sử dụng
                    UsageLimit = request.UsageLimit,
                    UsageLimitPerUser = request.UsageLimitPerUser,

                    // Quy tắc kết hợp
                    CanCombineWithCoupons = request.CanCombineWithCoupons,
                    CanCombineWithOtherPromotions =
                        request.CanCombineWithOtherPromotions,

                    // Trạng thái
                    IsPublished = request.IsPublished,
                    SortOrder = request.SortOrder,

                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                // 4. Đồng bộ phạm vi và sản phẩm quà tặng
                SyncPromotionScope(promotion, request);

                _context.Promotions.Add(promotion);

                // 5. Lưu dữ liệu
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(
                    promotion.Id,
                    "Tạo chương trình khuyến mãi thành công.");
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        public async Task<ServiceResult<int>> UpdateAsync(
    int id,
    PromotionRequest request, CancellationToken cancellationToken = default)
        {
            var promotion = await _context.Promotions
                .Include(x => x.PromotionProducts)
                .Include(x => x.PromotionCategories)
                .Include(x => x.PromotionRewardProducts)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

            if (promotion is null)
                return ServiceResult<int>.Fail(
                    "Không tìm thấy chương trình khuyến mãi.");

            // 1. Validate Request
            var validationError = await ValidateRequestAsync(
     request, cancellationToken);

            if (validationError is not null)
                return ServiceResult<int>.Fail(validationError);

            // 2. Lấy các lượt sử dụng còn hiệu lực
            var activeUsages = _context.PromotionUsages
    .AsNoTracking()
    .Where(x =>
        x.PromotionId == id &&
        (x.Status == PromotionUsageStatus.Reserved ||
         x.Status == PromotionUsageStatus.Applied));

            var usageCount = await activeUsages.CountAsync(cancellationToken);

            var maxUserUsage = await activeUsages
                .GroupBy(x => x.UserId)
                .Select(x => (int?)x.Count())
                .MaxAsync(cancellationToken) ?? 0;

            // 3. Không cho thay đổi quy tắc nếu đã phát sinh lượt sử dụng
            if (usageCount > 0 && HasStructuralChanges(promotion, request))
            {
                return ServiceResult<int>.Fail(
                    "Không thể thay đổi loại, phạm vi hoặc điều kiện khuyến mãi vì chương trình đã phát sinh lượt sử dụng.");
            }

            // 4. Không giảm giới hạn thấp hơn số lượt đã sử dụng
            if (request.UsageLimit.HasValue &&
                request.UsageLimit.Value < usageCount)
            {
                return ServiceResult<int>.Fail(
                    "Giới hạn lượt sử dụng không thể nhỏ hơn số lượt đã được giữ chỗ hoặc áp dụng.");
            }

            if (request.UsageLimitPerUser.HasValue &&
                request.UsageLimitPerUser.Value < maxUserUsage)
            {
                return ServiceResult<int>.Fail(
                    "Giới hạn sử dụng mỗi người không thể nhỏ hơn số lượt đã được giữ chỗ hoặc áp dụng của một người dùng.");
            }

            // 5. Cập nhật Promotion
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                promotion.Name = request.Name.Trim();
                promotion.Description = request.Description?.Trim();

                promotion.PromotionType = request.PromotionType;
                promotion.PromotionScope = request.PromotionScope;

                promotion.DiscountValue = request.DiscountValue;
                promotion.MaximumDiscountAmount = request.MaximumDiscountAmount;
                promotion.MinimumOrderAmount = request.MinimumOrderAmount;
                promotion.MaximumShippingDiscount = request.MaximumShippingDiscount;

                promotion.BuyQuantity = request.BuyQuantity;
                promotion.GetQuantity = request.GetQuantity;

                promotion.StartAt = NormalizeUtc(request.StartAt);
                promotion.EndAt = NormalizeUtc(request.EndAt);

                promotion.UsageLimit = request.UsageLimit;
                promotion.UsageLimitPerUser = request.UsageLimitPerUser;

                promotion.CanCombineWithCoupons = request.CanCombineWithCoupons;
                promotion.CanCombineWithOtherPromotions =
                    request.CanCombineWithOtherPromotions;

                promotion.IsPublished = request.IsPublished;
                promotion.SortOrder = request.SortOrder;
                promotion.UpdatedAt = DateTime.UtcNow;

                // Chỉ đồng bộ bảng liên kết khi chưa có lượt sử dụng
                if (usageCount == 0)
                {
                    SyncPromotionScope(promotion, request);
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(
                    promotion.Id,
                    "Cập nhật chương trình khuyến mãi thành công.");
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        private static void SyncPromotionScope(
    Promotion promotion,
    PromotionRequest request)
        {
            promotion.PromotionProducts.Clear();
            promotion.PromotionCategories.Clear();
            promotion.PromotionRewardProducts.Clear();

            if (request.PromotionScope == PromotionScope.Products)
            {
                foreach (var productId in request.ProductIds.Distinct())
                {
                    promotion.PromotionProducts.Add(new PromotionProduct
                    {
                        ProductId = productId
                    });
                }
            }

            if (request.PromotionScope == PromotionScope.Categories)
            {
                foreach (var categoryId in request.CategoryIds.Distinct())
                {
                    promotion.PromotionCategories.Add(new PromotionCategory
                    {
                        CategoryId = categoryId
                    });
                }
            }

            if (request.PromotionType == PromotionType.BuyXGetY)
            {
                foreach (var item in request.RewardProducts)
                {
                    promotion.PromotionRewardProducts.Add(
                        new PromotionRewardProduct
                        {
                            ProductId = item.ProductId,
                            Quantity = item.Quantity
                        });
                }
            }
        }
        private static bool HasStructuralChanges(
     Promotion promotion,
     PromotionRequest request)
        {
            // Kiểm tra thay đổi quy tắc khuyến mãi
            if (promotion.PromotionType != request.PromotionType ||
                promotion.PromotionScope != request.PromotionScope ||
                promotion.DiscountValue != request.DiscountValue ||
                promotion.MaximumDiscountAmount != request.MaximumDiscountAmount ||
                promotion.MinimumOrderAmount != request.MinimumOrderAmount ||
                promotion.MaximumShippingDiscount != request.MaximumShippingDiscount ||
                promotion.BuyQuantity != request.BuyQuantity ||
                promotion.GetQuantity != request.GetQuantity)
            {
                return true;
            }

            // Kiểm tra sản phẩm áp dụng
            var currentProductIds = promotion.PromotionProducts
                .Select(x => x.ProductId)
                .OrderBy(x => x)
                .ToArray();

            var requestedProductIds = request.ProductIds
                .OrderBy(x => x)
                .ToArray();

            if (!currentProductIds.SequenceEqual(requestedProductIds))
                return true;

            // Kiểm tra danh mục áp dụng
            var currentCategoryIds = promotion.PromotionCategories
                .Select(x => x.CategoryId)
                .OrderBy(x => x)
                .ToArray();

            var requestedCategoryIds = request.CategoryIds
                .OrderBy(x => x)
                .ToArray();

            if (!currentCategoryIds.SequenceEqual(requestedCategoryIds))
                return true;

            // Kiểm tra sản phẩm quà tặng và số lượng
            var currentRewards = promotion.PromotionRewardProducts
                .Select(x => new
                {
                    x.ProductId,
                    x.Quantity
                })
                .OrderBy(x => x.ProductId)
                .ToArray();

            var requestedRewards = request.RewardProducts
                .Select(x => new
                {
                    x.ProductId,
                    x.Quantity
                })
                .OrderBy(x => x.ProductId)
                .ToArray();

            return !currentRewards.SequenceEqual(requestedRewards);
        }

        public async Task<ServiceResult<PromotionResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var promotion = await _context.Promotions
                .AsNoTracking()
                .Include(x => x.PromotionProducts)
                .Include(x => x.PromotionCategories)
                .Include(x => x.PromotionRewardProducts)
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted, cancellationToken);

            if (promotion is null)
            {
                return ServiceResult<PromotionResponse>.Fail(
                    "Không tìm thấy chương trình khuyến mãi.");
            }

            var response = new PromotionResponse
            {
                Id = promotion.Id,
                Name = promotion.Name,
                Description = promotion.Description,

                PromotionType = promotion.PromotionType,
                PromotionScope = promotion.PromotionScope,

                DiscountValue = promotion.DiscountValue,
                MaximumDiscountAmount = promotion.MaximumDiscountAmount,
                MinimumOrderAmount = promotion.MinimumOrderAmount,
                MaximumShippingDiscount = promotion.MaximumShippingDiscount,

                BuyQuantity = promotion.BuyQuantity,
                GetQuantity = promotion.GetQuantity,

                StartAt = promotion.StartAt,
                EndAt = promotion.EndAt,

                UsageLimit = promotion.UsageLimit,
                UsageLimitPerUser = promotion.UsageLimitPerUser,

                CanCombineWithCoupons = promotion.CanCombineWithCoupons,
                CanCombineWithOtherPromotions =
                    promotion.CanCombineWithOtherPromotions,

                IsPublished = promotion.IsPublished,
                SortOrder = promotion.SortOrder,

                ProductIds = promotion.PromotionProducts
                    .Select(x => x.ProductId)
                    .ToList(),

                CategoryIds = promotion.PromotionCategories
                    .Select(x => x.CategoryId)
                    .ToList(),

                RewardProducts = promotion.PromotionRewardProducts
                    .Select(x => new PromotionRewardProductResponse
                    {
                        ProductId = x.ProductId,
                        Quantity = x.Quantity
                    })
                    .ToList()
            };

            return ServiceResult<PromotionResponse>.Success(response);
        }

        public async Task<ServiceResult<PromotionDataTableResponse>> GetDataTableAsync(
     PromotionDataTableRequest request,
     CancellationToken cancellationToken = default)
        {
            var now = CommonHelper.GetVietnamNow();

            // Query gốc.
            var query = _context.Promotions
                .AsNoTracking()
                .Where(x => !x.IsDeleted);

            // Tổng số bản ghi trước khi lọc.
            var recordsTotal = await query.CountAsync(cancellationToken);

            // Tìm kiếm.
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, $"%{search}%") ||
                    (x.Description != null &&
                     EF.Functions.ILike(x.Description, $"%{search}%")));
            }

            // Lọc loại khuyến mãi.
            if (request.PromotionType.HasValue)
            {
                query = query.Where(x =>
                    x.PromotionType == request.PromotionType.Value);
            }

            // Lọc phạm vi.
            if (request.PromotionScope.HasValue)
            {
                query = query.Where(x =>
                    x.PromotionScope == request.PromotionScope.Value);
            }

            // Lọc trạng thái xuất bản.
            if (request.IsPublished.HasValue)
            {
                query = query.Where(x =>
                    x.IsPublished == request.IsPublished.Value);
            }

            // Số lượt sử dụng hợp lệ.
            var usedCountQuery = _context.PromotionUsages
                .Where(u =>
                    u.Status == PromotionUsageStatus.Reserved ||
                    u.Status == PromotionUsageStatus.Applied);

            // Lọc trạng thái Promotion.
            if (request.Status.HasValue)
            {
                query = request.Status.Value switch
                {
                    PromotionStatus.Unpublished =>
                        query.Where(x => !x.IsPublished),

                    PromotionStatus.Upcoming =>
                        query.Where(x =>
                            x.IsPublished &&
                            x.StartAt > now),

                    PromotionStatus.Expired =>
                        query.Where(x =>
                            x.IsPublished &&
                            x.EndAt <= now),

                    PromotionStatus.Exhausted =>
                        query.Where(x =>
                            x.IsPublished &&
                            x.StartAt <= now &&
                            x.EndAt > now &&
                            x.UsageLimit.HasValue &&
                            usedCountQuery.Count(u =>
                                u.PromotionId == x.Id) >= x.UsageLimit.Value),

                    PromotionStatus.Ongoing =>
                        query.Where(x =>
                            x.IsPublished &&
                            x.StartAt <= now &&
                            x.EndAt > now &&
                            (!x.UsageLimit.HasValue ||
                             usedCountQuery.Count(u =>
                                 u.PromotionId == x.Id) < x.UsageLimit.Value)),

                    _ => query
                };
            }

            // Tổng số bản ghi sau khi lọc.
            var recordsFiltered = await query.CountAsync(cancellationToken);

            // Chuẩn hóa chiều sắp xếp.
            var sortDirection = request.SortDirection?.ToLowerInvariant();

            var isDescending = sortDirection == "desc";

            // Sắp xếp.
            query = request.SortColumn?.ToLowerInvariant() switch
            {
                "name" => isDescending
                    ? query.OrderByDescending(x => x.Name)
                    : query.OrderBy(x => x.Name),

                "promotiontype" => isDescending
                    ? query.OrderByDescending(x => x.PromotionType)
                    : query.OrderBy(x => x.PromotionType),

                "promotionscope" => isDescending
                    ? query.OrderByDescending(x => x.PromotionScope)
                    : query.OrderBy(x => x.PromotionScope),

                "startat" => isDescending
                    ? query.OrderByDescending(x => x.StartAt)
                    : query.OrderBy(x => x.StartAt),

                "endat" => isDescending
                    ? query.OrderByDescending(x => x.EndAt)
                    : query.OrderBy(x => x.EndAt),

                "sortorder" => isDescending
                    ? query.OrderByDescending(x => x.SortOrder)
                    : query.OrderBy(x => x.SortOrder),

                _ => query
                    .OrderBy(x => x.SortOrder)
                    .ThenByDescending(x => x.CreatedAt)
            };

            // Phân trang.
            var start = Math.Max(0, request.Start);

            var length = request.Length <= 0
                ? SelectPageSize
                : Math.Min(request.Length, MaxPageSize);

            // Lấy dữ liệu.
            var data = await query
                .Skip(start)
                .Take(length)
                .Select(x => new PromotionListResponse
                {
                    Id = x.Id,
                    Name = x.Name,

                    PromotionType = x.PromotionType,
                    PromotionScope = x.PromotionScope,

                    DiscountValue = x.DiscountValue,

                    StartAt = x.StartAt,
                    EndAt = x.EndAt,

                    UsageLimit = x.UsageLimit,

                    UsedCount = usedCountQuery.Count(u =>
                        u.PromotionId == x.Id),

                    IsPublished = x.IsPublished,
                    SortOrder = x.SortOrder,

                    Status = !x.IsPublished
                        ? PromotionStatus.Unpublished
                        : x.EndAt <= now
                            ? PromotionStatus.Expired
                            : x.StartAt > now
                                ? PromotionStatus.Upcoming
                                : x.UsageLimit.HasValue &&
                                  usedCountQuery.Count(u =>
                                      u.PromotionId == x.Id) >= x.UsageLimit.Value
                                    ? PromotionStatus.Exhausted
                                    : PromotionStatus.Ongoing
                })
                .ToListAsync(cancellationToken);

            var response = new PromotionDataTableResponse
            {
                Draw = request.Draw,
                RecordsTotal = recordsTotal,
                RecordsFiltered = recordsFiltered,
                Data = data
            };

            return ServiceResult<PromotionDataTableResponse>.Success(response);
        }

        public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var promotion = await _context.Promotions
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted, cancellationToken);

            if (promotion is null)
            {
                return ServiceResult.Fail(
                    "Không tìm thấy chương trình khuyến mãi.");
            }

            var hasUsage = await _context.PromotionUsages
                .AnyAsync(x =>
                    x.PromotionId == id &&
                    (x.Status == PromotionUsageStatus.Reserved ||
                     x.Status == PromotionUsageStatus.Applied), cancellationToken);

            if (hasUsage)
            {
                return ServiceResult.Fail(
                    "Không thể xóa chương trình khuyến mãi đã phát sinh lượt giữ chỗ hoặc áp dụng.");
            }

            promotion.IsDeleted = true;
            promotion.IsPublished = false;
            promotion.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Success(
                "Xóa chương trình khuyến mãi thành công.");
        }

        public async Task<ServiceResult> TogglePublishAsync(int id, CancellationToken cancellationToken = default)
        {
            var promotion = await _context.Promotions
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted, cancellationToken);

            if (promotion is null)
            {
                return ServiceResult.Fail(
                    "Không tìm thấy chương trình khuyến mãi.");
            }

            // Chỉ kiểm tra lượt giữ chỗ khi đang muốn ngừng xuất bản.
            if (promotion.IsPublished)
            {
                var hasReservedUsage = await _context.PromotionUsages
                    .AnyAsync(x =>
                        x.PromotionId == id &&
                        x.Status == PromotionUsageStatus.Reserved, cancellationToken);

                if (hasReservedUsage)
                {
                    return ServiceResult.Fail(
                        "Không thể ngừng xuất bản vì chương trình đang có lượt giữ chỗ.");
                }
            }

            promotion.IsPublished = !promotion.IsPublished;
            promotion.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Success(
                promotion.IsPublished
                    ? "Xuất bản chương trình khuyến mãi thành công."
                    : "Ngừng xuất bản chương trình khuyến mãi thành công.");
        }

        public async Task<ServiceResult<SelectOptionDataResponse>> SearchProductsAsync(
    string? search,
    int page,
    List<int>? ids = null)
        {
            var query = _context.Products
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    x.Status == ProductStatus.Active);

            // Trường hợp tải lại các sản phẩm đã chọn khi chỉnh sửa.
            if (ids is { Count: > 0 })
            {
                var selectedIds = ids.Distinct().ToList();

                var selectedProducts = await query
                    .Where(x => selectedIds.Contains(x.Id))
                    .OrderBy(x => x.DisplayOrder)
                    .ThenBy(x => x.Name)
                    .Select(x => new SelectOptionResponse
                    {
                        Id = x.Id,
                        Text = x.Name
                    })
                    .ToListAsync();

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

            // Tìm kiếm.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, $"%{keyword}%"));
            }

            // Phân trang.
            page = Math.Max(1, page);

            var total = await query.CountAsync();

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
                .ToListAsync();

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
    List<int>? ids = null)
        {
            var query = _context.ProductCategories
                .AsNoTracking()
                .Where(x =>
                    x.IsActive &&
                    !x.IsDeleted);

            // Trường hợp tải lại các danh mục đã chọn khi chỉnh sửa.
            if (ids is { Count: > 0 })
            {
                var selectedIds = ids.Distinct().ToList();

                var selectedCategories = await query
                    .Where(x => selectedIds.Contains(x.Id))
                    .OrderBy(x => x.DisplayOrder)
                    .ThenBy(x => x.Name)
                    .Select(x => new SelectOptionResponse
                    {
                        Id = x.Id,
                        Text = x.Name
                    })
                    .ToListAsync();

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

            // Tìm kiếm.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();

                query = query.Where(x =>
                    EF.Functions.ILike(x.Name, $"%{keyword}%"));
            }

            // Phân trang.
            page = Math.Max(1, page);

            var total = await query.CountAsync();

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
                .ToListAsync();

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

        //private static DateTime? NormalizeUtc(DateTime? value)
        //{
        //    if (!value.HasValue)
        //        return null;

        //    return DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
        //}
        private static DateTime NormalizeUtc(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
    }
}
