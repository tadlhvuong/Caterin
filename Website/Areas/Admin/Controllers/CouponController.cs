using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Constants.Permission;
using Shared.Enums;
using Shared.Interfaces.Marketing;
using Shared.Requests.Marketing;
using Shared.Responses.Datatables;

namespace Website.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [Route("admin/coupon")]
    [PermissionModule("Marketing")]
    public class CouponController : Controller
    {
        private readonly ICouponService _couponService;

        public CouponController(ICouponService couponService)
        {
            _couponService = couponService;
        }

        // GET: /admin/coupons
        [HttpGet("")]
        [PermissionAction(ActionType.View)]
        public IActionResult Index()
        {
            return View();
        }

        // GET: /admin/coupons/list

        [HttpPost("get-coupons")]
        [PermissionAction(ActionType.View)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetCoupons(
            [FromBody] CouponDataTableRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _couponService.GetDataTableAsync(
                request,
                cancellationToken);

            if (!result.Succeeded || result.Data is null)
            {
                return Json(new
                {
                    draw = request.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = Array.Empty<object>(),
                    message = result.Errors.FirstOrDefault()?.Message
                });
            }

            return Json(new
            {
                draw = result.Data.Draw,
                recordsTotal = result.Data.RecordsTotal,
                recordsFiltered = result.Data.RecordsFiltered,
                data = result.Data.Data
            });
        }
        [HttpGet("form")]
        [PermissionAction(ActionType.View)]
        public IActionResult Form()
        {
            return PartialView(
                 "~/Areas/Admin/Views/Coupon/_CouponForm.cshtml",
                new CouponRequest());
        }
        // GET: /admin/coupons/detail/1
        [HttpGet("detail/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetById(
    int id,
    CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "Coupon không hợp lệ."
                });
            }

            var result = await _couponService.GetByIdAsync(
                id,
                cancellationToken);

            if (!result.Succeeded)
            {
                return NotFound(result);
            }

            return Json(result);
        }

        // POST: /admin/coupons/create
        [HttpPost("create")]
        [PermissionAction(ActionType.Create)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromForm] CouponRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    succeeded = false,
                    message = "Dữ liệu Coupon không hợp lệ.",
                    errors = ModelState
                        .Where(x => x.Value?.Errors.Count > 0)
                        .ToDictionary(
                            x => x.Key,
                            x => x.Value!.Errors
                                .Select(e => e.ErrorMessage)
                                .ToArray())
                });
            }

            var result = await _couponService.CreateAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/coupons/edit
        [HttpPost("edit")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromForm] CouponRequest request,
            CancellationToken cancellationToken)
        {
            if (request.Id <= 0)
            {
                return Json(new
                {
                    succeeded = false,
                    message = "Coupon không hợp lệ."
                });
            }

            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    succeeded = false,
                    message = "Dữ liệu Coupon không hợp lệ.",
                    errors = ModelState
                        .Where(x => x.Value?.Errors.Count > 0)
                        .ToDictionary(
                            x => x.Key,
                            x => x.Value!.Errors
                                .Select(e => e.ErrorMessage)
                                .ToArray())
                });
            }

            var result = await _couponService.UpdateAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/coupons/delete
        [HttpPost("delete")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            [FromForm] int id,
            CancellationToken cancellationToken)
        {
            var result = await _couponService.DeleteAsync(
                id,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/coupons/toggle-publish
        [HttpPost("toggle-publish")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(
            [FromForm] int id,
            CancellationToken cancellationToken)
        {
            var result = await _couponService.TogglePublishAsync(
                id,
                cancellationToken);

            return Json(result);
        }


        [HttpGet("search-products")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> SearchProducts(
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] List<int>? ids = null,
            CancellationToken cancellationToken = default)
        {
            var result = await _couponService.SearchProductsAsync(
                search,
                page,
                ids,
                cancellationToken);

            if (!result.Succeeded)
                return BadRequest(result);

            return Json(result.Data);
        }

        [HttpGet("search-categories")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> SearchCategories(
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] List<int>? ids = null,
            CancellationToken cancellationToken = default)
        {
            var result = await _couponService.SearchCategoriesAsync(
                search,
                page,
                ids,
                cancellationToken);

            if (!result.Succeeded)
                return BadRequest(result);

            return Json(result.Data);
        }

    }
}
