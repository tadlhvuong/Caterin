using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;
using Shared.Data.Context;
using Shared.Data.Entities.Wishlist;
using Shared.DTOs.Wishlist;
using Shared.Enums;
using Shared.Interfaces.IdentityServices;
using Shared.Interfaces.Log;
using Shared.Interfaces.Wishlist;
using Shared.Responses.Wishlist;
using Shared.Services.Log;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using WishlistEntity = Shared.Data.Entities.Wishlist.Wishlist;

namespace Shared.Services.Wishlist
{
    public class WishlistService : IWishlistService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<WishlistService> _logger;
        private readonly ICurrentUserService _currentUserService;
        private readonly IActivityLogger _activityLog;

        private const int MaxWishlistItems = 100;

        public WishlistService(
            AppDbContext context,
            ILogger<WishlistService> logger,
            ICurrentUserService currentUserService,
            IActivityLogger activityLog)
        {
            _context = context;
            _logger = logger;
            _currentUserService = currentUserService;
            _activityLog = activityLog;
        }
        private string GetCurrentUserId()
        {
            var userId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "Không xác định được tài khoản hiện tại.");
            }

            return userId;
        }

        private async Task<int?> GetWishlistIdAsync(
    string userId,
    CancellationToken cancellationToken)
        {
            return await _context.Wishlists
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> ContainsAsync(
    int productId,
    CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            try
            {
                if (productId <= 0)
                    return false;

                return await _context.WishlistItems
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.ProductId == productId &&
                             x.Wishlist.UserId == userId &&
                             !x.Product.IsDeleted,
                        cancellationToken);
            }
            catch (Exception ex)
            {
                LogWishlistException(
                    ex,
                    "Contains",
                    userId,
                    productId);

                throw;
            }
        }

        public async Task<WishlistResult> GetAsync(
     CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            try
            {
                var items = await _context.WishlistItems
                    .AsNoTracking()
                    .Where(x =>
                        x.Wishlist.UserId == userId &&
                        !x.Product.IsDeleted)
                    .OrderByDescending(x => x.CreatedAt)
                    .Select(x => new WishlistItemResponse
                    {
                        ProductId = x.ProductId,
                        Name = x.Product.Name,
                        Slug = x.Product.Slug,

                        Price = x.Product.Variants
                            .Where(v => v.IsActive && !v.IsDefault)
                            .Select(v => (decimal?)v.Price)
                            .Min()
                            ?? x.Product.Variants
                                .Where(v => v.IsDefault)
                                .Select(v => (decimal?)v.Price)
                                .FirstOrDefault()
                            ?? 0,

                        Status = x.Product.Status,
                        CreatedAt = x.CreatedAt,

                        Image = x.Product.ProductMedias
                            .OrderByDescending(m => m.IsPrimary)
                            .ThenBy(m => m.DisplayOrder)
                            .ThenBy(m => m.Id)
                            .Select(m => m.MediaFile.StoragePath)
                            .FirstOrDefault()
                    })
                    .ToListAsync(cancellationToken);

                foreach (var item in items)
                {
                    if (!string.IsNullOrWhiteSpace(item.Image) &&
                        !item.Image.StartsWith(
                            "/uploads/",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        item.Image = "/uploads/" + item.Image.TrimStart('/');
                    }
                }

                return new WishlistResult
                {
                    TotalItems = items.Count,
                    Items = items
                };
            }
            catch (Exception ex)
            {
                LogWishlistException(ex, "Get", userId);
                throw;
            }
        }

        private async Task<WishlistEntity> GetOrCreateWishlistAsync(
    string userId,
    CancellationToken cancellationToken)
        {
            var wishlist = await _context.Wishlists
                .Include(x => x.WishlistItems)
                .FirstOrDefaultAsync(
                    x => x.UserId == userId,
                    cancellationToken);

            if (wishlist != null)
                return wishlist;

            wishlist = new WishlistEntity
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                WishlistItems = []
            };

            _context.Wishlists.Add(wishlist);

            return wishlist;
        }


        public async Task<WishlistMutationResult> AddAsync(
            int productId,
            CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            if (productId <= 0)
                throw new ArgumentException(
                    "ProductId không hợp lệ.",
                    nameof(productId));

            await using var transaction =
                await BeginWishlistWriteTransactionAsync(
                    userId,
                    cancellationToken);

            try
            {
                // Chỉ cho phép thêm sản phẩm đang kinh doanh.
                var isAvailable = await _context.Products
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.Id == productId
                            && !x.IsDeleted
                            && x.Status == ProductStatus.Active,
                        cancellationToken);

                if (!isAvailable)
                    throw new InvalidOperationException(
                        "Sản phẩm không tồn tại hoặc hiện không được phép thêm vào yêu thích.");

                // Lấy hoặc tạo Wishlist, chưa lưu xuống database.
                var wishlist = await GetOrCreateWishlistAsync(
                    userId,
                    cancellationToken);

                // Kiểm tra sản phẩm đã có trong Wishlist.
                var exists = wishlist.WishlistItems
                    .Any(x => x.ProductId == productId);

                if (exists)
                {
                    var currentCount = await GetVisibleItemCountAsync(
                        wishlist.Id,
                        cancellationToken);

                    await transaction.CommitAsync(cancellationToken);

                    return new WishlistMutationResult
                    {
                        ProductId = productId,
                        IsWishlisted = true,
                        TotalItems = currentCount
                    };
                }

                // Giới hạn tính trên tổng WishlistItem trong database.
                if (wishlist.WishlistItems.Count >= MaxWishlistItems)
                    throw new InvalidOperationException(
                        $"Danh sách yêu thích chỉ được chứa tối đa {MaxWishlistItems} sản phẩm.");

                var now = DateTime.UtcNow;

                wishlist.WishlistItems.Add(new WishlistItem
                {
                    ProductId = productId,
                    CreatedAt = now
                });

                wishlist.UpdatedAt = now;

                // Lưu Wishlist và WishlistItem trong cùng một lần.
                await _context.SaveChangesAsync(cancellationToken);

                var totalItems = await GetVisibleItemCountAsync(
                    wishlist.Id,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                    ActivityType.CreateData,
                    "Wishlist",
                    wishlist.Id.ToString(),
                    $"Thêm sản phẩm vào danh sách yêu thích: ProductId={productId}.");

                return new WishlistMutationResult
                {
                    ProductId = productId,
                    IsWishlisted = true,
                    TotalItems = totalItems
                };
            }
            catch (Exception ex)
            {
                LogWishlistException(
                    ex,
                    "Add",
                    userId,
                    productId);

                await transaction.RollbackAsync(CancellationToken.None);

                throw;
            }
        }


        public async Task<WishlistMutationResult> RemoveAsync(
            int productId,
            CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            if (productId <= 0)
                throw new ArgumentException(
                    "ProductId không hợp lệ.",
                    nameof(productId));

            await using var transaction =
                await BeginWishlistWriteTransactionAsync(
                    userId,
                    cancellationToken);

            try
            {
                // Lấy Wishlist và các sản phẩm hiện có.
                var wishlist = await _context.Wishlists
                    .Include(x => x.WishlistItems)
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        cancellationToken);

                // Người dùng chưa có Wishlist.
                if (wishlist == null)
                {
                    await transaction.CommitAsync(cancellationToken);

                    return new WishlistMutationResult
                    {
                        ProductId = productId,
                        IsWishlisted = false,
                        TotalItems = 0
                    };
                }

                // Tìm sản phẩm cần xóa.
                var wishlistItem = wishlist.WishlistItems
                    .FirstOrDefault(x => x.ProductId == productId);

                // Sản phẩm không tồn tại trong Wishlist.
                if (wishlistItem == null)
                {
                    var currentCount = await GetVisibleItemCountAsync(
                        wishlist.Id,
                        cancellationToken);

                    await transaction.CommitAsync(cancellationToken);

                    return new WishlistMutationResult
                    {
                        ProductId = productId,
                        IsWishlisted = false,
                        TotalItems = currentCount
                    };
                }

                // Xóa sản phẩm khỏi Wishlist.
                wishlist.WishlistItems.Remove(wishlistItem);
                _context.WishlistItems.Remove(wishlistItem);

                wishlist.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                var totalItems = await GetVisibleItemCountAsync(
                    wishlist.Id,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                    ActivityType.DeleteData,
                    "Wishlist",
                    wishlist.Id.ToString(),
                    $"Xóa sản phẩm khỏi danh sách yêu thích: ProductId={productId}.");

                return new WishlistMutationResult
                {
                    ProductId = productId,
                    IsWishlisted = false,
                    TotalItems = totalItems
                };
            }
            catch (Exception ex)
            {
                LogWishlistException(
                    ex,
                    "Remove",
                    userId,
                    productId);

                await transaction.RollbackAsync(CancellationToken.None);

                throw;
            }
        }

        public async Task<WishlistResult> MergeAsync(
            IEnumerable<int> productIds,
            CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            var addedCount = 0;
            var wishlistId = 0;

            await using (var transaction =
                await BeginWishlistWriteTransactionAsync(
                    userId,
                    cancellationToken))
            {
                try
                {
                    if (productIds != null)
                    {
                        // Loại bỏ ID không hợp lệ và trùng lặp.
                        var guestProductIds = productIds
                            .Where(x => x > 0)
                            .Distinct()
                            .ToList();

                        if (guestProductIds.Count > MaxWishlistItems)
                        {
                            throw new ArgumentException(
                                $"Danh sách yêu thích không được vượt quá {MaxWishlistItems} sản phẩm.",
                                nameof(productIds));
                        }

                        if (guestProductIds.Count > 0)
                        {
                            // Chỉ lấy sản phẩm đang kinh doanh và chưa bị xóa.
                            var validProductIdSet = (await _context.Products
                                .AsNoTracking()
                                .Where(x =>
                                    guestProductIds.Contains(x.Id) &&
                                    !x.IsDeleted &&
                                    x.Status == ProductStatus.Active)
                                .Select(x => x.Id)
                                .ToListAsync(cancellationToken))
                                .ToHashSet();

                            // Giữ nguyên thứ tự sản phẩm từ Guest Wishlist.
                            var validProductIds = guestProductIds
                                .Where(validProductIdSet.Contains)
                                .ToList();

                            if (validProductIds.Count > 0)
                            {
                                var wishlist = await GetOrCreateWishlistAsync(
                                    userId,
                                    cancellationToken);

                                // Xác định những sản phẩm đã tồn tại.
                                var existingProductIds = wishlist.WishlistItems
                                    .Select(x => x.ProductId)
                                    .ToHashSet();

                                var newProductIds = validProductIds
                                    .Where(x => !existingProductIds.Contains(x))
                                    .ToList();

                                // Tính số vị trí còn trống.
                                var availableSlots = Math.Max(
                                    0,
                                    MaxWishlistItems - wishlist.WishlistItems.Count);

                                // Chỉ thêm số sản phẩm vừa với giới hạn.
                                var productIdsToAdd = newProductIds
                                    .Take(availableSlots)
                                    .ToList();

                                if (productIdsToAdd.Count > 0)
                                {
                                    var now = DateTime.UtcNow;

                                    foreach (var id in productIdsToAdd)
                                    {
                                        wishlist.WishlistItems.Add(new WishlistItem
                                        {
                                            ProductId = id,
                                            CreatedAt = now
                                        });
                                    }

                                    wishlist.UpdatedAt = now;

                                    await _context.SaveChangesAsync(
                                        cancellationToken);

                                    wishlistId = wishlist.Id;
                                    addedCount = productIdsToAdd.Count;
                                }
                            }
                        }
                    }

                    await transaction.CommitAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    LogWishlistException(
                        ex,
                        "Merge",
                        userId);

                    await transaction.RollbackAsync(CancellationToken.None);

                    throw;
                }
            }

            // Ghi Activity Log sau khi transaction đã commit.
            if (addedCount > 0)
            {
                await TryLogActivityAsync(
                    ActivityType.CreateData,
                    "Wishlist",
                    wishlistId.ToString(),
                    $"Đồng bộ Guest Wishlist: thêm {addedCount} sản phẩm.");
            }

            // Đọc kết quả sau khi transaction hoàn tất.
            return await GetAsync(cancellationToken);
        }

        public async Task<int> ClearAsync(
            CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            await using var transaction =
                await BeginWishlistWriteTransactionAsync(
                    userId,
                    cancellationToken);

            try
            {
                // Lấy Wishlist và toàn bộ sản phẩm.
                var wishlist = await _context.Wishlists
                    .Include(x => x.WishlistItems)
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        cancellationToken);

                // Người dùng chưa có Wishlist.
                if (wishlist == null)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return 0;
                }

                // Wishlist đã tồn tại nhưng không có sản phẩm.
                if (wishlist.WishlistItems.Count == 0)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return 0;
                }

                var deletedCount = wishlist.WishlistItems.Count;

                // Đánh dấu xóa toàn bộ WishlistItem.
                _context.WishlistItems.RemoveRange(
                    wishlist.WishlistItems);

                // Cập nhật thời gian thay đổi Wishlist.
                wishlist.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                    ActivityType.DeleteData,
                    "Wishlist",
                    wishlist.Id.ToString(),
                    $"Xóa toàn bộ sản phẩm khỏi Wishlist. Số lượng: {deletedCount}.");

                return deletedCount;
            }
            catch (Exception ex)
            {
                LogWishlistException(
                    ex,
                    "Clear",
                    userId);

                await transaction.RollbackAsync(CancellationToken.None);

                throw;
            }
        }

        private Task<int> GetVisibleItemCountAsync(
    int wishlistId,
    CancellationToken cancellationToken)
        {
            return _context.WishlistItems
                .AsNoTracking()
                .CountAsync(
                    x => x.WishlistId == wishlistId &&
                         !x.Product.IsDeleted,
                    cancellationToken);
        }

        private async Task<IDbContextTransaction> BeginWishlistWriteTransactionAsync(
    string userId,
    CancellationToken cancellationToken)
        {
            var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            try
            {
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({userId}, 0))",
                    cancellationToken);

                return transaction;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                await transaction.DisposeAsync();
                throw;
            }
        }

        private async Task TryLogActivityAsync(
    ActivityType type,
    string entityType,
    string entityId,
    string description)
        {
            try
            {
                await _activityLog.LogAsync(
                    type,
                    entityType,
                    entityId,
                    description);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to write activity log. EntityType: {EntityType}, EntityId: {EntityId}",
                    entityType,
                    entityId);
            }
        }

        private void LogWishlistException(
    Exception exception,
    string operation,
    string userId,
    int? productId = null)
        {
            if (exception is OperationCanceledException)
                return;

            if (exception is InvalidOperationException || exception is ArgumentException)
            {
                _logger.LogWarning(
                    exception,
                    "Wishlist operation rejected. Operation: {Operation}, " +
                    "UserId: {UserId}, ProductId: {ProductId}",
                    operation,
                    userId,
                    productId);

                return;
            }

            _logger.LogError(
                exception,
                "Wishlist operation failed. Operation: {Operation}, " +
                "UserId: {UserId}, ProductId: {ProductId}",
                operation,
                userId,
                productId);
        }

        private static bool IsUniqueViolation(
    DbUpdateException exception,
    string constraintName)
        {
            return exception.GetBaseException() is PostgresException postgresException
                && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
                && postgresException.ConstraintName == constraintName;
        }
    }
}
