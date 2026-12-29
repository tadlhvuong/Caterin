using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shared.Constants.Permission;
using Shared.Data.Context;
using Shared.Data.Entities.Catelog;
using Shared.Data.Entities.Product;
using Shared.Enums;
using Shared.Interfaces.Core;
using Shared.Interfaces.Log;
using Shared.Requests;
using Shared.Requests.Product;
using Shared.Requests.Product.Brand;
using Shared.Requests.Product.Category;
using Shared.Requests.Product.Collection;
using Shared.Responses.Datatables;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Threading;
using Website.Areas.Admin.Models.Product;
using AttributeEntity = Shared.Data.Entities.Product.Attribute;

namespace Website.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("admin/product")]
    [PermissionModule("Products")]
    public class ProductController : Controller
    {
        private readonly IProductService _productService;

        private readonly ILogger<ProductController> _logger;
        private readonly IActivityLogger _activityLogger;


        private readonly AppDbContext _dbContext;
        public ProductController(AppDbContext dbContext, IProductService productService,
            ILogger<ProductController> logger, IActivityLogger activityLogger)
        {
            _dbContext = dbContext;
            _productService = productService;

            _logger = logger;
            _activityLogger = activityLogger;
        }

        #region Product
        [HttpGet]
        [PermissionAction(ActionType.View)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost("get-products")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetProducts([FromBody] ProductDataTableRequest request, CancellationToken cancellationToken)
        {
            var result = await _productService.GetProductsAsync(request, cancellationToken);

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = result.TotalCount,
                recordsFiltered = result.FilteredCount,
                data = result.Items
            });
        }

        [HttpGet("statuses")]
        [PermissionAction(ActionType.View)]
        public IActionResult GetStatuses()
        {
            var statuses = Enum.GetValues<ProductStatus>()
                .Select(x =>
                {
                    var productStatus = typeof(ProductStatus)
                        .GetMember(x.ToString())
                        .First();

                    var display = productStatus.GetCustomAttribute<DisplayAttribute>();

                    return new
                    {
                        value = (int)x,
                        name = display?.GetShortName() ?? x.ToString()
                    };
                });

            return Ok(statuses);
        }

        [HttpGet("categories")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCategoriesFilter(CancellationToken cancellationToken)
        {
            var categories = await _dbContext.ProductCategories
                .AsNoTracking()
                .Where(x => x.IsActive && !x.IsDeleted)
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .Select(x => new
                {
                    value = (int)x.Id,
                    name = x.Name
                })
                .ToListAsync(cancellationToken);

            return Ok(categories);
        }

        [HttpGet("details/{id}")]
        [PermissionAction(ActionType.View)]
        public ActionResult Details(int id)
        {
            return View();
        }

        [HttpGet("create")]
        [PermissionAction(ActionType.Create)]
        public ActionResult Create()
        {
            return View(new ProductRequest());
        }
        [HttpPost("create")]
        [PermissionAction(ActionType.Create)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
    [FromForm] ProductRequest request,
    CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var result = await _productService.CreateAsync(
                request, cancellationToken);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        error.Field ?? string.Empty,
                        error.Message);
                }

                return ValidationProblem(ModelState);
            }

            var message = request.Action == "Draft"
                ? "Đã lưu sản phẩm vào bản nháp."
                : "Sản phẩm đã được đăng.";

            return Json(new
            {
                success = true,
                message,
                redirectUrl = Url.Action(
                    nameof(Index),
                    "Product",
                    new { area = "Admin" })
            });
        }

        [HttpGet("get-create-product-categories")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCreateProductCategories(CancellationToken cancellationToken)
        {
            var categories = await _productService.GetCreateProductCategoriesAsync(cancellationToken);

            return Json(new
            {
                success = true,
                data = categories
            });
        }

        [HttpGet("get-create-product-brands")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCreateProductBrands(
            CancellationToken cancellationToken)
        {
            var brands = await _productService.GetCreateProductBrandsAsync(cancellationToken);

            return Json(new
            {
                success = true,
                data = brands
            });
        }
        [HttpGet("get-create-product-collections")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCreateProductCollections(
    CancellationToken cancellationToken)
        {
            var collections = await _productService.GetCreateProductCollectionsAsync(cancellationToken);

            return Json(new
            {
                success = true,
                data = collections
            });
        }
        [HttpGet("get-create-attributes")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCreateAttributes(CancellationToken cancellationToken)
        {
            var attributes = await _productService.GetCreateAttributesAsync(cancellationToken);

            return Json(new
            {
                success = true,
                data = attributes
            });
        }
        
        [HttpGet("edit/{id:int}")]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> Update(int id, CancellationToken cancellationToken)
        {
            var model = new ProductRequest
            {
                Id = id
            };

            return View(model);
        }

        [HttpGet("get-update-product")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetUpdateProduct(int id, CancellationToken cancellationToken)
        {
            var result = await _productService.GetUpdateProductAsync(id, cancellationToken);

            if (!result.Succeeded)
            {
                return NotFound(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Ok(new
            {
                success = true,
                data = result.Data
            });
        }

        [HttpPost("edit")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
            public async Task<IActionResult> Update(
          [FromForm] ProductRequest request,
          CancellationToken cancellationToken)
        {
            var form = await Request.ReadFormAsync();

            Console.WriteLine("Form keys:");
            foreach (var key in form.Keys.Where(x =>
                x.StartsWith("ProductImages", StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine($"{key} = {form[key]}");
            }

            Console.WriteLine("Files:");
            foreach (var file in form.Files)
            {
                Console.WriteLine($"{file.Name} = {file.FileName}");
            }

            Console.WriteLine($"Bound count: {request.ProductImages?.Count ?? -1}");
            Console.WriteLine($"ModelState valid: {ModelState.IsValid}");

            foreach (var error in ModelState)
            {
                if (error.Value?.Errors.Count > 0)
                {
                    Console.WriteLine($"{error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                }
            }

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var result = await _productService.UpdateAsync(
                request, cancellationToken);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        error.Field ?? string.Empty,
                        error.Message);
                }

                return ValidationProblem(ModelState);
            }

            var message = request.Action?.ToLowerInvariant() switch
            {
                "draft" => "Đã lưu sản phẩm vào bản nháp.",
                "publish" => "Sản phẩm đã được đăng.",
                _ => result.Message ?? "Cập nhật sản phẩm thành công."
            };

            return Json(new
            {
                success = true,
                message,
                redirectUrl = Url.Action(
                    nameof(Index),
                    "Product",
                    new { area = "Admin" })
            });
        }

        [HttpGet("delete/{id}")]
        [PermissionAction(ActionType.Delete)]
        public ActionResult Delete(int id)
        {
            return View();
        }
        [HttpPost("delete")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromBody] DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var result = await _productService.MoveToDraftAsync(request, cancellationToken);

            if (!result.Succeeded)
            {
                return Json(new
                {
                    success = false,
                    message = result.Errors.FirstOrDefault()?.Message ?? "Không thể chuyển sản phẩm về bản nháp."
                });
            }

            return Json(new
            {
                success = true,
                message = "Đã chuyển sản phẩm về bản nháp."
            });
        }

        [HttpGet("generate-slug-product")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GenerateSlugProduct(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Category name is required."
                });
            }

            var slug = await _productService.GenerateUniqueSlugProductAsync(name);

            return Json(new
            {
                success = true,
                slug
            });
        }

        [HttpPost("toggle-suspend")]
        [PermissionAction(ActionType.Edit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSuspend([FromBody] DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var result = await _productService.ToggleSuspendAsync(request.Id, cancellationToken);

            if (!result.Succeeded)
            {
                return Json(new
                {
                    success = false,
                    message = result.Message
                });
            }

            return Json(new
            {
                success = true,
                message = result.Message,
                status = result.Data
            });
        }
        #endregion Product

        #region Category
        [HttpGet("product-category")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> ProductCategory(int id = 0)
        {
            var model = new ProductCategoryViewModel
            {
                Statuses =
                    [
                        new SelectListItem
                        {
                            Value = "true",
                            Text = "Active"
                        },
                        new SelectListItem
                        {
                            Value = "false",
                            Text = "Inactive"
                        }
                    ],
                EditCategory = new EditProductCategoryRequest()
            };
            ViewData["Statuses"] = new List<SelectListItem>
                   {
                        new SelectListItem
                        {
                            Value = "true",
                            Text = "Active"
                        },
                        new SelectListItem
                        {
                            Value = "false",
                            Text = "Inactive"
                        }
            };
            return View(model.EditCategory);
       
        }

        [HttpPost("edit-product-category")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> EditProductCategory(EditProductCategoryRequest model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var existsSlug = await _productService.ExistsBySlugCategoryAsync(model.Slug, model.Id);
            if (existsSlug)
            {
                ModelState.AddModelError(nameof(model.Slug), $"{model.Slug} đã tồn tại.");
                return ValidationProblem(ModelState);
            }

            var result = await _productService.SaveCategoryAsync(model, cancellationToken);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {

                    ModelState.AddModelError(
                        error.Field ?? string.Empty,
                        error.Message);
                }
                return ValidationProblem(ModelState);
            }
            return Json(new
            {
                success = true,
                message = model.Id == 0 ? "Thêm thành công" : "Cập nhật thành công",
                id = result.Data
            });
        }

        [HttpPost("delete-category")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory([FromBody] DeleteFormRequest request, CancellationToken cancellationToken)
        {
            if (request.Id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Danh mục không hợp lệ."
                });
            }

            var result = await _productService.DeleteCategoryAsync(request, cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Errors.FirstOrDefault()?.Message ?? "Không thể xóa danh mục."
                });

            }
            var name = _dbContext.ProductCategories.FirstOrDefault(x => x.Id == result.Data)?.Name;
            return Ok(new
            {
                success = true,
                message = name + " đã được xóa thành công.",
                data = result.Data
            });
        }

        [HttpGet("get-category/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _productService.GetCategoryIdAsync(id);

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = category.Id,
                    name = category.Name,
                    slug = category.Slug,
                    description = category.Description,

                    seoTitle = category.SeoTitle,
                    seoDescription = category.SeoDescription,
                    seoKeywords = category.SeoKeywords,
                    canonicalUrl = category.CanonicalUrl,
                    noIndex = category.NoIndex,

                    displayOrder = category.DisplayOrder,
                    isActive = category.IsActive
                }
            });
        }
        [HttpPost("get-categories")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCategoryList([FromBody] DataTableRequest request)
        {
            var result = await _productService.GetCategoryListAsync(request);

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = result.TotalCount,
                recordsFiltered = result.FilteredCount,
                data = result.Items
            });
        }

        [HttpGet("generate-slug-category")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GenerateSlugCategory(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Category name is required."
                });
            }

            var slug = await _productService.GenerateUniqueSlugCategoryAsync(name);

            return Json(new
            {
                success = true,
                slug
            });
        }
        #endregion Category

        #region Attribute
        [HttpGet("product-attribute")]
        [PermissionAction(ActionType.View)]
        public IActionResult ProductAttribute(int id = 0)
        {
            return View(new AttributeEntity());
        }

        [HttpPost("edit-product-attribute")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> EditProductAttribute(AttributeEntity model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var existsSlug = await _productService.ExistsByCodeAttributeAsync(model.Code);
            if (existsSlug)
            {
                ModelState.AddModelError(nameof(model.Code), $"{model.Code} đã tồn tại.");
                return ValidationProblem(ModelState);
            }

            var result = await _productService.SaveAttributeAsync(model, cancellationToken);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
                }
                return ValidationProblem(ModelState);
            }
            return Json(new
            {
                success = true,
                message = model.Id == 0 ? "Thêm thành công" : "Cập nhật thành công",
                id = result.Data
            });
        }

        [HttpPost("delete-attribute")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttribute([FromBody] DeleteFormRequest request, CancellationToken cancellationToken)
        {
            if (request.Id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Biến thể không hợp lệ."
                });
            }

            var result = await _productService.DeleteAttributeAsync(request, cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Errors.FirstOrDefault()?.Message ?? "Không thể xóa attribute."
                });

            }
            var name = _dbContext.Attributes.FirstOrDefault(x => x.Id == result.Data)?.Name;
            return Ok(new
            {
                success = true,
                message = name + " đã được xóa thành công.",
                data = result.Data
            });
        }

        [HttpPost("get-attributes")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetAttributeList([FromBody] DataTableRequest request)
        {
            var result = await _productService.GetAttributeListAsync(request);

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = result.TotalCount,
                recordsFiltered = result.FilteredCount,
                data = result.Items
            });
        }

        [HttpGet("get-attribute/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetAttribute(int id)
        {
            var attribute = await _productService.GetAttributeIdAsync(id);

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = attribute.Id,
                    name = attribute.Name,
                    code = attribute.Code,
                }
            });
        }
        #endregion Attribute


        #region Brand

        [HttpGet("brand")]
        [PermissionAction(ActionType.View)]
        public IActionResult Brand()
        {
            var model = new BrandViewModel
            {
                Statuses =
                [
                    new SelectListItem
                    {
                        Value = "true",
                        Text = "Active"
                    },
                    new SelectListItem
                    {
                        Value = "false",
                        Text = "Inactive"
                    }
                ],
                EditBrand = new EditBrandRequest()
            };

            ViewData["Statuses"] = new List<SelectListItem>
                {
                    new SelectListItem
                    {
                        Value = "true",
                        Text = "Active"
                    },
                    new SelectListItem
                    {
                        Value = "false",
                        Text = "Inactive"
                    }
                };

            return View(model);
        }

        [HttpPost("edit-brand")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> EditBrand(EditBrandRequest model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var existsSlug = await _productService.ExistsBySlugBrandAsync(model.Slug, model.Id);

            if (existsSlug)
            {
                ModelState.AddModelError(nameof(model.Slug), $"{model.Slug} đã tồn tại.");

                return ValidationProblem(ModelState);
            }

            var result = await _productService.SaveBrandAsync(
                model,
                cancellationToken);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        error.Field ?? string.Empty,
                        error.Message);
                }

                return ValidationProblem(ModelState);
            }

            return Json(new
            {
                success = true,
                message = model.Id == 0
                    ? "Thêm thành công"
                    : "Cập nhật thành công",
                id = result.Data
            });
        }

        [HttpPost("delete-brand")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBrand(
            [FromBody] DeleteFormRequest request, CancellationToken cancellationToken)
        {
            if (request.Id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Thương hiệu không hợp lệ."
                });
            }

            var result = await _productService.DeleteBrandAsync(request, cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Errors.FirstOrDefault()?.Message
                        ?? "Không thể xóa thương hiệu."
                });
            }

            var name = _dbContext.Brands
                .FirstOrDefault(x => x.Id == result.Data)?.Name;

            return Ok(new
            {
                success = true,
                message = name + " đã được xóa thành công.",
                data = result.Data
            });
        }

        [HttpGet("get-brand/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetBrand(int id)
        {
            var brand = await _productService.GetBrandIdAsync(id);

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = brand.Id,
                    name = brand.Name,
                    slug = brand.Slug,
                    description = brand.Description,
                    logoUrl = brand.LogoUrl,

                    seoTitle = brand.SeoTitle,
                    seoDescription = brand.SeoDescription,
                    seoKeywords = brand.SeoKeywords,
                    canonicalUrl = brand.CanonicalUrl,
                    noIndex = brand.NoIndex,

                    isActive = brand.IsActive
                }
            });
        }

        [HttpPost("get-brands")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetBrandList(
            [FromBody] DataTableRequest request)
        {
            var result = await _productService.GetBrandListAsync(request);

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = result.TotalCount,
                recordsFiltered = result.FilteredCount,
                data = result.Items
            });
        }

        [HttpGet("generate-slug-brand")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GenerateSlugBrand(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Brand name is required."
                });
            }

            var slug = await _productService.GenerateUniqueSlugBrandAsync(name);

            return Json(new
            {
                success = true,
                slug
            });
        }

        #endregion Brand

        #region Collection

        [HttpGet("collection")]
        [PermissionAction(ActionType.View)]
        public IActionResult ProductCollection()
        {
            var model = new CollectionViewModel
            {
                Statuses =
                [
                    new SelectListItem
                    {
                        Value = "true",
                        Text = "Active"
                    },
                    new SelectListItem
                    {
                        Value = "false",
                        Text = "Inactive"
                    }
                ],
                EditCollection = new EditCollectionRequest()
            };

            ViewData["Statuses"] = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Value = "true",
                    Text = "Active"
                },
                new SelectListItem
                {
                    Value = "false",
                    Text = "Inactive"
                }
            };

            return View(model);
        }

        [HttpPost("edit-collection")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.Edit)]
        public async Task<IActionResult> EditCollection(EditCollectionRequest model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var existsSlug = await _productService.ExistsBySlugCollectionAsync(model.Slug, model.Id);

            if (existsSlug)
            {
                ModelState.AddModelError(nameof(model.Slug), $"{model.Slug} đã tồn tại.");

                return ValidationProblem(ModelState);
            }

            var result = await _productService.SaveCollectionAsync(model, cancellationToken);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
                }

                return ValidationProblem(ModelState);
            }

            return Json(new
            {
                success = true,
                message = model.Id == 0 ? "Thêm thành công" : "Cập nhật thành công",
                id = result.Data
            });
        }

        [HttpPost("delete-collection")]
        [PermissionAction(ActionType.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCollection([FromBody] DeleteFormRequest request, CancellationToken cancellation)
        {
            if (request.Id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Bộ sưu tập không hợp lệ."
                });
            }

            var result = await _productService.DeleteCollectionAsync(request, cancellation);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result.Errors.FirstOrDefault()?.Message ?? "Không thể xóa bộ sưu tập."
                });
            }

            var name = _dbContext.Collections
                .FirstOrDefault(x => x.Id == result.Data)?.Name;

            return Ok(new
            {
                success = true,
                message = name + " đã được xóa thành công.",
                data = result.Data
            });
        }

        [HttpGet("get-collection/{id:int}")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCollection(int id)
        {
            var collection = await _productService.GetCollectionIdAsync(id);

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = collection.Id,
                    name = collection.Name,
                    slug = collection.Slug,
                    description = collection.Description,
                    imageUrl = collection.ImageUrl,

                    seoTitle = collection.SeoTitle,
                    seoDescription = collection.SeoDescription,
                    seoKeywords = collection.SeoKeywords,
                    canonicalUrl = collection.CanonicalUrl,
                    noIndex = collection.NoIndex,

                    isActive = collection.IsActive
                }
            });
        }

        [HttpPost("get-collections")]
        [ValidateAntiForgeryToken]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GetCollectionList(
            [FromBody] DataTableRequest request)
        {
            var result = await _productService.GetCollectionListAsync(request);

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = result.TotalCount,
                recordsFiltered = result.FilteredCount,
                data = result.Items
            });
        }

        [HttpGet("generate-slug-collection")]
        [PermissionAction(ActionType.View)]
        public async Task<IActionResult> GenerateSlugCollection(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Collection name is required."
                });
            }

            var slug = await _productService.GenerateUniqueSlugCollectionAsync(name);

            return Json(new
            {
                success = true,
                slug
            });
        }

        #endregion Collection
    }
}
