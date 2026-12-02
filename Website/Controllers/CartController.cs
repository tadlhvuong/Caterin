using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Interfaces.Cart;
using Shared.Interfaces.IdentityServices;
using Shared.Requests.Cart;
using System.Security.Claims;
using Website.Models.Shop;

namespace Website.Controllers
{
    [Route("cart")]
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly ICurrentUserService _currentUserService;

        public CartController(ICartService cartService, ICurrentUserService currentUserService)
        {
            _cartService = cartService;
            _currentUserService = currentUserService;
        }

        // Trang giỏ hàng dùng chung cho Guest và Member.
        [AllowAnonymous]
        [HttpGet("")]
        public IActionResult Index()
        {
            return View();
        }

        // Lấy Cart từ database của Member.
        [Authorize]
        [HttpGet("items")]
        public async Task<IActionResult> GetItems(
    CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";

            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            var result = await _cartService.GetCartAsync(
                userId,
                cancellationToken);

            return Ok(result);
        }

        // Guest gửi VariantId và Quantity để lấy thông tin mới nhất.
        [AllowAnonymous]
        [HttpPost("items/guest")]
        public async Task<IActionResult> GetGuestItems(
    [FromBody] List<GuestCartItemRequest> items,
    CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";

            var result = await _cartService.GetGuestCartAsync(
                items ?? [],
                cancellationToken);

            return Ok(result);
        }

        // Thêm Variant vào Cart Member.
        [Authorize]
        [HttpPost("add")]
        public async Task<IActionResult> Add(
            [FromBody] AddToCartRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Dữ liệu yêu cầu không hợp lệ." });
            try
            {
                var result = await _cartService.AddAsync(
                    userId,
                    request,
                    cancellationToken);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Cập nhật số lượng.
        [Authorize]
        [HttpPut("update/{variantId:int}")]
        public async Task<IActionResult> Update(
            int variantId,
            [FromBody] UpdateCartItemRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Dữ liệu yêu cầu không hợp lệ." });
            try
            {
                var result = await _cartService.UpdateAsync(
                    userId,
                    variantId,
                    request,
                    cancellationToken);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Xóa một Variant.
        [Authorize]
        [HttpDelete("remove/{variantId:int}")]
        public async Task<IActionResult> Remove(
            int variantId,
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            try
            {
                var result = await _cartService.RemoveAsync(
                    userId,
                    variantId,
                    cancellationToken);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Xóa toàn bộ Cart.
        [Authorize]
        [HttpDelete("clear")]
        public async Task<IActionResult> Clear(
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;   

            if (userId == null)
                return Unauthorized();

            await _cartService.ClearAsync(
                userId,
                cancellationToken);

            return NoContent();
        }

        // Đồng bộ Guest Cart sau khi đăng nhập.
        [Authorize]
        [HttpPost("merge")]
        public async Task<IActionResult> Merge(
            [FromBody] MergeCartRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";

            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Dữ liệu yêu cầu không hợp lệ." });
            try
            {
                var result = await _cartService.MergeAsync(
                    userId,
                    request,
                    cancellationToken);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
