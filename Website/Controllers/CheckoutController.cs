using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Interfaces.Checkout;
using Shared.Interfaces.Core;
using Shared.Requests.Checkout;
using Shared.Requests.Order;
using Shared.Responses;
using Shared.Responses.Checkout;
using Shared.AppSetting;
using System.Security.Claims;
using Website.Models.Checkout;

namespace Website.Controllers
{
    [AllowAnonymous]
    [Route("checkout")]
    public class CheckoutController : Controller
    {
        private readonly AppDbContext _dbContext;
        private readonly ICheckoutPricingService _checkoutPricingService;
        private readonly IOrderService _orderService;
        private readonly AppSettings _appSettings;

        public CheckoutController(
            AppDbContext dbContext,
            ICheckoutPricingService checkoutPricingService,
            IOrderService orderService, IOptions<AppSettings> appSettings)
        {
            _dbContext = dbContext;
            _checkoutPricingService = checkoutPricingService;
            _orderService = orderService;
            _appSettings = appSettings.Value;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(
    CancellationToken cancellationToken)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated == true;

            var model = new CheckoutViewModel
            {
                IsAuthenticated = isAuthenticated,

                ShippingMethods = await _dbContext.ShippingMethods
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.DisplayOrder)
                    .Select(x => new CheckoutShippingMethodViewModel
                    {
                        Id = x.Id,
                        Code = x.Code,
                        Name = x.Name,
                        Description = x.Description
                    })
                    .ToListAsync(cancellationToken),

                PaymentMethods = await _dbContext.PaymentMethods
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Id)
                    .Select(x => new CheckoutPaymentMethodViewModel
                    {
                        Id = x.Id,
                        Code = x.Code,
                        Name = x.Name,
                        Description = x.Description
                    })
                    .ToListAsync(cancellationToken)
            };

