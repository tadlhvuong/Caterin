using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Shared.AppSetting;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Cart;
using Shared.Data.Entities.Product;
using Shared.DTOs.Cart;
using Shared.Enums;
using Shared.Enums.Cart;
using Shared.Interfaces.Cart;
using Shared.Interfaces.Log;
using Shared.Requests.Cart;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CartEntity = Shared.Data.Entities.Cart.Cart;

namespace Shared.Services.Cart
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _dbContext;
        private readonly AppSettings _appSettings;


        private readonly ILogger<CartService> _logger;
        private readonly IActivityLogger _activityLogger;

        public CartService(AppDbContext dbContext, IOptions<AppSettings> appSettings,
            ILogger<CartService> logger, IActivityLogger activityLogger)
        {
            _dbContext = dbContext;
            _appSettings = appSettings.Value;

            _activityLogger = activityLogger;
            _logger = logger;
        }
        private static void ValidateUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("Thêm giỏ hàng thất bại.");
        }

        private static void ValidateVariantId(int variantId)
        {
            if (variantId <= 0)
                throw new ArgumentException("Thêm giỏ hàng thất bại.");
        }

        private static void ValidateQuantity(int quantity)
        {
            if (quantity <= 0)
                throw new ArgumentException("Số lượng phải lớn hơn 0.", nameof(quantity));
        }

        private static int AddQuantities(int currentQuantity, int additionalQuantity)
        {
            if (currentQuantity < 0 || additionalQuantity < 0 ||
                additionalQuantity > int.MaxValue - currentQuantity)
            {
                throw new InvalidOperationException(
                    "Số lượng sản phẩm vượt quá giới hạn cho phép.");
            }

            return currentQuantity + additionalQuantity;
        }
        private async Task<CartEntity> GetOrCreateCartAsync(
    string userId,
    CancellationToken cancellationToken)
{
    var cart = await _dbContext.Carts
        .Include(x => x.CartItems)
        .FirstOrDefaultAsync(
            x => x.UserId == userId,
            cancellationToken);

    if (cart != null)
        return cart;

    cart = new CartEntity
    {
        UserId = userId,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        CartItems = []
    };

    _dbContext.Carts.Add(cart);

    return cart;
}

        private async Task<ProductVariant?> GetValidVariantAsync(
            int variantId,
            CancellationToken cancellationToken)
        {
            return await _dbContext.ProductVariants
                .AsNoTracking()
                .Include(x => x.Product)
                .Include(x => x.InventoryStocks)
                .FirstOrDefaultAsync(x =>
                    x.Id == variantId &&
                    x.IsActive &&
                    !x.Product.IsDeleted &&
                    x.Product.Status == ProductStatus.Active,
                    cancellationToken);
        }

        private static int GetSellableStock(ProductVariant variant)
        {
            var inventory = variant.InventoryStocks
                .FirstOrDefault(x =>
                    x.WarehouseId == WarehouseConstants.MainWarehouseId);

            if (inventory == null)
                return 0;

            var sellableQuantity = Math.Max(
                0L,
                (long)inventory.AvailableQuantity - inventory.ReservedQuantity);

            return (int)Math.Min(sellableQuantity, int.MaxValue);
        }
        private static bool IsDuplicateMergeId(DbUpdateException exception)
        {
            return exception.InnerException is PostgresException postgresException
                && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
                && postgresException.ConstraintName == "ux_cart_merge_records_user_merge";
        }
        public async Task<CartResult> AddAsync(
    string userId,
    AddToCartRequest request,
    CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidateVariantId(request.VariantId);
            ValidateQuantity(request.Quantity);
            await using var transaction =
    await BeginCartWriteTransactionAsync(userId, cancellationToken);
            try
            {// Kiểm tra Variant có được phép kinh doanh không.
                var variant = await GetValidVariantAsync(
                    request.VariantId,
                    cancellationToken);

                if (variant == null)
                    throw new InvalidOperationException(
                        "Sản phẩm hoặc phiên bản sản phẩm không còn khả dụng.");

                var stockQuantity = GetSellableStock(variant);

                if (stockQuantity <= 0)
                    throw new InvalidOperationException(
                        "Sản phẩm hiện đã hết hàng.");

                // Lấy hoặc tạo Cart, chưa lưu xuống database.
                var cart = await GetOrCreateCartAsync(
                    userId,
                    cancellationToken);

                var cartItem = cart.CartItems.FirstOrDefault(
                    x => x.ProductVariantId == request.VariantId);
                if (cartItem == null && cart.CartItems.Count >= _appSettings.Checkout.MaxCartItems)
                {
                    throw new InvalidOperationException("Giỏ hàng đã đạt số lượng sản phẩm tối đa.");
                }
                var currentQuantity = cartItem?.Quantity ?? 0;

                // Cộng số lượng an toàn, tránh tràn int.
                var newQuantity = AddQuantities(
                    currentQuantity,
                    request.Quantity);

                if (newQuantity > stockQuantity)
                    throw new InvalidOperationException(
                        $"Số lượng sản phẩm hiện chỉ còn {stockQuantity}.");
                if (newQuantity > _appSettings.Checkout.MaxQuantityPerItem)
                    throw new InvalidOperationException(
                        "Số lượng sản phẩm vượt quá giới hạn cho phép.");
                var now = DateTime.UtcNow;

                if (cartItem == null)
                {
                    cart.CartItems.Add(new CartItem
                    {
                        ProductVariantId = request.VariantId,
                        Quantity = newQuantity,
                        CreatedAt = now
                    });
                }
                else
                {
                    cartItem.Quantity = newQuantity;
                }

                cart.UpdatedAt = now;

                // Lưu Cart và CartItem trong cùng một lần.
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
     ActivityType.CreateData,
     "Cart",
     cart.Id.ToString(),
     $"Thêm vào giỏ hàng: VariantId={request.VariantId}, " +
     $"số lượng thêm={request.Quantity}, " +
     $"số lượng trước={currentQuantity}, " +
     $"số lượng sau={newQuantity}.");
            }
            catch (Exception ex)
            {
                LogCartException(ex, "Add", userId, request.VariantId);
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }

            return await GetCartAsync(userId, cancellationToken);
        }

        public async Task<CartResult> UpdateAsync(
    string userId,
    int variantId,
    UpdateCartItemRequest request,
    CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);
            ValidateVariantId(variantId);

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidateQuantity(request.Quantity);
            if (request.Quantity > _appSettings.Checkout.MaxQuantityPerItem)
                throw new InvalidOperationException(
                    "Số lượng sản phẩm vượt quá giới hạn cho phép.");

            await using var transaction =
        await BeginCartWriteTransactionAsync(userId, cancellationToken);

            try
            {
                var cart = await _dbContext.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        cancellationToken);

                if (cart == null)
                    throw new InvalidOperationException(
                        "Giỏ hàng không tồn tại.");

                var cartItem = cart.CartItems.FirstOrDefault(
                    x => x.ProductVariantId == variantId);

                if (cartItem == null)
                    throw new InvalidOperationException(
                        "Sản phẩm không tồn tại trong giỏ hàng.");

                var variant = await GetValidVariantAsync(
                    variantId,
                    cancellationToken);

                if (variant == null)
                    throw new InvalidOperationException(
                        "Sản phẩm hoặc phiên bản sản phẩm không còn khả dụng.");

                var stockQuantity = GetSellableStock(variant);

                if (stockQuantity <= 0)
                    throw new InvalidOperationException(
                        "Sản phẩm hiện đã hết hàng.");

                if (request.Quantity > stockQuantity)
                    throw new InvalidOperationException(
                        $"Số lượng sản phẩm hiện chỉ còn {stockQuantity}.");
                var oldQuantity = cartItem.Quantity;
                cartItem.Quantity = request.Quantity;
                cart.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                 ActivityType.UpdateData,
                 "Cart",
                 cart.Id.ToString(),
                 $"Cập nhật giỏ hàng: VariantId={variantId}, " +
                 $"số lượng trước={oldQuantity}, " +
                 $"số lượng sau={request.Quantity}.");
            }
            catch (Exception ex)
            {

                LogCartException(ex, "Update", userId, variantId);
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }

            return await GetCartAsync(userId, cancellationToken);
        }

        public async Task<CartResult> RemoveAsync(
     string userId,
     int variantId,
     CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);
            ValidateVariantId(variantId);
            await using var transaction =
            await BeginCartWriteTransactionAsync(userId, cancellationToken);

            try
            {
                var cart = await _dbContext.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        cancellationToken);

                if (cart == null)
                {
                    return new CartResult();
                }

                var cartItem = cart.CartItems.FirstOrDefault(
                    x => x.ProductVariantId == variantId);

                if (cartItem == null)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return await GetCartAsync(userId, cancellationToken);
                }
                var removedQuantity = cartItem.Quantity;
                cart.CartItems.Remove(cartItem);

                cart.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                    ActivityType.DeleteData,
                    "Cart",
                    cart.Id.ToString(),
                    $"Xóa sản phẩm khỏi giỏ hàng: VariantId={variantId}, " +
                    $"số lượng đã xóa={removedQuantity}.");
            }
            catch (Exception ex)
            {
                LogCartException(ex, "Remove", userId, variantId);
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }

            return await GetCartAsync(userId, cancellationToken);
        }

        public async Task ClearAsync(
    string userId,
    CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);
            var cartIdTemp = 0;
            await using var transaction =
       await BeginCartWriteTransactionAsync(userId, cancellationToken);

            try
            {
                var cart = await _dbContext.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        cancellationToken);
                if (cart == null || cart.CartItems.Count == 0)
                {

                    await transaction.CommitAsync(cancellationToken);
                    return;
                }

                cartIdTemp = cart.Id;

                var removedItemCount = cart.CartItems.Count;
                var removedQuantity = cart.CartItems.Sum(x => x.Quantity);
                _dbContext.CartItems.RemoveRange(cart.CartItems);

                cart.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                await TryLogActivityAsync(
                    ActivityType.DeleteData,
                    "Cart",
                    cart.Id.ToString(),
                    $"Xóa toàn bộ giỏ hàng. " +
                    $"Số dòng sản phẩm đã xóa={removedItemCount}, " +
                    $"tổng số lượng đã xóa={removedQuantity}.");
            }
            catch (Exception ex)
            {
                LogCartException(ex, "Clear", userId);
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        public async Task<CartResult> GetCartAsync(
     string userId,
     CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);

            var items = await _dbContext.CartItems
                .AsNoTracking()
                .Where(x => x.Cart.UserId == userId)
                .Select(x => new GuestCartItemRequest
                {
                    VariantId = x.ProductVariantId,
                    Quantity = x.Quantity
                })
                .ToListAsync(cancellationToken);

            if (items.Count == 0)
                return new CartResult();

            return await BuildCartResultAsync(
                items,
                cancellationToken);
        }

        public async Task<CartResult> GetGuestCartAsync(
     IEnumerable<GuestCartItemRequest> items,
     CancellationToken cancellationToken = default)
        {
            if (items == null)
                return new CartResult();

            return await BuildCartResultAsync(
                items,
                cancellationToken);
        }


        private async Task<CartResult> BuildCartResultAsync(
     IEnumerable<GuestCartItemRequest> items,
     CancellationToken cancellationToken)
        {
            if (items == null)
                return new CartResult();

            // Chuẩn hóa dữ liệu đầu vào.
            var rawItems = items.ToList();

            if (rawItems.Count > _appSettings.Checkout.MaxCartItems)
                throw new InvalidOperationException("Giỏ hàng đã đạt số lượng sản phẩm tối đa.");

            var inputItems = rawItems
                .Where(x => x != null &&
                            x.VariantId > 0 &&
                            x.Quantity > 0)
                .ToList();

            if (inputItems.Count == 0)
                return new CartResult();

            // Gộp các Variant trùng nhau và kiểm tra số lượng.
            var quantities = new Dictionary<int, int>();

            foreach (var item in inputItems)
            {
                quantities.TryGetValue(item.VariantId, out var currentQuantity);

                var newQuantity = AddQuantities(
                    currentQuantity,
                    item.Quantity);

                if (newQuantity > _appSettings.Checkout.MaxQuantityPerItem)
                    throw new InvalidOperationException(
                        $"Số lượng Variant {item.VariantId} vượt quá giới hạn cho phép.");

                quantities[item.VariantId] = newQuantity;
            }

            var variantIds = quantities.Keys.ToList();

            // Chỉ truy vấn những dữ liệu cần thiết.
            var variants = await _dbContext.ProductVariants
                .AsNoTracking()
                .Where(variant => variantIds.Contains(variant.Id))
                .Select(variant => new
                {
                    VariantId = variant.Id,
                    ProductId = variant.ProductId,

                    ProductSlug = variant.Product.Slug,
                    ProductName = variant.Product.Name,
                    CategoryName = variant.Product.Category.Name,

                    // Ưu tiên ảnh thuộc Variant đang được chọn.
                    VariantImageUrl = variant.VariantMedias
    .OrderBy(media => media.DisplayOrder)
    .Select(media => media.MediaFile.StoragePath)
    .FirstOrDefault(),

                    // Ảnh chính của Product dùng làm fallback.
                    ProductImageUrl = variant.Product.ProductMedias
    .Where(media => media.IsPrimary)
    .Select(media => media.MediaFile.StoragePath)
    .FirstOrDefault(),

                    VariantName = variant.Name,
                    Sku = variant.Sku,

                    Price = variant.Price,
                    CompareAtPrice = variant.CompareAtPrice,

                    StockQuantity = variant.InventoryStocks
    .Where(stock =>
        stock.WarehouseId ==
        WarehouseConstants.MainWarehouseId)
    .Select(stock => (long?)(
        (long)stock.AvailableQuantity -
        stock.ReservedQuantity))
    .FirstOrDefault() ?? 0L,

                    IsProductValid = !variant.Product.IsDeleted && variant.Product.Status == ProductStatus.Active,

                    IsVariantActive = variant.IsActive
                })
                .ToListAsync(cancellationToken);

            // Xử lý dữ liệu sau khi truy vấn hoàn tất.
            var resultItems = variants.Select(variant =>
            {
                var stockQuantity = (int)Math.Min(
    Math.Max(0L, variant.StockQuantity),
    int.MaxValue);
                var quantity = quantities[variant.VariantId];

                var imageUrl = !string.IsNullOrWhiteSpace(variant.VariantImageUrl)
    ? variant.VariantImageUrl
    : variant.ProductImageUrl ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(imageUrl) &&
                    !imageUrl.StartsWith(
                        "/uploads/",
                        StringComparison.OrdinalIgnoreCase))
                {
                    imageUrl = "/uploads/" + imageUrl.TrimStart('/');
                }

                CartItemUnavailableReason? unavailableReason = null;

                if (!variant.IsProductValid)
                {
                    unavailableReason =
                        CartItemUnavailableReason.ProductUnavailable;
                }
                else if (!variant.IsVariantActive)
                {
                    unavailableReason =
                        CartItemUnavailableReason.VariantUnavailable;
                }
                else if (stockQuantity <= 0)
                {
                    unavailableReason =
                        CartItemUnavailableReason.OutOfStock;
                }
                else if (stockQuantity < quantity)
                {
                    unavailableReason =
                        CartItemUnavailableReason.InsufficientStock;
                }

                return new CartItemResult
                {
                    VariantId = variant.VariantId,
                    ProductId = variant.ProductId,

                    ProductSlug = variant.ProductSlug,
                    ProductName = variant.ProductName,
                    CategoryName = variant.CategoryName,

                    ImageUrl = imageUrl,

                    VariantName = variant.VariantName,
                    Sku = variant.Sku,

                    Price = variant.Price,
                    CompareAtPrice = variant.CompareAtPrice,

                    Quantity = quantity,
                    StockQuantity = stockQuantity,

                    IsAvailable = unavailableReason == null,
                    UnavailableReason = unavailableReason
                };
            }).ToList();

            var totalQuantity = resultItems.Sum(x => x.Quantity);

            var subtotal = resultItems
                .Where(x => x.IsAvailable)
                .Sum(x => x.Price * x.Quantity);

            return new CartResult
            {
                Items = resultItems,

                TotalQuantity = totalQuantity,

                Subtotal = subtotal,
                DiscountAmount = 0,
                ShippingFee = 0,
                Total = subtotal
            };
        }


        public async Task<CartResult> MergeAsync(
    string userId,
    MergeCartRequest request,
    CancellationToken cancellationToken = default)
        {
            ValidateUserId(userId);
            var shouldLogActivity = false;
            var mergedItemCount = 0;
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.MergeId == Guid.Empty)
                throw new ArgumentException(
                    "MergeId không hợp lệ.",
                    nameof(request));

            var items = request.Items ?? [];
            var cartIdTemp = 0;
            if (items.Count > _appSettings.Checkout.MaxCartItems)
                throw new InvalidOperationException("Chỉ được đồng bộ tối đa sản phẩm mỗi lần.");

            // Chuẩn hóa dữ liệu và gộp VariantId trùng nhau.
            var quantities = new Dictionary<int, int>();

            foreach (var item in items)
            {
                if (item == null || item.VariantId <= 0 || item.Quantity <= 0)
                    continue;

                quantities.TryGetValue(
                    item.VariantId,
                    out var currentQuantity);

                var newQuantity = AddQuantities(
                    currentQuantity,
                    item.Quantity);

                if (newQuantity > _appSettings.Checkout.MaxQuantityPerItem)
                    throw new InvalidOperationException(
                        "Số lượng sản phẩm vượt quá giới hạn cho phép.");

                quantities[item.VariantId] = newQuantity;
            }

            await using var transaction =
                await BeginCartWriteTransactionAsync(
                    userId,
                    cancellationToken);

            CartMergeRecord? mergeRecord = null;

            try
            {
                // Kiểm tra request đã được xử lý trước đó.
                var alreadyProcessed = await _dbContext.CartMergeRecords
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.UserId == userId
                          && x.MergeId == request.MergeId,
                        cancellationToken);

                if (!alreadyProcessed)
                {
                    shouldLogActivity = true;
                    // Chỉ lấy những Variant còn hợp lệ để kinh doanh.
                    var variantIds = quantities.Keys.ToList();

                    var validVariantIds = await _dbContext.ProductVariants
                        .AsNoTracking()
                        .Where(x =>
                            variantIds.Contains(x.Id)
                            && x.IsActive
                            && !x.Product.IsDeleted
                            && x.Product.Status == ProductStatus.Active)
                        .Select(x => x.Id)
                        .ToListAsync(cancellationToken);

                    var validVariantIdSet = validVariantIds.ToHashSet();
                    mergedItemCount = validVariantIdSet.Count;
                    // Tạo MergeRecord trong cùng transaction.
                    mergeRecord = new CartMergeRecord
                    {
                        UserId = userId,
                        MergeId = request.MergeId,
                        CreatedAt = DateTime.UtcNow
                    };

                    _dbContext.CartMergeRecords.Add(mergeRecord);

                    // Lưu record trước để unique index bảo vệ idempotency.
                    // Chưa commit transaction.
                    await _dbContext.SaveChangesAsync(cancellationToken);

                    if (validVariantIdSet.Count > 0)
                    {
                        var cart = await GetOrCreateCartAsync(
                            userId,
                            cancellationToken);
                        cartIdTemp = cart.Id;
                        var existingItems = cart.CartItems
                            .ToDictionary(x => x.ProductVariantId);
                        var newItemCount = validVariantIdSet.Count(
    id => !existingItems.ContainsKey(id));

                        if (existingItems.Count + newItemCount > _appSettings.Checkout.MaxCartItems)
                        {
                            throw new InvalidOperationException("Giỏ hàng đã chứa số lượng sản phẩm tối đa.");
                        }
                        var now = DateTime.UtcNow;

                        foreach (var variantId in validVariantIdSet)
                        {
                            var quantity = quantities[variantId];

                            if (existingItems.TryGetValue(
                                variantId,
                                out var cartItem))
                            {
                                var newQuantity = AddQuantities(
                                    cartItem.Quantity,
                                    quantity);

                                if (newQuantity > _appSettings.Checkout.MaxQuantityPerItem)
                                    throw new InvalidOperationException(
                                        "Số lượng sản phẩm trong giỏ hàng vượt quá giới hạn cho phép.");

                                cartItem.Quantity = newQuantity;
                            }
                            else
                            {
                                cart.CartItems.Add(new CartItem
                                {
                                    ProductVariantId = variantId,
                                    Quantity = quantity,
                                    CreatedAt = now
                                });
                            }
                        }

                        cart.UpdatedAt = now;
                    }
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                if (shouldLogActivity)
                {
                    await TryLogActivityAsync(
                        ActivityType.UpdateData,
                        "CartMerge",
                        request.MergeId.ToString(),
                        $"Hợp nhất giỏ hàng Guest thành công. " +
                        $"MergeId={request.MergeId}, " +
                        $"số Variant hợp lệ={mergedItemCount}.");
                }
            }
            catch (DbUpdateException exception)
                when (IsDuplicateMergeId(exception))
            {
                await transaction.RollbackAsync(CancellationToken.None);

                if (mergeRecord != null)
                {
                    _dbContext.Entry(mergeRecord).State =
                        EntityState.Detached;
                }

                // Một request khác đã xử lý cùng MergeId.
                return await GetCartAsync(userId, cancellationToken);
            }
            catch (Exception ex)
            {
                LogCartException(ex, "Merge", userId, mergeId: request.MergeId);

                await transaction.RollbackAsync(CancellationToken.None);

                if (mergeRecord != null)
                {
                    _dbContext.Entry(mergeRecord).State =
                        EntityState.Detached;
                }

                throw;
            }

            return await GetCartAsync(userId, cancellationToken);
        }

        private async Task<IDbContextTransaction> BeginCartWriteTransactionAsync(
    string userId,
    CancellationToken cancellationToken)
        {
            var transaction = await _dbContext.Database
                .BeginTransactionAsync(cancellationToken);

            try
            {
                await _dbContext.Database.ExecuteSqlInterpolatedAsync(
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
                await _activityLogger.LogAsync(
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

        private void LogCartException(
    Exception exception,
    string operation,
    string userId,
    int? variantId = null,
    Guid? mergeId = null)
        {
            if (exception is OperationCanceledException)
                return;

            if (exception is InvalidOperationException)
            {
                _logger.LogWarning(
                    exception,
                    "Cart operation rejected. Operation: {Operation}, " +
                    "UserId: {UserId}, VariantId: {VariantId}, MergeId: {MergeId}",
                    operation,
                    userId,
                    variantId,
                    mergeId);

                return;
            }

            _logger.LogError(
                exception,
                "Cart operation failed. Operation: {Operation}, " +
                "UserId: {UserId}, VariantId: {VariantId}, MergeId: {MergeId}",
                operation,
                userId,
                variantId,
                mergeId);
        }
    }
}
