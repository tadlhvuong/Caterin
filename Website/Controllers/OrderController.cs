using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Data.Entities.Order;
using Shared.DTOs.Identity;
using Shared.DTOs.Order;
using Shared.Enums;
using Shared.Interfaces.Cart;
using Shared.Interfaces.Core;
using Shared.Interfaces.IdentityServices;
using Shared.Interfaces.Order;
using Shared.Requests.Product.Review;
using System.Collections.Concurrent;
using System.Security.Claims;
using Website.Areas.Admin.Models.Order;
using Website.Models.Order;

namespace Website.Controllers
{
    [Route("order")]
    public class OrderController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IReturnRequestService _returnRequestService;

        public OrderController(IOrderService orderService, IReturnRequestService returnRequestService)
        {
            _orderService = orderService;
            _returnRequestService = returnRequestService;
        }

        [Authorize]
        [HttpGet("")]
        public async Task<IActionResult> Index(
    string? keyword,
    OrderStatus? status,
    int page = 1,
    CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            page = Math.Max(1, page);

            const int pageSize = 10;

            var result = await _orderService.GetMyOrdersAsync(
                userId,
                keyword,
                status,
                page,
                pageSize,
                cancellationToken);

            var model = MapOrderListViewModel(
     result,
     keyword,
     status);
            return View(model);
        }
        private static OrderListViewModel MapOrderListViewModel(
     PagedResult<OrderListItemResult> result,
     string? keyword,
     OrderStatus? status)
        {
            var items = result.Items.Select(item =>
                new Areas.Admin.Models.Order.OrderListItemViewModel
                {
                    Id = item.Id,
                    OrderCode = item.Order,
                    CreatedAt = item.Date,
                    Status = item.Status,
                    TotalAmount = item.TotalAmount,
                    ItemCount = item.ItemCount,
                    PaymentMethod = item.Method ?? string.Empty,
                    PaymentStatus = item.PaymentStatus.ToString()
                }).ToList();

            return new OrderListViewModel
            {
                Items = items,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.FilteredCount,
                TotalPages = result.TotalPages,
                Search = keyword,
                Status = status
            };
        }

        [Authorize]
        [HttpGet("get-orders")]
        public async Task<IActionResult> GetOrders(
     string? keyword,
     string? status,
     int page = 1,
     CancellationToken cancellationToken = default)
        {
            const int pageSize = 10;

            OrderStatus? orderStatus = null;

            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<OrderStatus>(status, true, out var parsedStatus) &&
                Enum.IsDefined(typeof(OrderStatus), parsedStatus))
            {
                orderStatus = parsedStatus;
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var result = await _orderService.GetMyOrdersAsync(
                userId,
                keyword,
                orderStatus,
                page,
                pageSize,
                cancellationToken);

            var model = MapOrderListViewModel(
                result,
                keyword,
                orderStatus);

            return PartialView("Partials/_OrderList", model);
        }

        /// <summary>
        /// Trang xác nhận đặt hàng thành công.
        /// </summary>
        [HttpGet("success")]
        public async Task<IActionResult> Success(
    string? orderCode,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return RedirectToAction("Index", "Home");

            var model = await _orderService.GetDetailsByCodeAsync(
                orderCode,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                cancellationToken);

            if (model == null)
                return NotFound();

            return View(model);
        }

