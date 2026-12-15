using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;
using Shared.Enums;
using Shared.Enums.Marketing;
using Shared.Interfaces.Checkout;
using Shared.Requests.Checkout;
using Shared.Responses;
using Shared.Responses.Checkout;
using Shared.AppSetting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Checkout
{
    public class CheckoutPricingService : ICheckoutPricingService
    {
        private readonly AppDbContext _context;
        private readonly AppSettings _appSettings;
        private readonly ILogger<ICheckoutPricingService> _logger;

        public CheckoutPricingService(AppDbContext context, IOptions<AppSettings> appSettings, ILogger<ICheckoutPricingService> logger)
        {
            _context = context;
            _appSettings = appSettings.Value;

            _logger = logger;
        }

        public async Task<ServiceResult<CheckoutPricingResponse>> CalculateAsync(
    string? userId,
    CheckoutPricingRequest request,
    CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                return ServiceResult<CheckoutPricingResponse>.Fail(
                    "Thông tin Checkout không hợp lệ.");
            }

            // 1. Lấy danh sách sản phẩm Checkout.
            var cartItems = await GetCheckoutItemsAsync(
                userId,
                request,
                cancellationToken);

            if (cartItems.Count == 0)
            {
                return ServiceResult<CheckoutPricingResponse>.Fail(
                    "Giỏ hàng không có sản phẩm.");
            }

            if (cartItems.Count > 100)
            {
                return ServiceResult<CheckoutPricingResponse>.Fail(
                    "Giỏ hàng vượt quá số lượng sản phẩm cho phép.");
            }

            if (cartItems.Any(x =>
                x.ProductVariantId <= 0 ||
                x.Quantity <= 0 ||
                x.Quantity > 999))
            {
                return ServiceResult<CheckoutPricingResponse>.Fail(
                    "Sản phẩm hoặc số lượng không hợp lệ.");
            }

            var variantIds = cartItems
                .Select(x => x.ProductVariantId)
                .Distinct()
                .ToList();

            // 2. Lấy thông tin Variant và Product.
            var variants = await _context.ProductVariants
                .AsNoTracking()
                .Where(x => variantIds.Contains(x.Id))
                .Include(x => x.Product)
                .ToListAsync(cancellationToken);

            if (variants.Count != variantIds.Count)
            {
                return ServiceResult<CheckoutPricingResponse>.Fail(
                    "Một hoặc nhiều sản phẩm không còn tồn tại.");
            }

            var variantDictionary = variants.ToDictionary(x => x.Id);

            foreach (var item in cartItems)
            {
                var variant = variantDictionary[item.ProductVariantId];

                if (!variant.IsActive ||
                    variant.Product == null ||
                    variant.Product.IsDeleted ||
                    variant.Product.Status != ProductStatus.Active)
                {
                    return ServiceResult<CheckoutPricingResponse>.Fail(
                        $"Sản phẩm {variant.Product?.Name ?? "không xác định"} hiện không còn kinh doanh.");
                }

                if (variant.Price <= 0)
                {
                    return ServiceResult<CheckoutPricingResponse>.Fail(
                        $"Giá bán của sản phẩm {variant.Product.Name} không hợp lệ.");
                }
            }

            // 3. Lấy tồn kho tại kho chính.
            var inventory = await _context.InventoryStocks
                .AsNoTracking()
                .Where(x =>
                    x.WarehouseId == WarehouseConstants.MainWarehouseId &&
                    variantIds.Contains(x.ProductVariantId))
                .GroupBy(x => x.ProductVariantId)
                .Select(g => new
                {
                    ProductVariantId = g.Key,
                    AvailableQuantity = g.Sum(x =>
                        x.AvailableQuantity - x.ReservedQuantity)
                })
                .ToDictionaryAsync(
                    x => x.ProductVariantId,
                    x => Math.Max(0, x.AvailableQuantity),
                    cancellationToken);

            // 4. Lấy Flash Sale đang diễn ra.
            var now = CommonHelper.GetVietnamNow();

            var flashSaleItems = await _context.FlashSaleItems
                .AsNoTracking()
                .Where(x =>
                    variantIds.Contains(x.ProductVariantId) &&
                    x.IsActive &&
                    x.FlashSale.IsPublished &&
                    !x.FlashSale.IsDeleted &&
                    x.FlashSale.StartAt <= now &&
                    x.FlashSale.EndAt > now)
                .Select(x => new
                {
                    x.Id,
                    x.EventId,
                    x.ProductVariantId,
                    ProductId = x.ProductVariant.ProductId,
                    x.SalePrice,
                    x.QuantityLimit,
                    x.SoldQuantity,
                    x.ReservedQuantity,
                    x.FlashSale.StartAt,
                    x.FlashSale.EndAt
                })
                .ToListAsync(cancellationToken);

            // 5. Lấy cấu hình giới hạn mua theo Product của từng Flash Sale.
            var flashSaleEventIds = flashSaleItems
                .Select(x => x.EventId)
                .Distinct()
                .ToList();

            var flashSaleProducts = flashSaleEventIds.Count > 0
                ? await _context.FlashSaleProducts
                    .AsNoTracking()
                    .Where(x => flashSaleEventIds.Contains(x.EventId))
                    .ToListAsync(cancellationToken)
                : [];

            var flashSaleProductDictionary = flashSaleProducts
                .GroupBy(x => (x.EventId, x.ProductId))
                .ToDictionary(
                    g => g.Key,
                    g => g.First());

            // 6. Lấy số lượng khách đã mua trong Flash Sale.
            // OrderLimit được tính chung cho các Variant thuộc cùng Product.
            var purchasedQuantities = new Dictionary<
                (int FlashSaleId, int ProductId), int>();

            if (!string.IsNullOrWhiteSpace(userId) &&
                flashSaleEventIds.Count > 0)
            {
                var productIds = flashSaleItems
                    .Select(x => x.ProductId)
                    .Distinct()
                    .ToList();

                var purchasedData = await _context.OrderItems
                    .AsNoTracking()
                    .Where(x =>
                        x.FlashSaleId.HasValue &&
                        flashSaleEventIds.Contains(x.FlashSaleId.Value) &&
                        productIds.Contains(x.ProductVariant.ProductId) &&
                        x.Order.UserId == userId &&
                        x.Order.Status != OrderStatus.Cancelled &&
                        x.Order.Status != OrderStatus.Returned &&
                        x.Order.Status != OrderStatus.Refunded &&
                        x.Order.PaymentStatus != PaymentStatus.Failed &&
                        x.Order.PaymentStatus != PaymentStatus.Cancelled &&
                        x.Order.PaymentStatus != PaymentStatus.Refunded)
                    .GroupBy(x => new
                    {
                        FlashSaleId = x.FlashSaleId!.Value,
                        x.ProductVariant.ProductId
                    })
                    .Select(g => new
                    {
                        g.Key.FlashSaleId,
                        g.Key.ProductId,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToListAsync(cancellationToken);

                purchasedQuantities = purchasedData.ToDictionary(
                    x => (x.FlashSaleId, x.ProductId),
                    x => x.Quantity);
            }

            // 7. Tính giới hạn mua Flash Sale còn lại của khách.
            // OrderLimit = null nghĩa là không giới hạn.
            var remainingOrderLimits = flashSaleProducts
                .Where(x => x.OrderLimit.HasValue)
                .GroupBy(x => (x.EventId, x.ProductId))
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        var flashSaleProduct = g.First();

                        var purchasedQuantity = purchasedQuantities.GetValueOrDefault(
                            (flashSaleProduct.EventId, flashSaleProduct.ProductId));

                        return Math.Max(
                            0,
                            flashSaleProduct.OrderLimit!.Value - purchasedQuantity);
                    });

            var response = new CheckoutPricingResponse
            {
                CanCheckout = true
            };

            // Gom Flash Sale theo Variant để tránh lọc toàn bộ danh sách trong mỗi vòng lặp.
            var flashSaleItemsByVariant = flashSaleItems
                .GroupBy(x => x.ProductVariantId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.StartAt)
                          .ThenByDescending(x => x.Id)
                          .ToList());

            // 8. Tính giá từng sản phẩm.
            foreach (var item in cartItems)
            {
                var variant = variantDictionary[item.ProductVariantId];

                var availableStock = inventory.GetValueOrDefault(
                    item.ProductVariantId);

                var hasEnoughStock = availableStock >= item.Quantity;

                var originalPrice = variant.Price;

                var flashSaleQuantity = 0;
                var normalPriceQuantity = item.Quantity;

                int? flashSaleId = null;
                decimal? flashSalePrice = null;

                decimal flashSaleDiscount = 0;
                var lineTotal = originalPrice * item.Quantity;

                // Lấy Flash Sale của Variant hiện tại.
                var availableFlashSaleItems =
                    flashSaleItemsByVariant.GetValueOrDefault(item.ProductVariantId)
                    ?? [];

                // Chỉ chọn Flash Sale có giá thấp hơn giá bán hiện tại.
                var flashSale = availableFlashSaleItems.FirstOrDefault(x =>
                {
                    if (x.SalePrice <= 0 || x.SalePrice >= originalPrice)
                    {
                        return false;
                    }

                    var remainingQuota = Math.Max(
                        0,
                        x.QuantityLimit - x.SoldQuantity - x.ReservedQuantity);

                    if (remainingQuota <= 0)
                    {
                        return false;
                    }

                    var key = (x.EventId, variant.ProductId);

                    // Không có cấu hình FlashSaleProduct:
                    // không áp dụng giới hạn OrderLimit cấp Product.
                    if (flashSaleProductDictionary.TryGetValue(
                        key,
                        out var flashSaleProduct) &&
                        flashSaleProduct.OrderLimit.HasValue)
                    {
                        return remainingOrderLimits.GetValueOrDefault(key) > 0;
                    }

                    return true;
                });

                if (flashSale != null)
                {
                    var key = (flashSale.EventId, variant.ProductId);

                    // Giới hạn quota của Variant.
                    var remainingFlashSaleQuota = Math.Max(
                        0,
                        flashSale.QuantityLimit -
                        flashSale.SoldQuantity -
                        flashSale.ReservedQuantity);

                    flashSaleQuantity = Math.Min(
                        item.Quantity,
                        remainingFlashSaleQuota);

                    // Giới hạn mua chung theo Product.
                    if (flashSaleProductDictionary.TryGetValue(
                        key,
                        out var flashSaleProduct) &&
                        flashSaleProduct.OrderLimit.HasValue)
                    {
                        var remainingLimit = remainingOrderLimits.GetValueOrDefault(key);

                        flashSaleQuantity = Math.Min(
                            flashSaleQuantity,
                            remainingLimit);

                        // Trừ số lượng đã sử dụng để các Variant khác
                        // của cùng Product dùng chung giới hạn.
                        remainingOrderLimits[key] = Math.Max(
                            0,
                            remainingLimit - flashSaleQuantity);
                    }

                    normalPriceQuantity = item.Quantity - flashSaleQuantity;

                    if (flashSaleQuantity > 0)
                    {
                        flashSaleId = flashSale.EventId;
                        flashSalePrice = flashSale.SalePrice;

                        flashSaleDiscount =
                            (originalPrice - flashSale.SalePrice) *
                            flashSaleQuantity;

                        lineTotal =
                            flashSale.SalePrice * flashSaleQuantity +
                            originalPrice * normalPriceQuantity;
                    }
                }

                // Thông báo khi Flash Sale không áp dụng được.
                if (availableFlashSaleItems.Any(x =>
                        x.SalePrice > 0 &&
                        x.SalePrice < originalPrice) &&
                    flashSaleQuantity == 0)
                {
                    response.Warnings.Add(
                        $"Flash Sale của sản phẩm {variant.Product.Name} " +
                        "đã hết quota hoặc khách đã đạt giới hạn mua. Giá thường được áp dụng.");
                }
                else if (flashSaleQuantity > 0 &&
                         normalPriceQuantity > 0)
                {
                    response.Warnings.Add(
                        $"Sản phẩm {variant.Product.Name}: chỉ có {flashSaleQuantity} " +
                        "sản phẩm được áp dụng giá Flash Sale; số lượng còn lại áp dụng giá thường.");
                }

                // UnitPrice chỉ là giá trung bình để hiển thị Checkout.
                // Khi tạo Order phải tách riêng dòng Flash Sale và dòng giá thường.
                var unitPrice = lineTotal / item.Quantity;

                var itemResponse = new CheckoutPricingItemResponse
                {
                    ProductVariantId = variant.Id,
                    ProductId = variant.ProductId,

                    ProductName = variant.Product.Name,
                    VariantName = variant.Name,
                    Sku = variant.Sku,

                    Quantity = item.Quantity,
                    AvailableStock = availableStock,
                    IsAvailable = hasEnoughStock,

                    OriginalPrice = originalPrice,
                    UnitPrice = unitPrice,
                    FlashSaleId = flashSaleId,
                    FlashSalePrice = flashSalePrice,
                    FlashSaleQuantity = flashSaleQuantity,
                    NormalUnitPrice = variant.Price,
                    NormalPriceQuantity = normalPriceQuantity,

                    FlashSaleDiscount = flashSaleDiscount,
                    FinalAmount = lineTotal
                };

                if (!hasEnoughStock)
                {
                    response.CanCheckout = false;

                    itemResponse.Warnings.Add(
                        $"Chỉ còn {availableStock} sản phẩm trong kho.");

                    response.Warnings.Add(
                        $"Sản phẩm {variant.Product.Name} không đủ tồn kho.");
                }

                response.Items.Add(itemResponse);

                response.Subtotal += originalPrice * item.Quantity;
                response.FlashSaleDiscount += flashSaleDiscount;
            }
            // 9. Lấy khối lượng các biến thể.
            var weightResult = await GetVariantWeightsAsync(
                variantIds,
                cancellationToken);

            if (!weightResult.Succeeded)
            {
                response.CanCheckout = false;
                response.Warnings.AddRange(
      weightResult.Errors
          .Select(x => x.Message)
          .Where(x => !string.IsNullOrWhiteSpace(x)));
                if (response.Warnings.Count == 0)
                {
                    response.Warnings.Add(
                        "Không thể xác định khối lượng sản phẩm.");
                }
                return ServiceResult<CheckoutPricingResponse>.Success(response);
            }

            var variantWeights = weightResult.Data;
            response.TotalWeightGram = cartItems.Sum(item => (long)variantWeights[item.ProductVariantId] * item.Quantity);
            // 10. Lấy phương thức vận chuyển.
            var shippingMethod = request.ShippingMethodId.HasValue
     ? await _context.ShippingMethods
         .AsNoTracking()
         .FirstOrDefaultAsync(
             x => x.Id == request.ShippingMethodId.Value && x.IsActive,
             cancellationToken)
     : await _context.ShippingMethods
         .AsNoTracking()
         .FirstOrDefaultAsync(
             x => x.Code == "STANDARD" && x.IsActive,
             cancellationToken);

            if (shippingMethod == null)
            {
                response.CanCheckout = false;
                response.Warnings.Add(
                    "Không tìm thấy phương thức vận chuyển phù hợp.");

                return ServiceResult<CheckoutPricingResponse>.Success(response);
            }

            // Kiểm tra EXPRESS có áp dụng cho tỉnh nhận hàng không.
            if (shippingMethod.Code == "EXPRESS")
            {
                var provinceCode = request.ProvinceCode?.Trim();

                var isExpressAvailable = !string.IsNullOrWhiteSpace(provinceCode)
                    && await (
                        from mapping in _context.ShippingZoneProvinces
                        join rate in _context.ShippingRates
                            on mapping.ShippingZoneId equals rate.ShippingZoneId
                        where mapping.ProvinceCode == provinceCode
                              && rate.ShippingMethodId == shippingMethod.Id
                        select mapping.Id
                    ).AnyAsync(cancellationToken);

                if (!isExpressAvailable)
                {
                    response.CanCheckout = false;
                    response.Warnings.Add(
                        "Giao hàng nhanh hiện không áp dụng cho địa chỉ này. Vui lòng chọn giao hàng tiêu chuẩn.");

                    return ServiceResult<CheckoutPricingResponse>.Success(response);
                }
            }
            // 11. Tính phí vận chuyển theo khu vực và khối lượng.
            var shippingResult = await CalculateShippingFeeAsync(
     request.ProvinceCode,
     shippingMethod.Id,
     variantWeights,
     cartItems,
     cancellationToken);

            if (!shippingResult.Succeeded)
            {
                response.CanCheckout = false;
                response.Warnings.AddRange(shippingResult.Errors
            .Select(x => x.Message)
            .Where(x => !string.IsNullOrWhiteSpace(x)));
                if (response.Warnings.Count == 0)
                {
                    response.Warnings.Add(
                        "Không thể tính phí vận chuyển.");
                }
                return ServiceResult<CheckoutPricingResponse>.Success(response);
            }

            response.ShippingFee = shippingResult.Data;
            response.FinalShippingFee = response.ShippingFee;

            

            response.ShippingMethodId = shippingMethod.Id;
            response.ShippingMethodName = shippingMethod.Name;
            response.EstimatedMinDays = shippingMethod.EstimatedMinDays;
            response.EstimatedMaxDays = shippingMethod.EstimatedMaxDays;

            // 12. Áp dụng Promotion trước Coupon.
            var promotionResult = await ApplyPromotionsAsync(
                userId,
                response,
                response.ShippingFee,
                cancellationToken);

            response.PromotionDiscount = promotionResult.ProductDiscount;
            response.PromotionShippingDiscount = promotionResult.ShippingDiscount;

            response.AppliedDiscounts.AddRange(
                promotionResult.AppliedDiscounts);

            // 13. Áp dụng Coupon sau Promotion.
            var couponResult = await ApplyCouponAsync(
                userId,
                request.CouponCode,
                response,
                response.ShippingFee,
                promotionResult.HasAppliedPromotion,
                promotionResult.AllowsCouponCombination,
                cancellationToken);

            response.CouponDiscount = couponResult.ProductDiscount;

            response.AppliedDiscounts.AddRange(
                couponResult.AppliedDiscounts);

            // 14. Tổng hợp giá trị quà tặng.
            response.GiftValue = response.Items
                .Where(x => x.IsGift)
                .Sum(x => x.GiftValue);

            // 15. Tổng hợp giảm giá vận chuyển.
            response.ShippingDiscount = Math.Min(
                response.ShippingFee,
                promotionResult.ShippingDiscount +
                couponResult.ShippingDiscount);

            response.FinalShippingFee = Math.Max(
                0m,
                response.ShippingFee - response.ShippingDiscount);

            // 16. Tổng hợp số tiền cuối cùng.
            response.TotalDiscount =
                response.FlashSaleDiscount +
                response.PromotionDiscount +
                response.CouponDiscount +
                response.ShippingDiscount;

            response.FinalAmount =
                response.Items.Sum(x => x.FinalAmount) +
                response.FinalShippingFee;

            return ServiceResult<CheckoutPricingResponse>.Success(response);
        }
        private async Task<ServiceResult<Dictionary<int, int>>> GetVariantWeightsAsync(
    List<int> variantIds,
    CancellationToken cancellationToken = default)
        {
            if (variantIds == null || variantIds.Count == 0)
            {
                return ServiceResult<Dictionary<int, int>>.Fail(
                    "Không tìm thấy sản phẩm cần tính khối lượng.");
            }
            var variantNames = await _context.ProductVariants
    .AsNoTracking()
    .Where(x => variantIds.Contains(x.Id))
    .Select(x => new
    {
        x.Id,
        ProductName = x.Product.Name
    })
    .ToDictionaryAsync(
        x => x.Id,
        x => x.ProductName,
        cancellationToken);
            var weightAttributes = await _context.VariantAttributes.AsNoTracking()
             .Where(x => variantIds.Contains(x.ProductVariantId) &&
                 EF.Functions.ILike(x.AttributeValue.Attribute.Code, _appSettings.Shipping.WeightAttributeCode) && !x.AttributeValue.Attribute.IsDeleted)
             .Select(x => new
             {
                 x.ProductVariantId,
                 x.AttributeValue.Value
             }).ToListAsync(cancellationToken);

            var weights = new Dictionary<int, int>();

            foreach (var variantId in variantIds.Distinct())
            {
                var values = weightAttributes
                    .Where(x => x.ProductVariantId == variantId)
                    .ToList();

                var productName = variantNames.TryGetValue(
    variantId, out var name)
        ? name
        : $"Sản phẩm có mã biến thể {variantId}";

                if (values.Count != 1)
                {
                    return ServiceResult<Dictionary<int, int>>.Fail(
                        values.Count == 0
                            ? $"Sản phẩm \"{productName}\" chưa được khai báo khối lượng."
                            : $"Sản phẩm \"{productName}\" có nhiều giá trị khối lượng.");
                }

                if (!int.TryParse(values[0].Value, out var weight) || weight <= 0)
                {
                    return ServiceResult<Dictionary<int, int>>.Fail(
    $"Khối lượng sản phẩm \"{productName}\" không hợp lệ.");
                }

                weights.Add(variantId, weight);
            }

            return ServiceResult<Dictionary<int, int>>.Success(weights);
        }

        private async Task<ServiceResult<decimal>> CalculateShippingFeeAsync(
    string? provinceCode, int shippingMethodId,
    Dictionary<int, int> variantWeights,
    List<CheckoutPricingItemRequest> cartItems,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(provinceCode))
            {
                return ServiceResult<decimal>.Fail(
                    "Vui lòng chọn tỉnh/thành phố giao hàng.");
            }
            provinceCode = provinceCode.Trim().PadLeft(2, '0');
            if (cartItems == null || cartItems.Count == 0)
            {
                return ServiceResult<decimal>.Fail(
                    "Không có sản phẩm để tính phí vận chuyển.");
            }

            if (variantWeights == null || variantWeights.Count == 0)
            {
                return ServiceResult<decimal>.Fail(
                    "Không xác định được khối lượng sản phẩm.");
            }

            long totalWeight = 0;

            foreach (var item in cartItems)
            {
                if (!variantWeights.TryGetValue(item.ProductVariantId, out var weight)
                    || weight <= 0)
                {
                    return ServiceResult<decimal>.Fail(
                        $"Không xác định được khối lượng biến thể {item.ProductVariantId}.");
                }

                if (item.Quantity <= 0)
                {
                    return ServiceResult<decimal>.Fail(
                        "Số lượng sản phẩm không hợp lệ.");
                }

                totalWeight += (long)weight * item.Quantity;
            }

            if (totalWeight <= 0)
            {
                return ServiceResult<decimal>.Fail(
                    "Không xác định được khối lượng đơn hàng.");
            }

                //if (totalWeight > 10000)
                //{
                //    return ServiceResult<decimal>.Fail(
                //        "Đơn hàng vượt quá khối lượng vận chuyển tối đa 10kg.");
                //}

            var zone = await _context.ShippingZoneProvinces
                .AsNoTracking()
                .Where(x =>
                    x.ProvinceCode == provinceCode &&
                    x.ShippingZone.IsActive)
                .Select(x => x.ShippingZone)
                .FirstOrDefaultAsync(cancellationToken);

            if (zone == null)
            {
                return ServiceResult<decimal>.Fail(
                    "Hiện chưa hỗ trợ giao hàng đến địa chỉ này.");
            }
            var fee = await _context.ShippingRates
    .AsNoTracking()
    .Where(x =>
        x.ShippingZoneId == zone.Id &&
        x.ShippingMethodId == shippingMethodId &&
        totalWeight >= x.FromWeightGram &&
        totalWeight <= x.ToWeightGram)
    .Select(x => (decimal?)x.Fee)
    .FirstOrDefaultAsync(cancellationToken);

            if (!fee.HasValue)
            {
                _logger.LogWarning(
         "Missing shipping rate. ZoneId={ZoneId}, MethodId={MethodId}, Weight={Weight}",
         zone.Id,
         shippingMethodId,
         totalWeight);

                return ServiceResult<decimal>.Fail(
                    _appSettings.Shipping.MissingRateMessage);
            }
            
            return ServiceResult<decimal>.Success(fee.Value);
        }

        private async Task<List<CheckoutPricingItemRequest>>
            GetCheckoutItemsAsync(
                string? userId,
                CheckoutPricingRequest request,
                CancellationToken cancellationToken)
        {
            List<CheckoutPricingItemRequest> items;

            if (!string.IsNullOrWhiteSpace(userId))
            {
                // Thành viên: luôn lấy dữ liệu từ Cart trong database.
                items = await _context.Carts
                    .AsNoTracking()
                    .Where(x => x.UserId == userId)
                    .SelectMany(x => x.CartItems)
                    .Select(x => new CheckoutPricingItemRequest
                    {
                        ProductVariantId = x.ProductVariantId,
                        Quantity = x.Quantity
                    })
                    .ToListAsync(cancellationToken);
            }
            else
            {
                // Guest: lấy variant và quantity từ localStorage gửi lên.
                items = (request.Items ?? [])
                .Select(x => new CheckoutPricingItemRequest
                {
                    ProductVariantId = x.ProductVariantId,
                    Quantity = x.Quantity
                })
                .ToList();
            }
            var groupedItems = items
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
                return [];
            }

            return groupedItems
                .Select(x => new CheckoutPricingItemRequest
                {
                    ProductVariantId = x.ProductVariantId,
                    Quantity = (int)x.Quantity
                })
                .ToList();
        }

        private class PromotionCalculationResult
        {
            public decimal ProductDiscount { get; set; }
            public decimal ShippingDiscount { get; set; }
            
            public bool HasAppliedPromotion { get; set; }
            // Chỉ cho phép Coupon kết hợp khi tất cả Promotion đã áp dụng đều cho phép.
            public bool AllowsCouponCombination { get; set; } = true;

            public List<AppliedDiscountResponse> AppliedDiscounts { get; set; } = [];
        }

        private class PromotionUsageCount
        {
            public int PromotionId { get; set; }

            public int TotalUsage { get; set; }

            public int UserUsage { get; set; }
        }

        private async Task<PromotionCalculationResult> ApplyPromotionsAsync(
    string? userId,
    CheckoutPricingResponse response,
    decimal shippingFee,
    CancellationToken cancellationToken)
        {
            var result = new PromotionCalculationResult();

            var now = CommonHelper.GetVietnamNow();

            // 1. Lấy các Promotion đang hoạt động.
            var promotions = await _context.Promotions
                .AsNoTracking()
                .Where(x =>
                    x.IsPublished &&
                    !x.IsDeleted &&
                    x.StartAt <= now &&
                    x.EndAt > now)
                .Include(x => x.PromotionProducts)
                .Include(x => x.PromotionCategories)
                .Include(x => x.PromotionRewardProducts)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

            if (promotions.Count == 0)
                return result;

            var promotionIds = promotions
                .Select(x => x.Id)
                .ToList();

            // 2. Đếm lượt sử dụng.
            // Reserved và Applied đều được tính.
            var usageQuery = _context.PromotionUsages
                .AsNoTracking()
                .Where(x =>
                    promotionIds.Contains(x.PromotionId) &&
                    (x.Status == PromotionUsageStatus.Reserved ||
                     x.Status == PromotionUsageStatus.Applied));

            var totalUsage = await usageQuery
                .GroupBy(x => x.PromotionId)
                .Select(g => new
                {
                    PromotionId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.PromotionId,
                    x => x.Count,
                    cancellationToken);

            var userUsage = new Dictionary<int, int>();

            if (!string.IsNullOrWhiteSpace(userId))
            {
                userUsage = await usageQuery
                    .Where(x => x.UserId == userId)
                    .GroupBy(x => x.PromotionId)
                    .Select(g => new
                    {
                        PromotionId = g.Key,
                        Count = g.Count()
                    })
                    .ToDictionaryAsync(
                        x => x.PromotionId,
                        x => x.Count,
                        cancellationToken);
            }

            // 3. Lấy CategoryId của các sản phẩm trong Checkout.
            var productIds = response.Items
                .Where(x => !x.IsGift)
                .Select(x => x.ProductId)
                .Distinct()
                .ToList();

            var productCategories = await _context.Products
                .AsNoTracking()
                .Where(x => productIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.CategoryId
                })
                .ToDictionaryAsync(
                    x => x.Id,
                    x => x.CategoryId,
                    cancellationToken);

            // 4. Xây dựng danh sách Promotion có thể áp dụng.
            var candidates = new List<(
                Promotion Promotion,
                List<CheckoutPricingItemResponse> Items,
                decimal EligibleAmount,
                decimal ProductDiscount,
                decimal ShippingDiscount,
                decimal BenefitValue,
                List<CheckoutPricingItemResponse> GiftItems
            )>();

            // Tổng giá trị hàng hóa sau Flash Sale, trước Promotion.
            var orderAmount = response.Items
                .Where(x => !x.IsGift)
                .Sum(x => x.FinalAmount);

            foreach (var promotion in promotions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Kiểm tra giới hạn sử dụng toàn hệ thống.
                var usedCount = totalUsage.GetValueOrDefault(promotion.Id);

                if (promotion.UsageLimit.HasValue &&
                    usedCount >= promotion.UsageLimit.Value)
                {
                    continue;
                }

                // Kiểm tra giới hạn sử dụng theo người dùng.
                if (promotion.UsageLimitPerUser.HasValue)
                {
                    // Khách chưa đăng nhập không áp dụng Promotion
                    // có giới hạn lượt sử dụng theo người dùng.
                    if (string.IsNullOrWhiteSpace(userId))
                        continue;

                    var userUsedCount = userUsage.GetValueOrDefault(
                        promotion.Id);

                    if (userUsedCount >= promotion.UsageLimitPerUser.Value)
                        continue;
                }

                // Sản phẩm hợp lệ để xét Promotion.
                var eligibleItems = response.Items
                    .Where(x =>
                        !x.IsGift &&
                        x.IsAvailable &&
                        x.FinalAmount > 0 &&
                        IsPromotionEligible(
                            promotion,
                            x,
                            productCategories))
                    .ToList();

                if (eligibleItems.Count == 0)
                    continue;

                var eligibleAmount = eligibleItems.Sum(x => x.FinalAmount);

                if (eligibleAmount <= 0)
                    continue;

                // Kiểm tra giá trị đơn hàng tối thiểu.
                // Áp dụng thống nhất cho tất cả loại Promotion.
                if (promotion.MinimumOrderAmount.HasValue &&
                    eligibleAmount < promotion.MinimumOrderAmount.Value)
                {
                    continue;
                }

                // 5. Promotion miễn phí vận chuyển.
                if (promotion.PromotionType == PromotionType.FreeShipping)
                {
                    if (shippingFee <= 0)
                        continue;

                    var shippingDiscount = CalculateShippingDiscount(
                        shippingFee,
                        promotion.MaximumShippingDiscount);

                    if (shippingDiscount <= 0)
                        continue;

                    candidates.Add((
                         promotion,
                         eligibleItems,
                         eligibleAmount,
                         0m,                         // ProductDiscount
                         shippingDiscount,           // ShippingDiscount
                         shippingDiscount,           // BenefitValue
                         new List<CheckoutPricingItemResponse>() // GiftItems
                     ));

                    continue;
                }

                // 6. Promotion mua X tặng Y.
                if (promotion.PromotionType == PromotionType.BuyXGetY)
                {
                    var purchasedQuantity = eligibleItems
                        .Sum(x => x.Quantity);

                    if (purchasedQuantity <= 0)
                        continue;

                    var giftItems = await BuildGiftItemsAsync(
                        promotion,
                        purchasedQuantity,
                        cancellationToken);

                    // Giá trị quà tặng được tính theo giá bán hiện tại
                    // của các sản phẩm quà tặng.
                    if (giftItems.Count == 0)
                        continue;
                    var giftValue = giftItems.Sum(x => x.GiftValue);
                    candidates.Add((
                        promotion,
                        eligibleItems,
                        eligibleAmount,
                        0m,
                        0m,
                        giftValue,
                        giftItems
                    ));

                    continue;
                }

                // 7. Promotion giảm phần trăm hoặc số tiền cố định.
                var discount = CalculatePromotionDiscount(
                    promotion,
                    eligibleAmount);

                if (discount <= 0)
                {
                    response.Warnings.Add(
                        "Mã giảm giá không tạo ra giá trị giảm hợp lệ cho đơn hàng này.");

                    return result;
                }

                candidates.Add((
                    promotion,
                    eligibleItems,
                    eligibleAmount,
                    discount,
                    0m,
                    discount,
                    new List<CheckoutPricingItemResponse>()
                ));
            }

            if (candidates.Count == 0)
                return result;

            // 8. Xác định Promotion được áp dụng.
            //
            // Nếu tất cả Promotion đều cho phép kết hợp:
            // áp dụng lần lượt theo SortOrder.
            //
            // Nếu có Promotion không cho phép kết hợp:
            // chỉ chọn Promotion có tổng mức giảm tốt nhất.
            var canCombine = candidates.All(
                x => x.Promotion.CanCombineWithOtherPromotions);

            var selectedPromotions = canCombine
                ? candidates
                : candidates
                    .OrderByDescending(x => x.BenefitValue)
                    .ThenBy(x => x.Promotion.SortOrder)
                    .ThenBy(x => x.Promotion.Id)
                    .Take(1)
                    .ToList();

            // Chỉ lưu các Promotion thực sự tạo ra giảm giá.
            var appliedPromotions = new List<Promotion>();

            // 9. Áp dụng Promotion theo thứ tự.
            foreach (var candidate in selectedPromotions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var promotion = candidate.Promotion;

                var productDiscount = 0m;
                var shippingDiscount = 0m;
                var isPromotionApplied = false;

                switch (promotion.PromotionType)
                {
                    case PromotionType.FreeShipping:
                        {
                            var remainingShipping = Math.Max(
                                0m,
                                shippingFee - result.ShippingDiscount);

                            shippingDiscount = CalculateShippingDiscount(
                                remainingShipping,
                                promotion.MaximumShippingDiscount);
                            if (shippingDiscount > 0)
                                isPromotionApplied = true;
                            break;
                        }

                    case PromotionType.BuyXGetY:
                        {
                            if (candidate.GiftItems.Count == 0)
                                break;

                            foreach (var gift in candidate.GiftItems)
                            {
                                response.Items.Add(gift);

                                if (!gift.IsAvailable)
                                {
                                    response.CanCheckout = false;
                                    response.Warnings.AddRange(gift.Warnings);
                                }
                            }

                            // Buy X Get Y được xem là Promotion đã áp dụng,
                            // dù không giảm trực tiếp số tiền thanh toán.
                            isPromotionApplied = true;

                            break;
                        }

                    case PromotionType.Percentage:
                    case PromotionType.FixedAmount:
                        {
                            // Tính lại trên giá trị còn lại sau các Promotion
                            // đã áp dụng trước đó.
                            var currentEligibleItems = response.Items
                                .Where(x =>
                                    !x.IsGift &&
                                    x.IsAvailable &&
                                    x.FinalAmount > 0 &&
                                    IsPromotionEligible(
                                        promotion,
                                        x,
                                        productCategories))
                                .ToList();

                            var currentEligibleAmount = currentEligibleItems
                                .Sum(x => x.FinalAmount);

                            if (currentEligibleAmount <= 0)
                                break;
                            if (promotion.MinimumOrderAmount.HasValue && currentEligibleAmount < promotion.MinimumOrderAmount.Value)
                            {
                                break;
                            }
                            productDiscount = CalculatePromotionDiscount(
                                promotion,
                                currentEligibleAmount);
                            if (productDiscount > 0)
                                isPromotionApplied = true;
                            if (productDiscount <= 0)
                                break;

                            ApplyDiscountToItems(
                                currentEligibleItems,
                                promotion,
                                productDiscount,
                                productCategories);

                            break;
                        }
                }

                // Không ghi nhận Promotion nếu thực tế không giảm được tiền.
                if (!isPromotionApplied)
                    continue;

                result.ProductDiscount += productDiscount;
                result.ShippingDiscount += shippingDiscount;

                appliedPromotions.Add(promotion);

                result.AppliedDiscounts.Add(
                    new AppliedDiscountResponse
                    {
                        Type = "Promotion",
                        ReferenceId = promotion.Id,
                        Name = promotion.Name,
                        DiscountAmount = productDiscount + shippingDiscount
                    });
            }

            // 10. Trả kết quả kết hợp Coupon.
            result.HasAppliedPromotion = appliedPromotions.Count > 0;

            // Chỉ những Promotion thực sự được áp dụng mới ảnh hưởng
            // đến điều kiện kết hợp Coupon.
            result.AllowsCouponCombination = appliedPromotions.All(
                x => x.CanCombineWithCoupons);

            result.ShippingDiscount = Math.Min(
                Math.Max(0m, result.ShippingDiscount),
                Math.Max(0m, shippingFee));

            return result;
        }

        private static bool IsPromotionEligible(
    Promotion promotion,
    CheckoutPricingItemResponse item,
    Dictionary<int, int> productCategories)
        {
            return promotion.PromotionScope switch
            {
                PromotionScope.Order => true,

                PromotionScope.AllProducts => true,

                PromotionScope.Products =>
                    promotion.PromotionProducts.Any(x =>
                        x.ProductId == item.ProductId),

                PromotionScope.Categories =>
                    productCategories.TryGetValue(
                        item.ProductId,
                        out var categoryId) &&
                    promotion.PromotionCategories.Any(x =>
                        x.CategoryId == categoryId),

                _ => false
            };
        }

        private static decimal CalculatePromotionDiscount(
    Promotion promotion,
    decimal eligibleAmount)
        {
            decimal discount = promotion.PromotionType switch
            {
                PromotionType.Percentage =>
                    eligibleAmount * promotion.DiscountValue / 100m,

                PromotionType.FixedAmount =>
                    promotion.DiscountValue,

                _ => 0
            };

            if (promotion.MaximumDiscountAmount.HasValue)
            {
                discount = Math.Min(
                    discount,
                    promotion.MaximumDiscountAmount.Value);
            }

            return Math.Round(
                Math.Clamp(discount, 0, eligibleAmount),
                2,
                MidpointRounding.AwayFromZero);
        }

        private static decimal CalculateShippingDiscount(
            decimal shippingFee,
            decimal? maximumDiscount)
        {
            if (shippingFee <= 0)
                return 0;

            var discount = maximumDiscount.HasValue
                ? Math.Min(shippingFee, maximumDiscount.Value)
                : shippingFee;

            return Math.Round(
                Math.Max(0, discount),
                2,
                MidpointRounding.AwayFromZero);
        }

        private static void ApplyDiscountToItems(
     List<CheckoutPricingItemResponse> items,
     Promotion promotion,
     decimal discount,
     Dictionary<int, int> productCategories)
        {
            var eligibleItems = items
                .Where(x =>
                    !x.IsGift &&
                    x.IsAvailable &&
                    x.FinalAmount > 0 &&
                    IsPromotionEligible(promotion, x, productCategories))
                .ToList();

            var eligibleAmount = eligibleItems.Sum(x => x.FinalAmount);

            if (eligibleAmount <= 0 || discount <= 0)
                return;

            discount = Math.Min(discount, eligibleAmount);

            var remainingDiscount = discount;

            for (var i = 0; i < eligibleItems.Count; i++)
            {
                var item = eligibleItems[i];

                var itemDiscount = i == eligibleItems.Count - 1
                    ? remainingDiscount
                    : Math.Round(
                        discount * item.FinalAmount / eligibleAmount,
                        2,
                        MidpointRounding.AwayFromZero);

                itemDiscount = Math.Clamp(
                    itemDiscount,
                    0m,
                    Math.Min(item.FinalAmount, remainingDiscount));

                item.PromotionDiscount += itemDiscount;
                item.FinalAmount -= itemDiscount;

                remainingDiscount -= itemDiscount;
            }
        }

        private class CouponCalculationResult
        {
            public decimal ProductDiscount { get; set; }
            public decimal ShippingDiscount { get; set; }

            public List<AppliedDiscountResponse> AppliedDiscounts { get; set; } = [];
        }

        private async Task<CouponCalculationResult> ApplyCouponAsync(
    string? userId,
    string? couponCode,
    CheckoutPricingResponse response,
    decimal shippingFee,
    bool hasAppliedPromotion,
    bool promotionsAllowCouponCombination,
    CancellationToken cancellationToken = default)
        {
            var result = new CouponCalculationResult();

            if (string.IsNullOrWhiteSpace(couponCode))
                return result;

            var code = couponCode.Trim().ToUpperInvariant();

            // 1. Lấy Coupon.
            var coupon = await _context.Coupons
                .AsNoTracking()
                .Include(x => x.CouponProducts)
                .Include(x => x.CouponCategories)
                .FirstOrDefaultAsync(
                    x => x.Code == code &&
                         x.IsPublished &&
                         !x.IsDeleted,
                    cancellationToken);

            if (coupon == null)
            {
                response.Warnings.Add("Mã giảm giá không tồn tại hoặc hiện không khả dụng.");
                return result;
            }
            // 2. Kiểm tra thời gian áp dụng.
            var now = CommonHelper.GetVietnamNow();

            if (coupon.StartAt > now)
            {
                response.Warnings.Add("Mã giảm giá chưa đến thời gian áp dụng.");
                return result;
            }

            if (coupon.EndAt <= now)
            {
                response.Warnings.Add("Mã giảm giá đã hết hạn.");
                return result;
            }

            // 3. Kiểm tra điều kiện kết hợp Promotion và Coupon.
            if (hasAppliedPromotion &&
    (!promotionsAllowCouponCombination ||
     !coupon.CanCombineWithPromotions))
{
    response.Warnings.Add(
        "Mã giảm giá không được áp dụng vì không thể kết hợp với chương trình khuyến mãi hiện tại.");

    return result;
}

            // 4. Kiểm tra lượt sử dụng toàn hệ thống.
            var usageQuery = _context.CouponUsages
                .AsNoTracking()
                .Where(x =>
                    x.CouponId == coupon.Id &&
                    (x.Status == CouponUsageStatus.Reserved ||
                     x.Status == CouponUsageStatus.Applied));

            var totalUsage = await usageQuery.CountAsync(
                cancellationToken);

            if (coupon.UsageLimit.HasValue &&
    totalUsage >= coupon.UsageLimit.Value)
            {
                response.Warnings.Add("Mã giảm giá đã hết lượt sử dụng.");
                return result;
            }

            // 5. Kiểm tra lượt sử dụng theo người dùng.
            if (coupon.UsageLimitPerUser.HasValue)
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    response.Warnings.Add(
                        "Bạn cần đăng nhập để sử dụng mã giảm giá này.");

                    return result;
                }

                var userUsage = await usageQuery.CountAsync(
                    x => x.UserId == userId,
                    cancellationToken);

                if (userUsage >= coupon.UsageLimitPerUser.Value)
                {
                    response.Warnings.Add(
                        "Bạn đã sử dụng hết số lượt cho phép của mã giảm giá này.");

                    return result;
                }
            }

            // 6. Lấy phạm vi áp dụng Coupon.
            var productIds = coupon.CouponProducts
                .Select(x => x.ProductId)
                .ToHashSet();

            var categoryIds = coupon.CouponCategories
                .Select(x => x.CategoryId)
                .ToHashSet();

            var hasScope =
                productIds.Count > 0 ||
                categoryIds.Count > 0;

            var checkoutProductIds = response.Items
                .Where(x => !x.IsGift)
                .Select(x => x.ProductId)
                .Distinct()
                .ToList();

            var productCategories = await _context.Products
                .AsNoTracking()
                .Where(x => checkoutProductIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.CategoryId
                })
                .ToDictionaryAsync(
                    x => x.Id,
                    x => x.CategoryId,
                    cancellationToken);

            // 7. Lấy sản phẩm đủ điều kiện áp dụng Coupon.
            var eligibleItems = response.Items
                .Where(item =>
                {
                    if (item.IsGift ||
                        !item.IsAvailable ||
                        item.FinalAmount <= 0)
                    {
                        return false;
                    }

                    // Không giới hạn Product/Category.
                    if (!hasScope)
                        return true;

                    // Product hoặc Category đều được áp dụng.
                    if (productIds.Contains(item.ProductId))
                        return true;

                    return productCategories.TryGetValue(
                               item.ProductId,
                               out var categoryId)
                           && categoryIds.Contains(categoryId);
                })
                .ToList();

            if (eligibleItems.Count == 0)
            {
                response.Warnings.Add(
                    "Không có sản phẩm nào trong giỏ hàng đủ điều kiện áp dụng mã giảm giá.");

                return result;
            }

            var eligibleAmount = eligibleItems.Sum(
                x => x.FinalAmount);

            if (eligibleAmount <= 0)
                return result;

            // 8. Kiểm tra giá trị đơn hàng tối thiểu.
            if (coupon.MinimumOrderAmount.HasValue &&
     eligibleAmount < coupon.MinimumOrderAmount.Value)
            {
                response.Warnings.Add(
                    $"Giá trị sản phẩm đủ điều kiện chưa đạt mức tối thiểu {coupon.MinimumOrderAmount.Value:N0} ₫ để áp dụng mã giảm giá.");

                return result;
            }

            // 9. Áp dụng Coupon.
            switch (coupon.DiscountType)
            {
                case CouponDiscountType.Percentage:
                case CouponDiscountType.FixedAmount:
                    {
                        var discount = CalculateCouponDiscount(
                            coupon,
                            eligibleAmount);

                        if (discount <= 0)
                            return result;

                        ApplyCouponDiscountToItems(
                            eligibleItems,
                            discount);

                        result.ProductDiscount = discount;

                        break;
                    }

                case CouponDiscountType.FreeShipping:
                    {
                        var remainingShipping = Math.Max(
                            0m,
                            shippingFee - response.PromotionShippingDiscount);

                        var shippingDiscount = CalculateShippingDiscount(
                            remainingShipping,
                            coupon.MaximumShippingDiscount);

                        if (shippingDiscount <= 0)
                            return result;

                        result.ShippingDiscount = shippingDiscount;

                        break;
                    }

                default:
                    return result;
            }

            // 10. Ghi nhận Coupon đã áp dụng.
            var totalDiscount =
                result.ProductDiscount +
                result.ShippingDiscount;

            if (totalDiscount <= 0)
                return new CouponCalculationResult();

            result.AppliedDiscounts.Add(
                new AppliedDiscountResponse
                {
                    Type = "Coupon",
                    ReferenceId = coupon.Id,
                    Name = coupon.Name,
                    DiscountAmount = totalDiscount
                });

            return result;
        }

        private static void ApplyCouponDiscountToItems(
     List<CheckoutPricingItemResponse> items,
     decimal discount)
        {
            if (discount <= 0 || items.Count == 0)
                return;

            var eligibleItems = items
                .Where(x =>
                    !x.IsGift &&
                    x.FinalAmount > 0)
                .ToList();

            if (eligibleItems.Count == 0)
                return;

            var totalAmount = eligibleItems.Sum(x => x.FinalAmount);

            if (totalAmount <= 0)
                return;

            discount = Math.Min(discount, totalAmount);

            var remainingDiscount = discount;

            for (var i = 0; i < eligibleItems.Count; i++)
            {
                var item = eligibleItems[i];

                var itemDiscount = i == eligibleItems.Count - 1
                    ? remainingDiscount
                    : Math.Round(
                        discount * item.FinalAmount / totalAmount,
                        2,
                        MidpointRounding.AwayFromZero);

                itemDiscount = Math.Clamp(
                    itemDiscount,
                    0m,
                    Math.Min(item.FinalAmount, remainingDiscount));

                item.CouponDiscount += itemDiscount;
                item.FinalAmount -= itemDiscount;

                remainingDiscount -= itemDiscount;
            }
        }

        private static decimal CalculateCouponDiscount(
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

                _ => 0
            };

            if (coupon.MaximumDiscountAmount.HasValue)
            {
                discount = Math.Min(
                    discount,
                    coupon.MaximumDiscountAmount.Value);
            }

            return Math.Round(
    Math.Min(discount, eligibleAmount),
    2,
    MidpointRounding.AwayFromZero);
        }

        private static int CalculateGiftQuantity(
    Promotion promotion,
    int purchasedQuantity)
        {
            if (!promotion.BuyQuantity.HasValue
                || !promotion.GetQuantity.HasValue
                || promotion.BuyQuantity.Value <= 0
                || promotion.GetQuantity.Value <= 0
                || purchasedQuantity <= 0)
            {
                return 0;
            }

            var cycles = purchasedQuantity / promotion.BuyQuantity.Value;

            return cycles * promotion.GetQuantity.Value;
        }

        private static Dictionary<int, int> CalculateRewardQuantities(
    Promotion promotion,
    int purchasedQuantity)
        {
            var result = new Dictionary<int, int>();

            var totalGiftQuantity = CalculateGiftQuantity(
                promotion,
                purchasedQuantity);

            if (totalGiftQuantity <= 0)
                return result;

            var remainingQuantity = totalGiftQuantity;

            foreach (var reward in promotion.PromotionRewardProducts
                         .OrderBy(x => x.Id))
            {
                if (remainingQuantity <= 0)
                    break;

                if (reward.Quantity <= 0)
                    continue;

                var maxQuantity = reward.Quantity
                    * (purchasedQuantity / promotion.BuyQuantity!.Value);

                var quantity = Math.Min(
                    maxQuantity,
                    remainingQuantity);

                if (quantity <= 0)
                    continue;

                result[reward.ProductId] = quantity;

                remainingQuantity -= quantity;
            }
            if (remainingQuantity > 0)
            {
                return [];
            }
            return result;
        }

        private async Task<List<CheckoutPricingItemResponse>> BuildGiftItemsAsync(
    Promotion promotion,
    int purchasedQuantity,
    CancellationToken cancellationToken = default)
        {
            var giftQuantities = CalculateRewardQuantities(
                promotion,
                purchasedQuantity);

            if (giftQuantities.Count == 0)
                return [];

            // Kiểm tra cấu hình số lượng quà.
            if (giftQuantities.Any(x => x.Key <= 0 || x.Value <= 0))
                return [];

            var productIds = giftQuantities.Keys.ToList();

            // Lấy Variant mặc định đang kinh doanh.
            var variants = await _context.ProductVariants
                .AsNoTracking()
                .Include(x => x.Product)
                .Where(x =>
                    productIds.Contains(x.ProductId) &&
                    x.IsActive &&
                    x.IsDefault &&
                    x.Product != null &&
                    !x.Product.IsDeleted &&
                    x.Product.Status == ProductStatus.Active)
                .OrderBy(x => x.ProductId)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

            // Mỗi Product chỉ được có một Variant mặc định hợp lệ.
            var variantGroups = variants
                .GroupBy(x => x.ProductId)
                .ToList();

            if (variantGroups.Any(x => x.Count() != 1))
                return [];

            var variantMap = variantGroups.ToDictionary(
                x => x.Key,
                x => x.Single());

            // Không cho áp dụng nếu thiếu bất kỳ sản phẩm quà tặng nào.
            if (giftQuantities.Keys.Any(x => !variantMap.ContainsKey(x)))
                return [];

            var variantIds = variantMap.Values
                .Select(x => x.Id)
                .ToList();

            // Lấy tồn kho tại kho chính.
            var stocks = await _context.InventoryStocks
                .AsNoTracking()
                .Where(x =>
                    x.WarehouseId == WarehouseConstants.MainWarehouseId &&
                    variantIds.Contains(x.ProductVariantId))
                .GroupBy(x => x.ProductVariantId)
                .Select(g => new
                {
                    ProductVariantId = g.Key,
                    AvailableQuantity = g.Sum(x =>
                        x.AvailableQuantity - x.ReservedQuantity)
                })
                .ToDictionaryAsync(
                    x => x.ProductVariantId,
                    x => Math.Max(0, x.AvailableQuantity),
                    cancellationToken);

            var giftItems = new List<CheckoutPricingItemResponse>();

            foreach (var gift in giftQuantities)
            {
                var variant = variantMap[gift.Key];

                if (variant.Price <= 0)
                    return [];

                var availableStock = stocks.GetValueOrDefault(variant.Id);

                giftItems.Add(new CheckoutPricingItemResponse
                {
                    ProductVariantId = variant.Id,
                    ProductId = variant.ProductId,

                    ProductName = variant.Product.Name,
                    VariantName = variant.Name,
                    Sku = variant.Sku,

                    Quantity = gift.Value,
                    AvailableStock = availableStock,

                    OriginalPrice = variant.Price,
                    UnitPrice = 0,

                    GiftValue = variant.Price * gift.Value,
                    FinalAmount = 0,

                    IsAvailable = availableStock >= gift.Value,
                    IsGift = true,
                    PromotionId = promotion.Id,

                    Warnings = availableStock < gift.Value
                        ? ["Sản phẩm quà tặng không đủ tồn kho."]
                        : []
                });
            }

            return giftItems;
        }

        private async Task<int> GetCustomerFlashSalePurchasedQuantityAsync(
    string userId,
    int flashSaleId,
    int productId,
    CancellationToken cancellationToken = default)
        {
            return await _context.OrderItems
                .AsNoTracking()
                .Where(x =>
                    x.FlashSaleId == flashSaleId &&
                    x.Order.UserId == userId &&
                    x.ProductVariant.ProductId == productId &&
                    x.Order.Status != OrderStatus.Cancelled &&
                    x.Order.Status != OrderStatus.Returned &&
                    x.Order.Status != OrderStatus.Refunded &&
                    x.Order.PaymentStatus != PaymentStatus.Failed &&
                    x.Order.PaymentStatus != PaymentStatus.Cancelled &&
                    x.Order.PaymentStatus != PaymentStatus.Refunded)
                .SumAsync(x => (int?)x.Quantity, cancellationToken) ?? 0;
        }

    }
}
