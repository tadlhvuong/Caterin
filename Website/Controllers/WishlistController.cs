using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Interfaces.IdentityServices;
using Shared.Interfaces.Wishlist;
using Shared.Requests.Wishlist;
using Website.Models.Shop;
using Website.Models.Wishlist;

namespace Website.Controllers
{

    [Route("wishlist")]
    public class WishlistController : Controller
    {
        private readonly IWishlistService _wishlistService;
        private readonly ICurrentUserService _currentUserService;

        public WishlistController(
            IWishlistService wishlistService,
            ICurrentUserService currentUserService)
        {
            _wishlistService = wishlistService;
            _currentUserService = currentUserService;
        }

        // Trang Wishlist dùng chung cho Guest và Member.
        [AllowAnonymous]
        [HttpGet("")]
        public IActionResult Index()
        {
            return View();
        }

        // Lấy Wishlist từ database của Member.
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

            var result = await _wishlistService.GetAsync(
                cancellationToken);

            return Ok(result);
        }

        // Kiểm tra sản phẩm đã có trong Wishlist hay chưa.
        [Authorize]
        [HttpGet("contains/{productId:int}")]
        public async Task<IActionResult> Contains(
    int productId,
    CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            if (productId <= 0)
                return BadRequest(new
                {
                    message = "ProductId không hợp lệ."
                });

            var result = await _wishlistService.ContainsAsync(
                productId,
                cancellationToken);

            return Ok(new
            {
                productId,
                isWishlisted = result
            });
        }

        // Thêm sản phẩm vào Wishlist Member.
        [Authorize]
        [HttpPost("add/{productId:int}")]
        public async Task<IActionResult> Add(
            int productId,
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            try
            {
                var result = await _wishlistService.AddAsync(
                    productId,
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

        // Xóa một sản phẩm khỏi Wishlist.
        [Authorize]
        [HttpDelete("remove/{productId:int}")]
        public async Task<IActionResult> Remove(
            int productId,
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            try
            {
                var result = await _wishlistService.RemoveAsync(
                    productId,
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

        // Xóa toàn bộ Wishlist.
        [Authorize]
        [HttpDelete("clear")]
        public async Task<IActionResult> Clear(
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (userId == null)
                return Unauthorized();

            await _wishlistService.ClearAsync(cancellationToken);

            return NoContent();
        }

        // Đồng bộ Guest Wishlist sau khi đăng nhập.
        [Authorize]
        [HttpPost("merge")]
        public async Task<IActionResult> Merge(
            [FromBody] WishlistMergeRequest request,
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
                return BadRequest(new
                {
                    message = "Dữ liệu yêu cầu không hợp lệ."
                });

            try
            {
                var result = await _wishlistService.MergeAsync(
                    request.ProductIds,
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