        /// <summary>
        /// Trang chi tiết đơn hàng.
        /// Tạm thời chỉ hiển thị giao diện.
        /// </summary>
        [Authorize]
        [HttpGet("details/{orderCode}")]
        public async Task<IActionResult> Details(
    string orderCode,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var order = await _orderService.GetDetailsByCodeAsync(
                orderCode,
                userId,
                cancellationToken);

            if (order == null)
                return NotFound();

            var model = MapOrderDetailsViewModel(order);

            return View(model);
        }
        private static (string Label, string Color) GetOrderStatusDisplay(
    OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => ("Chờ xác nhận", "warning"),
                OrderStatus.Confirmed => ("Đã xác nhận", "info"),
                OrderStatus.Processing => ("Đang xử lý", "info"),
                OrderStatus.Shipping => ("Đang giao hàng", "primary"),
                OrderStatus.Completed => ("Đã hoàn thành", "success"),
                OrderStatus.Cancelled => ("Đã hủy", "danger"),
                _ => ("Không xác định", "secondary")
            };
        }
        private static Models.Order.OrderDetailsViewModel MapOrderDetailsViewModel(
    OrderDetailsDto order)
        {
            var model = new Models.Order.OrderDetailsViewModel
            {
                OrderCode = order.OrderCode,
                CreatedAt = order.CreatedAt,

                SubTotal = order.SubTotal,
                ShippingFee = order.ShippingFee,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,

                // Bổ sung mapping theo các thuộc tính thực tế
                // của OrderDetailsViewModel và OrderDetailsDto.
            };

            return model;
        }
        /// <summary>
        /// Trang tra cứu và theo dõi đơn hàng.
        /// </summary>
        [HttpGet("track")]
        public IActionResult Track(string? orderCode, string? contact)
        {
            var model = new Shared.DTOs.Order.OrderTrackingViewModel
            {
                OrderCode = orderCode ?? string.Empty,
                Contact = contact ?? string.Empty
            };

            return View("Track", model);
        }

        [HttpPost("track")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Track(
    Shared.DTOs.Order.OrderTrackingViewModel model,
    CancellationToken cancellationToken)
        {
            model.OrderCode = model.OrderCode?.Trim() ?? string.Empty;
            model.Contact = model.Contact?.Trim() ?? string.Empty;

            if (!ModelState.IsValid)
                return View("Track", model);

            if (string.IsNullOrWhiteSpace(model.OrderCode))
            {
                ModelState.AddModelError(
                    nameof(model.OrderCode),
                    "Vui lòng nhập mã đơn hàng.");
            }

            if (string.IsNullOrWhiteSpace(model.Contact))
            {
                ModelState.AddModelError(
                    nameof(model.Contact),
                    "Vui lòng nhập số điện thoại hoặc email.");
            }

            if (!ModelState.IsValid)
                return View("Track", model);

            var result = await _orderService.GetTrackingAsync(
                model.OrderCode,
                model.Contact,
                cancellationToken);

            if (result == null)
            {
                model.ErrorMessage =
                    "Không tìm thấy đơn hàng hoặc thông tin tra cứu không chính xác.";

                return View("Track", model);
            }

            model.Order = result;

            return View("Track", model);
        }

        [Authorize]
        [HttpPost("{orderCode}/cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(
    string orderCode,
    [FromBody] CancelOrderViewModel model,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã đơn hàng không hợp lệ."
                });
            }

            if (model == null || string.IsNullOrWhiteSpace(model.Reason))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Vui lòng chọn lý do hủy đơn hàng."
                });
            }

            var allowedReasons = new[]
            {
        "Tôi muốn thay đổi sản phẩm.",
        "Tôi muốn thay đổi địa chỉ giao hàng.",
        "Tôi muốn thay đổi phương thức thanh toán.",
        "Tôi tìm được sản phẩm tốt hơn.",
        "Tôi không còn nhu cầu mua hàng.",
        "Lý do khác."
    };

            if (!allowedReasons.Contains(model.Reason))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Lý do hủy đơn hàng không hợp lệ."
                });
            }

            var reason = model.Reason;

            if (model.Reason == "Lý do khác.")
            {
                if (string.IsNullOrWhiteSpace(model.OtherReason))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Vui lòng nhập lý do hủy đơn hàng."
                    });
                }

                reason = model.OtherReason.Trim();

                if (reason.Length > 500)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Lý do hủy không được vượt quá 500 ký tự."
                    });
                }
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            // Kiểm tra đơn hàng thuộc người dùng hiện tại.
            var order = await _orderService.GetDetailsByCodeAsync(
                orderCode,
                userId,
                cancellationToken);

            if (order == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Không tìm thấy đơn hàng."
                });
            }

            // Thực hiện hủy đơn và giải phóng tồn kho,
            // Flash Sale, Coupon, Promotion theo OrderService.
            var result = await _orderService.CancelAsync(
                order.Id,
                reason,
                cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Ok(new
            {
                success = true,
                message = "Đơn hàng đã được hủy thành công.",
                orderCode,
                status = OrderStatus.Cancelled.ToString()
            });
        }

        [Authorize]
        [HttpGet("{orderCode}/return-request")]
        public async Task<IActionResult> ReturnRequest(
    string orderCode,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return BadRequest();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            // Lấy đơn hàng thuộc người dùng hiện tại.
            var order = await _orderService.GetDetailsByCodeAsync(
                orderCode,
                userId,
                cancellationToken);

            if (order == null)
                return NotFound();

            // Chỉ đơn hoàn thành mới được đổi trả.
            if (order.Status != OrderStatus.Completed)
                return BadRequest(
                    "Chỉ đơn hàng đã giao thành công mới được yêu cầu đổi trả.");

            // Lấy thời điểm đơn hàng được giao thành công.
            var receivedAt = order.Histories
                .Where(x => x.Status == OrderStatus.Completed)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => (DateTime?)x.CreatedAt)
                .FirstOrDefault();

            if (receivedAt == null)
                return BadRequest(
                    "Không tìm thấy thời gian nhận hàng của đơn hàng.");

            var returnDeadline = receivedAt.Value.AddDays(7);

            if (DateTime.UtcNow > returnDeadline)
                return BadRequest(
                    "Đơn hàng đã hết thời hạn yêu cầu đổi trả.");

            // TODO: Kiểm tra đơn hàng đã có yêu cầu đổi trả trong database chưa.

            // TODO: Mapping OrderDetailsDto sang ReturnRequestViewModel.

            return View();
        }

        [Authorize]
        [HttpPost("{orderCode}/return-request")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReturnRequest(
    string orderCode,
    [FromBody] ReturnRequestViewModel model,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã đơn hàng không hợp lệ."
                });
            }

            if (model == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu yêu cầu không hợp lệ."
                });
            }

            if (model.RequestType is not ("Refund" or "Exchange"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Hình thức xử lý không hợp lệ."
                });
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

            if (!allowedReasons.Contains(model.Reason))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Lý do đổi trả không hợp lệ."
                });
            }

            if (model.Reason == "Other" &&
                string.IsNullOrWhiteSpace(model.Description))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Vui lòng mô tả lý do đổi trả."
                });
            }

            if (model.Description?.Length > 1000)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mô tả không được vượt quá 1000 ký tự."
                });
            }

            var selectedItems = model.Items?
                .Where(x => x.IsSelected)
                .ToList();

            if (selectedItems == null || selectedItems.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Vui lòng chọn ít nhất một sản phẩm cần đổi trả."
                });
            }

            if (selectedItems.Any(x => x.ReturnQuantity < 1))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Số lượng đổi trả không hợp lệ."
                });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var request = new CreateReturnRequestRequest
            {
                OrderCode = orderCode,
                UserId = userId,
                RequestType = model.RequestType,
                Reason = model.Reason,
                Description = model.Description?.Trim(),
                Items = selectedItems.Select(x => new CreateReturnRequestItem
                {
                    OrderItemId = x.OrderItemId,
                    ReturnQuantity = x.ReturnQuantity
                }).ToList()
            };

            var result = await _returnRequestService.CreateAsync(
                request,
                cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Ok(new
            {
                success = true,
                message = "Yêu cầu đổi trả đã được gửi thành công.",
                orderCode,
                requestCode = result.Data!.RequestCode,
                status = "Pending",
                redirectUrl = Url.Action(
                    nameof(ReturnRequestDetails),
                    "Order",
                    new { requestCode = result.Data.RequestCode })
            });
        }

        [Authorize]
        [HttpGet("return-request/{requestCode}")]
        public async Task<IActionResult> ReturnRequestDetails(
    string requestCode,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(requestCode))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var model = await _returnRequestService.GetDetailsAsync(
                requestCode,
                userId,
                cancellationToken);

            if (model == null)
                return NotFound();

            return View(model);
        }


        [Authorize]
        [HttpGet("return-requests")]
        public async Task<IActionResult> ReturnRequestHistory(
    string? status = null,
    CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var model = await _returnRequestService.GetHistoryAsync(
                userId,
                status,
                cancellationToken);

            return View(model);
        }

        [Authorize]
        [HttpGet("{orderCode}/review")]
        public async Task<IActionResult> Review(
    string orderCode,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var model = await _orderService.GetProductReviewViewModelAsync(
                orderCode,
                userId,
                cancellationToken);

            if (model == null)
                return NotFound();

            if (model.Items.All(x => x.IsReviewed))
            {
                TempData["InfoMessage"] =
                    "Bạn đã đánh giá tất cả sản phẩm trong đơn hàng này.";

                return RedirectToAction(
                    nameof(Details),
                    new { orderCode });
            }

            return View(model);
        }

        [Authorize]
        [HttpPost("{orderCode}/review")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(
     string orderCode,
     ProductReviewViewModel model,
     CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            if (model == null || model.Items == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu đánh giá không hợp lệ."
                });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            // Lấy danh sách sản phẩm thực tế thuộc đơn hàng của người dùng.
            var reviewModel = await _orderService.GetProductReviewViewModelAsync(
                orderCode,
                userId,
                cancellationToken);

            if (reviewModel == null)
                return NotFound();

            if (reviewModel.Items.All(x => x.IsReviewed))
            {
                return Conflict(new
                {
                    success = false,
                    message = "Bạn đã đánh giá tất cả sản phẩm trong đơn hàng này."
                });
            }

            var submittedItems = model.Items;

            if (submittedItems.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Vui lòng đánh giá ít nhất một sản phẩm."
                });
            }

            // Chỉ cho phép đánh giá những OrderItem chưa được đánh giá.
            var validItems = reviewModel.Items
                .Where(x => !x.IsReviewed)
                .ToDictionary(x => x.OrderItemId);

            var submittedIds = new HashSet<int>();
            var reviewsToSave = new List<SubmitProductReviewRequest>();

            foreach (var submitted in submittedItems)
            {
                if (!validItems.TryGetValue(submitted.OrderItemId, out var original))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Sản phẩm đánh giá không hợp lệ hoặc đã được đánh giá.");
                    continue;
                }

                if (!submittedIds.Add(submitted.OrderItemId))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Dữ liệu đánh giá bị trùng lặp.");
                    continue;
                }

                if (submitted.Rating < 1 || submitted.Rating > 5)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Vui lòng chọn số sao cho sản phẩm {original.ProductName}.");
                    continue;
                }

                var comment = submitted.Comment?.Trim();

                if (string.IsNullOrWhiteSpace(comment))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Vui lòng nhập nội dung đánh giá cho sản phẩm {original.ProductName}.");
                    continue;
                }

                if (comment.Length > 1000)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Nội dung đánh giá không được vượt quá 1.000 ký tự.");
                    continue;
                }

                reviewsToSave.Add(new SubmitProductReviewRequest
                {
                    OrderItemId = original.OrderItemId,
                    Rating = submitted.Rating,
                    Comment = comment
                });
            }

            if (!ModelState.IsValid)
            {
                var errorMessage = ModelState
                    .Values
                    .SelectMany(x => x.Errors)
                    .Select(x => x.ErrorMessage)
                    .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

                return BadRequest(new
                {
                    success = false,
                    message = errorMessage ?? "Thông tin đánh giá không hợp lệ."
                });
            }

            if (reviewsToSave.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Vui lòng đánh giá ít nhất một sản phẩm."
                });
            }

            var result = await _orderService.SubmitProductReviewsAsync(
                orderCode,
                userId,
                reviewsToSave,
                cancellationToken);

            if (!result.Succeeded)
            {
                return Conflict(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Json(new
            {
                success = true,
                message = "Cảm ơn bạn đã đánh giá sản phẩm tại Caterin!",
                redirectUrl = Url.Action(
                    nameof(Details),
                    "Order",
                    new { orderCode })
            });
        }

        private static string GetReturnReasonLabel(string reason)
        {
            return reason switch
            {
                "Damaged" => "Sản phẩm bị hư hỏng",
                "WrongProduct" => "Giao sai sản phẩm",
                "MissingItem" => "Thiếu sản phẩm",
                "QualityIssue" => "Vấn đề về chất lượng",
                "NotAsDescribed" => "Không đúng mô tả",
                "Other" => "Lý do khác",
                _ => reason
            };
        }
    }
}
