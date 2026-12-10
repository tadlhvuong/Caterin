
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Interfaces.Payment;
using System.Collections.Concurrent;
using System.Security.Claims;
using Website.Models.Order;
using Website.Models.Payment;

namespace Website.Controllers
{

    [Route("payment")]
    public class PaymentController : Controller
    {
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        // Hiển thị thông tin chuyển khoản
        [AllowAnonymous]
        [HttpGet("transfer")]
        public async Task<IActionResult> Transfer(
            string? orderCode,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = await _paymentService.GetTransferInfoAsync(
                orderCode.Trim(),
                userId,
                cancellationToken);

            if (model == null)
                return NotFound();

            return View(model);
        }

        // Kết quả thanh toán
        [AllowAnonymous]
        [HttpGet("result")]
        public async Task<IActionResult> Result(
            string? orderCode,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            var model = await _paymentService.GetResultAsync(
                orderCode.Trim(),
                cancellationToken);

            if (model == null)
                return NotFound();

            return View(model);
        }

        // Hiển thị trang thanh toán lại

        [Authorize]
        [HttpGet("retry/{orderCode}")]
        public async Task<IActionResult> Retry(
            string orderCode,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var model = await _paymentService.GetRetryInfoAsync(
                orderCode.Trim(),
                userId,
                cancellationToken);

            if (model == null)
            {
                TempData["ErrorMessage"] =
                    "Đơn hàng không tồn tại hoặc không thể thanh toán lại.";

                return RedirectToAction("Index", "Order");
            }

            return View(model);
        }

        [Authorize]
        [HttpPost("retry/{orderCode}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RetryPost(
    string orderCode,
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

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var result = await _paymentService.RetryAsync(
                orderCode.Trim(),
                userId,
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
                message = "Đang chuyển đến trang thanh toán.",
                redirectUrl = result.Data
            });
        }

    }
}
