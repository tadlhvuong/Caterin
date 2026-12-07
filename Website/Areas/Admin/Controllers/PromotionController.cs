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
    [Route("admin/promotion")]
    [PermissionModule("Marketing")]
    public class PromotionController : Controller
    {
        private readonly IPromotionService _promotionService;

        public PromotionController(IPromotionService promotionService)
        {
            _promotionService = promotionService;
        }

        [HttpGet("")]
        [PermissionAction(ActionType.View)]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost("get-promotions")]
        [PermissionAction(ActionType.View)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetPromotions(
    [FromBody] PromotionDataTableRequest request,
    CancellationToken cancellationToken)
        {
            var result = await _promotionService.GetDataTableAsync(
                request, cancellationToken);

            if (!result.Succeeded || result.Data == null)
            {
                return Json(new
                {
                    draw = request.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = Array.Empty<object>()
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

        [HttpGet("detail/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
        {
            var result = await _promotionService.GetByIdAsync(id, cancellationToken);

            return Json(result);
        }
        [HttpGet("form")]
        [PermissionAction(ActionType.View)]
        public IActionResult Form()
        {
            return PartialView("~/Areas/Admin/Views/Promotion/_PromotionForm.cshtml");
        }
        [HttpPost("create")]
        [PermissionAction(ActionType.Create)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromBody] PromotionRequest request, CancellationToken cancellationToken = default)
        {
            var result = await _promotionService.CreateAsync(request, cancellationToken);

            return Json(result);
        }

        [HttpPost("edit")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] PromotionRequest request, CancellationToken cancellationToken = default)
        {
            var result = await _promotionService.UpdateAsync(id, request, cancellationToken);

            return Json(result);
        }

        [HttpPost("delete")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
    int id,
    CancellationToken cancellationToken)
        {
            var result = await _promotionService.DeleteAsync(
                id, cancellationToken);

            return Json(result);
        }

        [HttpPost("toggle-publish")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(
    int id,
    CancellationToken cancellationToken)
        {
            var result = await _promotionService.TogglePublishAsync(
                id, cancellationToken);

            return Json(result);
        }

        [HttpGet("search-products")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> SearchProducts(
            string? search,
            int page = 1,
            List<int>? ids = null)
        {
            var result = await _promotionService.SearchProductsAsync(
                search, page, ids);

            return Json(result);
        }

        [HttpGet("search-categories")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> SearchCategories(
            string? search,
            int page = 1,
            List<int>? ids = null)
        {
            var result = await _promotionService.SearchCategoriesAsync(
                search, page, ids);

            return Json(result);
        }
    }
}
