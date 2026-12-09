using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Constants.Permission;
using Shared.Enums;
using Shared.Interfaces.Marketing;
using Shared.Requests.Marketing;
using Shared.Responses.Marketing;

namespace Website.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [Route("admin/flash-sale")]
    [PermissionModule("Marketing")]
    public class FlashSaleController : Controller
    {
        private readonly IFlashSaleService _flashSaleService;

        public FlashSaleController(
            IFlashSaleService flashSaleService)
        {
            _flashSaleService = flashSaleService;
        }

        // GET: /admin/flash-sale
        [HttpGet("")]
        [PermissionAction(ActionType.View)]
        public IActionResult Index()
        {
            return View();
        }
        // GET: /admin/flash-sale/form
        // GET: /admin/flash-sale/form?id=1
        // GET: /admin/flash-sale/form
        // GET: /admin/flash-sale/form?id=1
        // GET: /admin/flash-sale/form?id=1&mode=detail
        [HttpGet("form")]
        [PermissionAction(ActionType.View)]
        public IActionResult Form(
            int? id,
            string? mode)
        {
            var isDetail = string.Equals(
                mode,
                "detail",
                StringComparison.OrdinalIgnoreCase);

            if (isDetail && (!id.HasValue || id.Value <= 0))
                return BadRequest();

            if (id.HasValue && id.Value <= 0)
                return BadRequest();

            ViewBag.IsDetail = isDetail;
            ViewBag.FlashSaleId = id;

            return View();
        }
        // POST: /admin/flash-sale/get-flash-sales
        [HttpPost("get-flash-sales")]
        [PermissionAction(ActionType.View)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetFlashSales(
    [FromBody] FlashSaleDataTableRequest request,
    CancellationToken cancellationToken)
        {
            var result = await _flashSaleService.GetDataTableAsync(
                request,
                cancellationToken);

            if (!result.Succeeded || result.Data == null)
            {
                return Json(new
                {
                    draw = request.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new List<FlashSaleDataTableItemResponse>()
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

        // GET: /admin/flash-sale/detail/1
        [HttpGet("detail/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _flashSaleService.GetByIdAsync(
                id,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/create
        [HttpPost("create")]
        [PermissionAction(ActionType.Create)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromBody] FlashSaleCreateRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            var result = await _flashSaleService.CreateAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/edit
        [HttpPost("edit")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(
            [FromBody] FlashSaleUpdateRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            var result = await _flashSaleService.UpdateAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/delete
        [HttpPost("delete")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            [FromForm] int id,
            CancellationToken cancellationToken)
        {
            var result = await _flashSaleService.DeleteAsync(
                id,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/add-item
        [HttpPost("add-item")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddItem(
            [FromBody] FlashSaleItemCreateRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _flashSaleService.AddItemAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/edit-item
        [HttpPost("edit-item")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateItem(
            [FromBody] FlashSaleItemUpdateRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _flashSaleService.UpdateItemAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // POST: /admin/flash-sale/remove-item
        [HttpPost("remove-item")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveItem(
            [FromForm] int id,
            CancellationToken cancellationToken)
        {
            var result = await _flashSaleService.RemoveItemAsync(
                id,
                cancellationToken);

            return Json(result);
        }

        [HttpPost("get-available-variants")]
        [PermissionAction(ActionType.View)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetAvailableVariants(
    [FromBody] FlashSaleVariantDataTableRequest request,
    CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _flashSaleService.GetAvailableVariantsAsync(
                request,
                cancellationToken);

            if (!result.Succeeded || result.Data == null)
            {
                return Json(new
                {
                    draw = request.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = new List<FlashSaleVariantDataTableItemResponse>(),
                    message = result.Message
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


        [HttpPost("update-product-order-limit")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> UpdateProductOrderLimit(
            [FromBody] FlashSaleProductUpdateRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _flashSaleService.UpdateProductOrderLimitAsync(
                request,
                cancellationToken);

            return Json(result);
        }

        // GET: /admin/flash-sale/available-time-slots?date=2026-12-10
        // GET: /admin/flash-sale/available-time-slots?date=2026-12-10&flashSaleId=1
        [HttpGet("available-time-slots")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetAvailableTimeSlots(
            [FromQuery] DateTime date,
            [FromQuery] int? flashSaleId,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _flashSaleService.GetAvailableTimeSlotsAsync(
                date,
                flashSaleId,
                cancellationToken);

            return Json(result);
        }
    }
}