            if (isAuthenticated)
            {
                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    model.SavedAddresses = await _dbContext.ShippingAddresses
                        .AsNoTracking()
                        .Where(x => x.UserId == userId)
                        .OrderByDescending(x => x.IsDefault)
                        .ThenByDescending(x => x.CreatedAt)
                        .Select(x => new CheckoutSavedAddressViewModel
                        {
                            Id = x.Id,
                            RecipientName = x.RecipientName,
                            Phone = x.Phone,
                            AddressLine = x.AddressLine,
                            ProvinceCode = x.ProvinceCode,
                            WardCode = x.WardCode,
                            Ward = x.Ward,
                            Province = x.Province,
                            IsDefault = x.IsDefault

                            // ProvinceCode và WardCode chưa có
                            // trong entity ShippingAddress hiện tại.
                        })
                        .ToListAsync(cancellationToken);

                    var selectedAddress = model.SavedAddresses
                        .FirstOrDefault(x => x.IsDefault)
                        ?? model.SavedAddresses.FirstOrDefault();

                    if (selectedAddress != null)
                    {
                        model.SelectedShippingAddressId = selectedAddress.Id;

                        model.ShippingAddress = new CheckoutAddressViewModel
                        {
                            RecipientName = selectedAddress.RecipientName,
                            Phone = selectedAddress.Phone,
                            AddressLine = selectedAddress.AddressLine,
                            ProvinceCode = selectedAddress.ProvinceCode,
                            WardCode = selectedAddress.WardCode,
                            Ward = selectedAddress.Ward,
                            Province = selectedAddress.Province
                        };
                    }
                }
            }

            return View(model);
        }


        [HttpPost("calculate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calculate(
       [FromBody] CheckoutPricingRequest request,
       CancellationToken cancellationToken)
        {
            if (request == null || request.Items == null || !request.Items.Any())
            {
                return Json(ServiceResult<CheckoutPricingResponse>.Fail(
                    "Giỏ hàng không có sản phẩm."));
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var result = await _checkoutPricingService.CalculateAsync(
                userId,
                request,
                cancellationToken);

            return Json(result);
        }


        [HttpPost("place-order")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(
    [FromForm] CheckoutViewModel model,
    CancellationToken cancellationToken)
        {
            // 1. Validate địa chỉ nhận hàng
            var address = model.ShippingAddress;

            if (address == null)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Thông tin nhận hàng không hợp lệ."
                });
            }

            var fullName = address.RecipientName.Trim();
            var phone = address.Phone?.Trim();
            var province = address.Province?.Trim();
            var ward = address.Ward?.Trim();
            var addressLine = address.AddressLine?.Trim();
            var addressFull = string.Join(", ",
                new[] { addressLine, ward, province }
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(province) ||
                string.IsNullOrWhiteSpace(ward))
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Vui lòng nhập đầy đủ thông tin nhận hàng."
                });
            }

            // 2. Validate giỏ hàng
            if (string.IsNullOrWhiteSpace(model.CartItemsJson))
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Không tìm thấy sản phẩm trong giỏ hàng."
                });
            }

            List<CreateOrderItemRequest> cartItems;

            try
            {
                var submittedItems =
                    System.Text.Json.JsonSerializer.Deserialize<
                        List<CheckoutPricingItemRequest>>(
                        model.CartItemsJson,
                        new System.Text.Json.JsonSerializerOptions(
                            System.Text.Json.JsonSerializerDefaults.Web));

                if (submittedItems == null || submittedItems.Count == 0)
                {
                    return BadRequest(new
                    {
                        succeeded = false,
                        message = "Giỏ hàng không có sản phẩm."
                    });
                }

                if (submittedItems.Any(x =>
                    x.ProductVariantId <= 0 ||
                    x.Quantity <= 0))
                {
                    return BadRequest(new
                    {
                        succeeded = false,
                        message = "Thông tin sản phẩm trong giỏ hàng không hợp lệ."
                    });
                }

                cartItems = submittedItems
                    .GroupBy(x => x.ProductVariantId)
                    .Select(g => new CreateOrderItemRequest
                    {
                        ProductVariantId = g.Key,
                        WarehouseId = WarehouseConstants.MainWarehouseId,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();
            }
            catch (System.Text.Json.JsonException)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Dữ liệu giỏ hàng không hợp lệ."
                });
            }

            // 3. Validate phương thức giao hàng
            if (model.ShippingMethodId <= 0)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Vui lòng chọn phương thức giao hàng."
                });
            }

            var shippingMethodExists = await _dbContext.ShippingMethods
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == model.ShippingMethodId && x.IsActive,
                    cancellationToken);

            if (!shippingMethodExists)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Phương thức giao hàng không hợp lệ hoặc đã ngừng hoạt động."
                });
            }

            // 4. Validate phương thức thanh toán bằng Code trong database
            if (model.PaymentMethodId <= 0)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Vui lòng chọn phương thức thanh toán."
                });
            }

            var paymentMethodCode = await _dbContext.PaymentMethods
                .AsNoTracking()
                .Where(x =>
                    x.Id == model.PaymentMethodId &&
                    x.IsActive)
                .Select(x => x.Code)
                .FirstOrDefaultAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(paymentMethodCode))
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Phương thức thanh toán không hợp lệ hoặc đã ngừng hoạt động."
                });
            }

            paymentMethodCode = paymentMethodCode.Trim();

            var supportedPaymentMethods = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
{
    _appSettings.Payment.CashOnDeliveryCode.Trim(),
    _appSettings.Payment.BankTransferCode.Trim(),
    _appSettings.Payment.VnPayCode.Trim(),
    _appSettings.Payment.MomoCode.Trim()
};

            if (!supportedPaymentMethods.Contains(paymentMethodCode))
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Phương thức thanh toán hiện chưa được hỗ trợ."
                });
            }

            // 5. Lấy UserId
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            // 6. Tạo yêu cầu đặt hàng
            var request = new CreateOrderRequest
            {
                UserId = userId,
                ShippingMethodId = model.ShippingMethodId,
                PaymentMethodId = model.PaymentMethodId,
                CouponCode = model.CouponCode?.Trim(),
                Note = model.Note?.Trim(),

                SelectedShippingAddressId = model.SelectedShippingAddressId,
                UpdateSavedShippingAddress = model.UpdateSavedShippingAddress,

                ShippingAddress = new CreateOrderAddressRequest
                {
                    FullName = fullName,
                    Phone = phone,
                    NotificationEmail = model.ShippingAddress.NotificationEmail?.Trim(),
                    Address = addressFull,
                    AddressLine = addressLine,
                    ProvinceCode = model.ShippingAddress.ProvinceCode,
                    WardCode = model.ShippingAddress.WardCode,
                    Province = province,
                    Ward = ward
                },

                Items = cartItems
            };

            // 7. Tạo đơn hàng
            var result = await _orderService.CreateAsync(
                request,
                cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = string.Join(
                        " ",
                        result.Errors.Select(x => x.Message))
                });
            }

            // 8. Lấy mã đơn hàng
            var orderCode = await _dbContext.Orders
                .AsNoTracking()
                .Where(x => x.Id == result.Data)
                .Select(x => x.OrderCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(orderCode))
            {
                return StatusCode(500, new
                {
                    succeeded = false,
                    message = "Đơn hàng đã được tạo nhưng không tìm thấy mã đơn hàng."
                });
            }

            // 9. Điều hướng theo mã phương thức thanh toán
            string? redirectUrl = paymentMethodCode switch
            {
                var code when string.Equals(
                    code, _appSettings.Payment.CashOnDeliveryCode,
                    StringComparison.OrdinalIgnoreCase)
                    => Url.Action("Success", "Order", new
                    {
                        area = "Client",
                        orderCode
                    }),

                var code when string.Equals(
                    code, _appSettings.Payment.BankTransferCode,
                    StringComparison.OrdinalIgnoreCase)
                    => Url.Action("Transfer", "Payment", new
                    {
                        orderCode
                    }),

                var code when string.Equals(
                    code, _appSettings.Payment.VnPayCode,
                    StringComparison.OrdinalIgnoreCase)
                    => Url.Action("Start", "Payment", new
                    {
                        orderCode,
                        provider = _appSettings.Payment.VnPayCode
                    }),

                var code when string.Equals(
                    code, _appSettings.Payment.MomoCode,
                    StringComparison.OrdinalIgnoreCase)
                    => Url.Action("Start", "Payment", new
                    {
                        orderCode,
                        provider = _appSettings.Payment.MomoCode
                    }),

                _ => null
            };

            if (string.IsNullOrWhiteSpace(redirectUrl))
            {
                return StatusCode(500, new
                {
                    succeeded = false,
                    message = "Không thể tạo đường dẫn xử lý thanh toán."
                });
            }

            // 10. Trả kết quả cho Checkout JS
            return Json(new
            {
                succeeded = true,
                orderId = result.Data,
                orderCode,
                redirectUrl,
                message = "Đặt hàng thành công."
            });
        }


    }
}
