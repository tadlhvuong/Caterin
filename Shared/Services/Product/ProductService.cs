using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Catelog;
using Shared.Data.Entities.Inventory;
using Shared.Data.Entities.Media;
using Shared.Data.Entities.Product;
using Shared.DTOs.Identity;
using Shared.DTOs.Inventory;
using Shared.DTOs.Product;
using Shared.Enums;
using Shared.Interfaces.Core;
using Shared.Interfaces.Log;
using Shared.Interfaces.Media;
using Shared.Requests;
using Shared.Requests.Product;
using Shared.Requests.Product.Brand;
using Shared.Requests.Product.Category;
using Shared.Requests.Product.Collection;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.Responses.Product;
using System.Text.Json;
using System.Threading;
using static Shared.Common.CommonHelper;
using AttributeEntity = Shared.Data.Entities.Product.Attribute;
using ProductEntity = Shared.Data.Entities.Product.Product;

namespace Shared.Services.Product
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _dbContext;
        private readonly MediaStorageOptions _mediaStorage;
        private readonly IMediaService _mediaService;

        private readonly ILogger<ProductService> _logger;
        private readonly ILogSafetyService _logSafetyService;
        public ProductService(AppDbContext dbContext, IOptions<MediaStorageOptions> mediaStorage, IMediaService mediaService,
            ILogger<ProductService> logger, ILogSafetyService logSafetyService)
        {
            _dbContext = dbContext;
            _mediaService = mediaService;
            _mediaStorage = mediaStorage.Value;

            _logger = logger;
            _logSafetyService = logSafetyService;
        }

        public async Task<PagedResult<ProductListResult>> GetProductsAsync(ProductDataTableRequest request, CancellationToken cancellationToken)
        {

            var query = _dbContext.Products.AsNoTracking().AsQueryable();

            var totalCount = await query.CountAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x => x.Name.Contains(search) || (x.Sku != null && x.Sku.Contains(search)));
            }

            if (request.Status.HasValue && Enum.IsDefined(typeof(ProductStatus), request.Status.Value))
            {
                var status = (ProductStatus)request.Status.Value;

                query = query.Where(x => x.Status == status);
            }
            if (request.CategoryId.HasValue && request.CategoryId.Value > 0)
            {
                query = query.Where(x => x.CategoryId == request.CategoryId.Value);
            }
            if (request.Stock.HasValue)
            {
                if (request.Stock.Value == 1)
                {
                    // Còn hàng
                    query = query.Where(x => x.Variants.Where(v => v.IsActive).SelectMany(v => v.InventoryStocks)
                            .Any(s => s.AvailableQuantity > 0));
                }
                else if (request.Stock.Value == 0)
                {
                    // Hết hàng
                    query = query.Where(x => !x.Variants.Where(v => v.IsActive)
                            .SelectMany(v => v.InventoryStocks).Any(s => s.AvailableQuantity > 0));
                }
            }

            var filteredCount = await query.CountAsync(cancellationToken);

            var sortColumn = request.SortColumn?.ToLower();

            query = sortColumn switch
            {
                "productname" or "name" =>
                    request.SortDirection == "desc"
                        ? query.OrderByDescending(x => x.Name)
                        : query.OrderBy(x => x.Name),

                "sku" =>
                    request.SortDirection == "desc"
                        ? query.OrderByDescending(x => x.Sku)
                        : query.OrderBy(x => x.Sku),

                "price" =>
    request.SortDirection == "desc"
        ? query.OrderByDescending(x =>
            x.Variants
                .Where(v => v.IsActive && !v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .Min()
            ?? x.Variants
                .Where(v => v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .FirstOrDefault()
            ?? 0)
        : query.OrderBy(x =>
            x.Variants
                .Where(v => v.IsActive && !v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .Min()
            ?? x.Variants
                .Where(v => v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .FirstOrDefault()
            ?? 0),

                "status" =>
                    request.SortDirection == "desc"
                        ? query.OrderByDescending(x => x.Status)
                        : query.OrderBy(x => x.Status),

                _ => query.OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            };

            var items = await query
    .Skip(request.Start)
    .Take(request.Length)
    .Select(x => new ProductListResult
    {
        Id = x.Id,

        Name = x.Name,
        Slug = x.Slug,
        ShortDescription = x.ShortDescription,

        ImageUrl = x.ProductMedias.Where(i => i.IsPrimary)
            .Select(i => i.MediaFile.StoragePath == null ? null
                : i.MediaFile.StoragePath.StartsWith("/uploads/") ? i.MediaFile.StoragePath : "/uploads/" + i.MediaFile.StoragePath)
            .FirstOrDefault(),

        CategoryId = x.CategoryId,
        CategoryName = x.Category != null ? x.Category.Name : string.Empty,
        Sku = x.Sku,

        // =====================================================
        // PRICE
        // Real variants first, otherwise default variant
        // =====================================================

        MinPrice = x.Variants
            .Where(v => v.IsActive && !v.IsDefault)
            .Select(v => (decimal?)v.Price)
            .Min()
            ?? x.Variants
                .Where(v => v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .FirstOrDefault()
            ?? 0,

        MaxPrice = x.Variants
            .Where(v => v.IsActive && !v.IsDefault)
            .Select(v => (decimal?)v.Price)
            .Max()
            ?? x.Variants
                .Where(v => v.IsDefault)
                .Select(v => (decimal?)v.Price)
                .FirstOrDefault()
            ?? 0,

        // =====================================================
        // INVENTORY
        // Real variants first, otherwise default variant
        // =====================================================

        Quantity = x.Variants.Any(v => v.IsActive && !v.IsDefault)
            ? x.Variants
                .Where(v => v.IsActive && !v.IsDefault)
                .SelectMany(v => v.InventoryStocks)
                .Sum(s => s.AvailableQuantity)
            : x.Variants
                .Where(v => v.IsDefault)
                .SelectMany(v => v.InventoryStocks)
                .Sum(s => s.AvailableQuantity),

        InStock = x.Variants.Any(v => v.IsActive && !v.IsDefault)
            ? x.Variants
                .Where(v => v.IsActive && !v.IsDefault)
                .SelectMany(v => v.InventoryStocks)
                .Any(s => s.AvailableQuantity > 0)
            : x.Variants
                .Where(v => v.IsDefault)
                .SelectMany(v => v.InventoryStocks)
                .Any(s => s.AvailableQuantity > 0),

        Status = x.Status,
        IsFeatured = x.IsFeatured,
        DisplayOrder = x.DisplayOrder,
        CreatedAt = x.CreatedAt
    })
    .ToListAsync(cancellationToken);

            // Result
            return new PagedResult<ProductListResult>
            {
                Items = items,
                Page = request.Length > 0
                    ? request.Start / request.Length + 1
                    : 1,
                PageSize = request.Length,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }

        public async Task<List<SelectListItem>> GetCreateProductCategoriesAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.ProductCategories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                }).ToListAsync(cancellationToken);
        }

        #region Product Brand / Collection

        public async Task<List<SelectListItem>> GetCreateProductBrandsAsync(
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Brands
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.IsActive)
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<SelectListItem>> GetCreateProductCollectionsAsync(
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Collections
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.IsActive)
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        #endregion
        public async Task<List<SelectListItem>> GetCreateAttributesAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Attributes.AsNoTracking().OrderBy(x => x.CreatedAt)
                .Select(x => new SelectListItem
                {
                    Value = x.Code.ToString(),
                    Text = x.Name
                }).ToListAsync(cancellationToken);
        }

        #region Create product 
        public async Task<ServiceResult<int>> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default)
        {
            var sku = request.Sku.Trim();
            //validate SKU
            var skuExists = await _dbContext.Products.AnyAsync(x => x.Sku == sku, cancellationToken);
            var nowUtc = DateTime.Now;
            if (skuExists)
            {
                return ServiceResult<int>.Fail($"SKU '{sku}' đã tồn tại.");
            }

            //Validate SLUG
            var slug = string.IsNullOrWhiteSpace(request.Slug) ? SlugHelper.Generate(request.Name) : SlugHelper.Generate(request.Slug);

            var slugExists = await _dbContext.Products.AnyAsync(x => x.Slug == slug, cancellationToken);

            if (slugExists)
            {
                slug = $"{slug}-{Guid.NewGuid():N}";
            }

            var status = request.Action switch
            {
                "publish" => ProductStatus.Active,
                "draft" => ProductStatus.Draft,
                _ => ProductStatus.Draft
            };

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {// Parse variant product
                var productVariants = string.IsNullOrWhiteSpace(request.Variants)
                    ? []
                    : JsonSerializer.Deserialize<List<ProductVariantRequest>>(
                        request.Variants,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        }) ?? [];

                if (productVariants.Count == 0)
                {
                    if (request.DefaultVariant?.Weight is null or <= 0)
                    {
                        return ServiceResult<int>.Fail(
                            "Vui lòng nhập khối lượng sản phẩm hợp lệ.");
                    }
                }
                else
                {
                    if (productVariants.Any(x => x.Weight <= 0))
                    {
                        return ServiceResult<int>.Fail(
                            "Vui lòng nhập khối lượng hợp lệ cho tất cả phân loại.");
                    }

                    ValidateVariantRequests(productVariants);
                }

                var product = new ProductEntity
                {
                    Sku = sku,
                    Name = request.Name.Trim(),
                    Slug = slug,
                    Description = request.Description,

                    CategoryId = request.CategoryId,
                    BrandId = request.BrandId,

                    MetaTitle = request.MetaTitle?.Trim(),
                    MetaDescription = request.MetaDescription?.Trim(),
                    MetaKeywords = request.MetaKeywords?.Trim(),
                    CanonicalUrl = request.CanonicalUrl,
                    NoIndex = request.NoIndex,

                    IsFeatured = request.IsFeatured,
                    Status = status,

                    CreatedAt = DateTime.UtcNow,
                };

                await _dbContext.Products.AddAsync(product, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);

                //Create product images

                if (request.ProductImages != null && request.ProductImages.Count > 0)
                {
                    await CreateProductImagesAsync(product, request.ProductImages, cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                //Create tags product
                await AddProductCollectionsAsync(product.Id, request.SelectedCollectionIds);
                await CreateProductTagsAsync(product, request.Tags, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);

                //Create variants product
                if (productVariants != null && productVariants.Count > 0)
                {
                    var variants = await CreateVariantsAsync(product, productVariants, cancellationToken);
                    //Create variant attribute 
                    await CreateVariantAttributesAsync(variants, productVariants, nowUtc, cancellationToken);
                    //Create variant image
                    await CreateVariantImagesAsync(variants, request.VariantImages, cancellationToken);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    var inventoryItems = variants.Select(variant =>
                    {
                        var variantRequest = productVariants.First(x => x.Sku == variant.Sku);

                        return new InitialInventoryItem
                        {
                            ProductVariantId = variant.Id,
                            Quantity = variantRequest.Stock
                        };
                    });
                    await CreateInventoryForVariantsAsync(inventoryItems, product.Id, cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);

                }
                //Create variant product ảo
                else
                {
                    if (request.DefaultVariant?.Weight is null or <= 0)
                    {
                        return ServiceResult<int>.Fail(
                            "Vui lòng nhập khối lượng sản phẩm hợp lệ.");
                    }

                    var defaultVariant = new ProductVariant
                    {
                        ProductId = product.Id,
                        Name = product.Name,
                        Sku = request.DefaultVariant.Sku ?? product.Sku,
                        Price = request.DefaultVariant.Price,
                        Weight = request.DefaultVariant.Weight,
                        IsDefault = true,
                        IsActive = true,
                        DisplayOrder = 0,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.ProductVariants.AddAsync(defaultVariant, cancellationToken);
                    await _dbContext.SaveChangesAsync(cancellationToken);

                    // Create stock
                    await CreateInventoryForVariantsAsync(
                        new[]
                        {
                            new InitialInventoryItem
                            {
                                ProductVariantId = defaultVariant.Id,
                                Quantity = request.DefaultVariant.Stock
                            }
                        },
                        product.Id,
                        cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
                await transaction.CommitAsync(cancellationToken);
                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductCreated, "Product", product.Id.ToString(), $"Tạo sản phẩm '{product.Name}'");
                return ServiceResult<int>.Success(product.Id);
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Error creating product. SKU: {Sku}, Name: {ProductName}", sku, request.Name);
                return ServiceResult<int>.Fail("Không thể lưu sản phẩm. Vui lòng thử lại.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Unexpected error creating product. SKU: {Sku}, Name: {ProductName}", sku, request.Name);
                return ServiceResult<int>.Fail("Đã xảy ra lỗi khi tạo sản phẩm.");
            }
        }
        private async Task AddProductCollectionsAsync(
    int productId,
    IEnumerable<int>? collectionIds)
        {
            var selectedIds = collectionIds?
                .Where(id => id > 0)
                .Distinct()
                .ToList() ?? [];

            if (selectedIds.Count == 0)
                return;

            var newLinks = selectedIds
                .Select(collectionId => new ProductCollection
                {
                    ProductId = productId,
                    CollectionId = collectionId
                })
                .ToList();

            await _dbContext.ProductCollections.AddRangeAsync(newLinks);
        }
        private async Task CreateProductImagesAsync(ProductEntity product, List<ProductImageRequest>? images, CancellationToken cancellationToken = default)
        {
            if (images != null)
            {
                foreach (var image in images.OrderBy(x => x.DisplayOrder))
                {
                    if (image.File == null || image.File.Length == 0)
                        continue;

                    var mediaFile = await SaveMediaFileAsync(image.File, cancellationToken);

                    product.ProductMedias.Add(new ProductMedia
                    {
                        MediaFile = mediaFile,
                        DisplayOrder = image.DisplayOrder,
                        IsPrimary = image.IsPrimary
                    });
                }
            }

        }

        private async Task<MediaFile> SaveMediaFileAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var extension = Path.GetExtension(file.FileName);

            var fileName = $"{Guid.NewGuid():N}{extension}";

            var relativeDirectory = Path.Combine(
               "Product",
                now.ToString("yyyy"),
                now.ToString("MM"));

            var relativePath = Path.Combine(
                relativeDirectory,
                fileName);

            var physicalDirectory = Path.Combine(
                _mediaStorage.RootPath,
                relativeDirectory);

            Directory.CreateDirectory(physicalDirectory);

            var physicalPath = Path.Combine(
                _mediaStorage.RootPath,
                relativePath);

            await using var stream = new FileStream(
                physicalPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await file.CopyToAsync(
                stream,
                cancellationToken);

            var mediaFile = new MediaFile
            {
                FileName = fileName,
                OriginalFileName = file.FileName,
                StoragePath = relativePath.Replace('\\', '/'),
                ContentType = file.ContentType,
                Size = file.Length,
                CreatedAt = now
            };

            _dbContext.MediaFiles.Add(mediaFile);

            return mediaFile;
        }
        private async Task<List<ProductVariant>> CreateVariantsAsync(ProductEntity product, ICollection<ProductVariantRequest>? requests,
        CancellationToken cancellationToken = default)
        {
            if (requests == null || requests.Count == 0)
            {
                return [];
            }

            var requestList = requests.ToList();

            await ValidateVariantSkusAsync(product.Id, requests, cancellationToken);
            if (requestList.Any(x => x.Weight <= 0))
            {
                throw new InvalidOperationException(
                    "Khối lượng của tất cả biến thể phải lớn hơn 0 gram.");
            }

            var variants = new List<ProductVariant>(requestList.Count);

            for (var i = 0; i < requestList.Count; i++)
            {
                var request = requestList[i];

                var variant = BuildVariant(product, request, i);

                product.Variants.Add(variant);

                variants.Add(variant);
            }

            return variants;
        }
        private async Task CreateVariantAttributesAsync(IEnumerable<ProductVariant> variants, ICollection<ProductVariantRequest> requests, DateTime nowUtc,
        CancellationToken cancellationToken = default)
        {
            var variantList = variants.ToList();
            var requestList = requests.ToList();

            if (variantList.Count == 0)
            {
                return;
            }

            if (variantList.Count != requestList.Count)
            {
                throw new InvalidOperationException("Số lượng variant không khớp với số lượng request.");
            }

            for (var i = 0; i < variantList.Count; i++)
            {
                await AddVariantAttributesAsync(variantList[i], requestList[i].Options, nowUtc, cancellationToken);
            }
        }
        private async Task CreateVariantImagesAsync(IEnumerable<ProductVariant> variants, IEnumerable<ProductVariantImageRequest>? variantImages,
        CancellationToken cancellationToken = default)
        {
            if (variantImages == null)
                return;

            var variantList = variants.ToList();

            if (variantList.Count == 0)
                return;

            foreach (var imageRequest in variantImages)
            {
                var key = imageRequest.Key?.Trim();
                var file = imageRequest.File;

                if (string.IsNullOrWhiteSpace(key) || file == null || file.Length == 0)
                    continue;

                var parts = key.Split(':', 2, StringSplitOptions.TrimEntries);

                if (parts.Length != 2)
                    continue;

                var attributeName = parts[0];
                var attributeValueName = parts[1];

                if (string.IsNullOrWhiteSpace(attributeName) || string.IsNullOrWhiteSpace(attributeValueName))
                    continue;

                var matchingVariants = variantList.Where(variant =>
                        variant.VariantAttributes.Any(va => string.Equals(va.AttributeValue.Attribute.Code,
                                attributeName, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(va.AttributeValue.Value, attributeValueName, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                if (matchingVariants.Count == 0)
                    continue;

                var attributeValue = matchingVariants.SelectMany(x => x.VariantAttributes).Select(x => x.AttributeValue)
                    .FirstOrDefault(x => string.Equals(x.Attribute.Code, attributeName, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(x.Value, attributeValueName, StringComparison.OrdinalIgnoreCase));

                if (attributeValue == null)
                    continue;

                var mediaFile = await SaveMediaFileAsync(file, cancellationToken);

                foreach (var variant in matchingVariants)
                {
                    variant.VariantMedias.Add(
                        new ProductVariantMedia
                        {
                            ProductVariant = variant,
                            AttributeValue = attributeValue,
                            MediaFile = mediaFile,
                            DisplayOrder = 0
                        });
                }
            }
        }
        private async Task CreateProductTagsAsync(ProductEntity product, string? tags, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(tags))
                return;

            var tagValues = JsonSerializer.Deserialize<List<string>>(tags) ?? [];
            var tagNames = tagValues.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (tagNames.Count == 0)
                return;

            var tagRequests = tagNames.Select(name => new
            {
                Name = name,
                Slug = SlugHelper.Generate(name)
            })
                .Where(x => !string.IsNullOrWhiteSpace(x.Slug)).GroupBy(x => x.Slug, StringComparer.OrdinalIgnoreCase).
                Select(x => x.First()).ToList();

            if (tagRequests.Count == 0)
                return;

            var slugs = tagRequests.Select(x => x.Slug).ToList();

            var existingTags = await _dbContext.ProductTags.Where(x => slugs.Contains(x.Slug)).ToListAsync(cancellationToken);
            var tagBySlug = existingTags.ToDictionary(x => x.Slug, StringComparer.OrdinalIgnoreCase);
            var newTags = new List<ProductTag>();
            foreach (var request in tagRequests)
            {
                if (tagBySlug.ContainsKey(request.Slug))
                    continue;

                var tag = new ProductTag
                {
                    Name = request.Name,
                    Slug = request.Slug,
                    IsActive = true,
                    NoIndex = true,
                    CreatedAt = DateTime.UtcNow
                };

                newTags.Add(tag);
                tagBySlug[request.Slug] = tag;
            }
            if (newTags.Count > 0)
                await _dbContext.ProductTags.AddRangeAsync(newTags, cancellationToken);

            var mappings = tagRequests.Select(request => tagBySlug[request.Slug]).
                Select(tag => new ProductTagMapping { ProductId = product.Id, Tag = tag }).ToList();

            if (mappings.Count == 0)
                return;

            await _dbContext.ProductTagMappings.AddRangeAsync(mappings, cancellationToken);
        }
        private async Task CreateInventoryForVariantsAsync(IEnumerable<InitialInventoryItem> items, int referenceId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            foreach (var item in items)
            {
                var stock = new InventoryStock
                {
                    WarehouseId = WarehouseConstants.MainWarehouseId,
                    ProductVariantId = item.ProductVariantId,
                    AvailableQuantity = item.Quantity,
                    ReservedQuantity = 0,
                    MinStock = 0,
                    UpdatedAt = now
                };

                var transaction = new InventoryTransaction
                {
                    WarehouseId = WarehouseConstants.MainWarehouseId,
                    ProductVariantId = item.ProductVariantId,
                    Type = InventoryTransactionType.Import,
                    Quantity = item.Quantity,
                    ReferenceId = referenceId,
                    Note = "",
                    CreatedAt = now
                };

                await _dbContext.InventoryStocks.AddAsync(stock, cancellationToken);
                await _dbContext.InventoryTransactions.AddAsync(transaction, cancellationToken);
            }
        }
        private static string BuildVariantName(Dictionary<string, string> options)
        {
            return string.Join(" - ", options.Values);
        }
        #endregion Create product 

        #region Update product
        public async Task<ServiceResult<int>> UpdateAsync(ProductRequest request, CancellationToken cancellationToken = default)
        {
            var warehouseId = WarehouseConstants.MainWarehouseId;

            if (request.Id <= 0)
            {
                return ServiceResult<int>.Fail("Sản phẩm không hợp lệ.");
            }

            var product = await _dbContext.Products
                .Include(x => x.ProductMedias).ThenInclude(x => x.MediaFile)
                .Include(x => x.Variants).ThenInclude(x => x.VariantAttributes).ThenInclude(x => x.AttributeValue).ThenInclude(x => x.Attribute)
                .Include(x => x.Variants).ThenInclude(x => x.InventoryStocks).Include(x => x.Variants).ThenInclude(x => x.InventoryTransactions)
                .FirstOrDefaultAsync(
                    x => x.Id == request.Id,
                    cancellationToken);

            if (product == null)
            {
                return ServiceResult<int>.Fail("Không tìm thấy sản phẩm.");
            }

            var validationResult = await ValidateUpdateProductAsync(product, request, cancellationToken);

            if (!validationResult.Succeeded)
            {
                return validationResult;
            }

            var options = DeserializeOptions(request.Options);

            if (options == null)
            {
                return ServiceResult<int>.Fail("Dữ liệu option không hợp lệ.");
            }

            var variants = DeserializeVariants(request.Variants);

            if (variants == null)
            {
                return ServiceResult<int>.Fail("Dữ liệu variant không hợp lệ.");
            }
            //Xóa file vật lý nên cần lưu file để xóa sau khi transaction commit thành công
            var filesToDelete = new List<MediaFile>();
            var nowUtc = DateTime.UtcNow;
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                UpdateBasicProduct(product, request, nowUtc);
                await UpdateProductCollectionsAsync(product.Id, request.SelectedCollectionIds);

                await UpdateProductImagesAsync(product, request.ProductImages, cancellationToken);

                await UpdateTagsAsync(product, request.Tags, nowUtc, cancellationToken);

                await UpdateVariantsAsync(product, options, variants, request.DefaultVariant, nowUtc, cancellationToken);

                await UpdateInventoryAsync(product, request.Stock, request.DefaultVariant, variants, cancellationToken);

                await UpdateVariantImagesAsync(product, request.VariantImages, filesToDelete, cancellationToken);

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductUpdated, "Product", product.Id.ToString(),
                    $"Cập nhật sản phẩm '{product.Name}'");
                foreach (var mediaFile in filesToDelete)
                {
                    try
                    {
                        await _mediaService.DeleteAsync(mediaFile, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Cập nhật sản phẩm thành công nhưng xóa file media thất bại. ProductId: {ProductId}, MediaFileId: {MediaFileId}",
                            product.Id, mediaFile.Id);

                        return ServiceResult<int>.Fail(
                            "Cập nhật sản phẩm thành công. Hình ảnh sản phẩm cũ xóa thất bại.");
                    }
                }
                return ServiceResult<int>.Success(product.Id, "Cập nhật sản phẩm thành công.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Lỗi khi cập nhật sản phẩm. ProductId: {ProductId}, SKU: {Sku}", product.Id, product.Sku);
                return ServiceResult<int>.Fail(ex.Message);
            }
        }


        public async Task<ServiceResult<ProductResponse>> GetUpdateProductAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            // =========================================================
            // LOAD PRODUCT
            // =========================================================

            var product = await _dbContext.Products.AsNoTracking().AsSplitQuery()
                    .Include(x => x.ProductMedias).ThenInclude(x => x.MediaFile)
                    .Include(x => x.ProductTagMappings).ThenInclude(x => x.Tag)

                .Include(x => x.Variants.Where(v => v.IsDefault || v.IsActive))
                    .ThenInclude(x => x.VariantAttributes)
                        .ThenInclude(x => x.AttributeValue)
                            .ThenInclude(x => x.Attribute)

                .Include(x => x.Variants.Where(v => v.IsDefault || v.IsActive))
                    .ThenInclude(x => x.VariantMedias)
                        .ThenInclude(x => x.MediaFile)

                .Include(x => x.Variants.Where(v => v.IsDefault || v.IsActive))
                    .ThenInclude(x => x.VariantMedias)
                        .ThenInclude(x => x.AttributeValue)
                            .ThenInclude(x => x.Attribute)

                .Include(x => x.Variants.Where(v => v.IsDefault || v.IsActive))
                    .ThenInclude(x => x.InventoryStocks)

                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (product == null)
            {
                return ServiceResult<ProductResponse>.Fail(
                    $"Không tìm thấy sản phẩm có Id = {id}.");
            }

            // =========================================================
            // SEPARATE DEFAULT / REAL VARIANTS
            // =========================================================

            var defaultVariant = product.Variants
                .FirstOrDefault(x => x.IsDefault);

            var realVariants = product.Variants
                .Where(x => !x.IsDefault && x.IsActive)
                .OrderBy(x => x.DisplayOrder)
                .ToList();

            var warehouseId = WarehouseConstants.MainWarehouseId;

            // =========================================================
            // PRODUCT RESPONSE
            // =========================================================

            var response = new ProductResponse
            {
                Id = product.Id,
                SKU = product.Sku,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description,

                CategoryId = product.CategoryId,
                BrandId = product.BrandId,

                IsFeatured = product.IsFeatured,
                IsActive = product.Status == ProductStatus.Active,

                Status = product.Status,

                MetaTitle = product.MetaTitle,
                MetaDescription = product.MetaDescription,
                MetaKeywords = product.MetaKeywords,
                CanonicalUrl = product.CanonicalUrl,
                NoIndex = product.NoIndex,

                Tags = product.ProductTagMappings
                    .Where(x => x.Tag != null)
                    .Select(x => x.Tag.Name)
                    .ToList()
            };

            // =========================================================
            // DEFAULT VARIANT
            // =========================================================

            if (defaultVariant != null)
            {
                response.DefaultVariant = new ProductVariantResponse
                {
                    Id = defaultVariant.Id,
                    Sku = defaultVariant.Sku,

                    Price = defaultVariant.Price,
                    CompareAtPrice = defaultVariant.CompareAtPrice,
                    Weight = defaultVariant.Weight,

                    Stock = defaultVariant.InventoryStocks
                        .FirstOrDefault(x => x.WarehouseId == warehouseId)
                        ?.AvailableQuantity ?? 0,

                    IsDefault = true,
                    IsActive = defaultVariant.IsActive
                };
            }

            // =========================================================
            // PRODUCT IMAGES
            // =========================================================

            response.ProductImages = product.ProductMedias
                .OrderBy(x => x.DisplayOrder)
                .Select(x => new ProductImageResponse
                {
                    Id = x.Id,
                    Url = BuildMediaUrl(x.MediaFile),
                    DisplayOrder = x.DisplayOrder,
                    IsPrimary = x.IsPrimary
                })
                .ToList();

            // =========================================================
            // COLLECTIONS
            // =========================================================

            response.SelectedCollectionIds = await _dbContext.ProductCollections
                .AsNoTracking()
                .Where(x => x.ProductId == product.Id)
                .Select(x => x.CollectionId)
                .ToListAsync(cancellationToken);

            // =========================================================
            // OPTIONS - REAL VARIANTS ONLY
            // =========================================================

            response.Options = realVariants
                .SelectMany(x => x.VariantAttributes)
                .Where(x =>
                    x.AttributeValue != null &&
                    x.AttributeValue.Attribute != null)
                .GroupBy(x => new
                {
                    AttributeId = x.AttributeValue.AttributeId,
                    Code = x.AttributeValue.Attribute.Code,
                    Name = x.AttributeValue.Attribute.Name
                })
                .Select(group => new ProductOptionResponse
                {
                    Name = group.Key.Code ?? group.Key.Name,

                    Values = group
                        .Select(x => x.AttributeValue.Value)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList()
                })
                .ToList();

            // =========================================================
            // REAL VARIANTS
            // =========================================================

            response.Variants = realVariants
                .Select(variant => new ProductVariantResponse
                {
                    Id = variant.Id,
                    Sku = variant.Sku,

                    Price = variant.Price,
                    CompareAtPrice = variant.CompareAtPrice,
                    Weight = variant.Weight,

                    Stock = variant.InventoryStocks
                        .FirstOrDefault(x => x.WarehouseId == warehouseId)
                        ?.AvailableQuantity ?? 0,

                    IsDefault = false,
                    IsActive = variant.IsActive,

                    Options = variant.VariantAttributes
                        .Where(x =>
                            x.AttributeValue != null &&
                            x.AttributeValue.Attribute != null)
                        .GroupBy(x => x.AttributeValue.Attribute.Code)
                        .ToDictionary(
                            group => group.Key,
                            group => group.First().AttributeValue.Value,
                            StringComparer.OrdinalIgnoreCase)
                })
                .ToList();

            // =========================================================
            // VARIANT IMAGES - REAL VARIANTS ONLY
            // =========================================================

            response.VariantImages = realVariants
                .SelectMany(x => x.VariantMedias)
                .Where(x =>
                    x.MediaFile != null &&
                    x.AttributeValue != null &&
                    x.AttributeValue.Attribute != null)
                .Select(x => new ProductVariantImageResponse
                {
                    Key = $"{x.AttributeValue.Attribute.Code}:{x.AttributeValue.Value}",
                    Id = x.Id,
                    Url = BuildMediaUrl(x.MediaFile)
                })
                .ToList();

            // =========================================================
            // SUCCESS
            // =========================================================

            return ServiceResult<ProductResponse>.Success(response);
        }

        private string BuildMediaUrl(MediaFile mediaFile)
        {
            return "/" + mediaFile.StoragePath.Replace("\\", "/");
        }

        private static List<ProductOptionRequest> DeserializeOptions(string? optionsJson)
        {
            if (string.IsNullOrWhiteSpace(optionsJson))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<List<ProductOptionRequest>>(optionsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                ) ?? [];
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("Dữ liệu options không hợp lệ.", ex);
            }
        }
        private static List<ProductVariantRequest> DeserializeVariants(string? variantsJson)
        {
            if (string.IsNullOrWhiteSpace(variantsJson))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<List<ProductVariantRequest>>(variantsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                ) ?? [];
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("Dữ liệu variant không hợp lệ.", ex);
            }
        }
        private static void UpdateBasicProduct(ProductEntity product, ProductRequest request, DateTime nowUtc)
        {
            var status = request.Action switch
            {
                "publish" => ProductStatus.Active,
                "draft" => ProductStatus.Draft,
                _ => ProductStatus.Draft
            };

            product.Sku = request.Sku.Trim();
            product.Name = request.Name.Trim();
            product.Slug = request.Slug.Trim();

            product.CategoryId = request.CategoryId;
            product.BrandId = request.BrandId;

            product.IsFeatured = request.IsFeatured;

            product.Status = status;
            product.Description = request.Description;

            product.MetaTitle = request.MetaTitle;
            product.MetaDescription = request.MetaDescription;
            product.MetaKeywords = request.MetaKeywords;
            product.CanonicalUrl = request.CanonicalUrl;
            product.NoIndex = request.NoIndex;

            product.UpdatedAt = nowUtc;
        }
        private async Task UpdateProductCollectionsAsync(
     int productId,
     IEnumerable<int>? collectionIds)
        {
            var selectedIds = collectionIds?
                .Where(id => id > 0)
                .Distinct()
                .ToHashSet() ?? [];

            var existingLinks = await _dbContext.ProductCollections
                .Where(x => x.ProductId == productId)
                .ToListAsync();

            var existingIds = existingLinks
                .Select(x => x.CollectionId)
                .ToHashSet();

            // Xóa những Collection không còn được chọn
            var removedLinks = existingLinks
                .Where(x => !selectedIds.Contains(x.CollectionId))
                .ToList();

            _dbContext.ProductCollections.RemoveRange(removedLinks);

            // Chỉ thêm những Collection chưa có liên kết
            var newLinks = selectedIds
                .Except(existingIds)
                .Select(collectionId => new ProductCollection
                {
                    ProductId = productId,
                    CollectionId = collectionId
                })
                .ToList();

            await _dbContext.ProductCollections.AddRangeAsync(newLinks);
        }
        private async Task UpdateProductImagesAsync(ProductEntity product, List<ProductImageRequest> requests, CancellationToken cancellationToken)
        {
            // =========================================================
            // EXISTING IMAGES
            // =========================================================

            var existingImages = product.ProductMedias.ToList();

            // =========================================================
            // VALIDATE PRIMARY
            // =========================================================

            var primaryCount = requests.Count(x => x.IsPrimary);

            if (primaryCount > 1)
            {
                throw new InvalidOperationException("Sản phẩm chỉ được có một ảnh chính.");
            }

            // =========================================================
            // REQUEST IDS
            // =========================================================

            var requestIds = requests.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();

            // =========================================================
            // DELETE REMOVED IMAGES
            // =========================================================

            foreach (var existingImage in existingImages)
            {
                if (requestIds.Contains(existingImage.Id))
                {
                    continue;
                }

                var mediaFile = existingImage.MediaFile;

                product.ProductMedias.Remove(existingImage);

                _dbContext.ProductMedias.Remove(existingImage);

                if (mediaFile != null)
                {
                    await _mediaService.DeleteAsync(mediaFile, cancellationToken);
                }
            }

            // =========================================================
            // UPDATE / CREATE
            // =========================================================

            foreach (var request in requests)
            {
                // =====================================================
                // EXISTING IMAGE
                // =====================================================

                if (request.Id.HasValue)
                {
                    var existingImage = existingImages.FirstOrDefault(x => x.Id == request.Id.Value);

                    if (existingImage == null)
                    {
                        throw new InvalidOperationException($"ProductMedia {request.Id.Value} không thuộc sản phẩm.");
                    }

                    existingImage.DisplayOrder = request.DisplayOrder;
                    existingImage.IsPrimary = request.IsPrimary;

                    // -------------------------------------------------
                    // REPLACE FILE
                    // -------------------------------------------------

                    if (request.File != null)
                    {
                        var oldMedia = existingImage.MediaFile;

                        var newMedia = await _mediaService.UploadAsync(request.File, "Product", cancellationToken);

                        existingImage.MediaFile = newMedia;
                        existingImage.MediaFileId = newMedia.Id;

                        if (oldMedia != null)
                        {
                            await _mediaService.DeleteAsync(oldMedia, cancellationToken);
                        }
                    }

                    continue;
                }

                // =====================================================
                // NEW IMAGE
                // =====================================================

                if (request.File == null)
                {
                    continue;
                }

                var media = await _mediaService.UploadAsync(request.File, "Product", cancellationToken);

                var productMedia = new ProductMedia
                {
                    ProductId = product.Id,
                    MediaFileId = media.Id,
                    MediaFile = media,
                    DisplayOrder = request.DisplayOrder,
                    IsPrimary = request.IsPrimary
                };

                product.ProductMedias.Add(productMedia);
            }

            // =========================================================
            // ENSURE ONLY ONE PRIMARY IMAGE
            // =========================================================

            var remainingImages = product.ProductMedias.ToList();

            var primaryImages = remainingImages.Where(x => x.IsPrimary).ToList();

            if (primaryImages.Count > 1)
            {
                throw new InvalidOperationException("Sản phẩm chỉ được có một ảnh chính.");
            }

            // =========================================================
            // FALLBACK PRIMARY
            // =========================================================

            if (remainingImages.Count > 0 && primaryImages.Count == 0)
            {
                var firstImage = remainingImages.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).First();

                firstImage.IsPrimary = true;
            }
        }

        private async Task UpdateTagsAsync(ProductEntity product, string? tags, DateTime nowUtc, CancellationToken cancellationToken)
        {
            var tagValues = string.IsNullOrWhiteSpace(tags) ? [] : JsonSerializer.Deserialize<List<string>>(tags) ?? [];

            var tagNames = tagValues.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            //LẤY TAG ĐANG GẮN VỚI PRODUCT
            var oldMappings = await _dbContext.ProductTagMappings.Where(x => x.ProductId == product.Id).ToListAsync(cancellationToken);

            var oldTagIds = oldMappings.Select(x => x.TagId).ToHashSet();

            //KHÔNG CÓ TAG MỚI
            if (tagNames.Count == 0)
            {
                if (oldMappings.Count > 0)
                {
                    _dbContext.ProductTagMappings.RemoveRange(oldMappings);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                return;
            }

            //LẤY PRODUCT TAG ĐÃ TỒN TẠI
            var existingTags = await _dbContext.ProductTags.Where(x => tagNames.Contains(x.Name)).ToListAsync(cancellationToken);

            var tagsByName = existingTags.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

            //TẠO PRODUCT TAG MỚI NẾU CHƯA CÓ
            foreach (var tagName in tagNames)
            {
                if (tagsByName.ContainsKey(tagName))
                    continue;

                var tag = new ProductTag
                {
                    Name = tagName,
                    Slug = await GenerateUniqueSlugCategoryAsync(tagName),
                    CreatedAt = nowUtc
                };

                await _dbContext.ProductTags.AddAsync(tag, cancellationToken);

                tagsByName[tagName] = tag;
            }

            //SAVE TAG MỚI ĐỂ CÓ TagId
            var hasNewTags = tagsByName.Values.Any(x => x.Id == 0);

            if (hasNewTags)
                await _dbContext.SaveChangesAsync(cancellationToken);

            //TAG ID MỚI
            var newTagIds = tagsByName.Values.Select(x => x.Id).ToHashSet();

            //XÓA MAPPING CŨ KHÔNG CÒN ĐƯỢC CHỌN
            var mappingsToRemove = oldMappings.Where(x => !newTagIds.Contains(x.TagId)).ToList();

            if (mappingsToRemove.Count > 0)
            {
                _dbContext.ProductTagMappings.RemoveRange(mappingsToRemove);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // CẬP NHẬT DISPLAY ORDER CHO MAPPING ĐÃ TỒN TẠI
            var currentMappings = oldMappings.Where(x => newTagIds.Contains(x.TagId)).ToList();
            foreach (var mapping in currentMappings)
            {
                var tag = tagsByName.Values.FirstOrDefault(x => x.Id == mapping.TagId);

                if (tag == null)
                    continue;

                var displayOrder = tagNames.FindIndex(x => string.Equals(x, tag.Name, StringComparison.OrdinalIgnoreCase));
                if (displayOrder >= 0)
                    mapping.DisplayOrder = displayOrder;
            }
            //THÊM MAPPING MỚI CHƯA TỒN TẠI
            var mappingsToAdd = tagNames.Select((tagName, index) =>
                {
                    var tag = tagsByName[tagName];
                    return new
                    {
                        TagId = tag.Id,
                        DisplayOrder = index
                    };
                }).Where(x => !oldTagIds.Contains(x.TagId))
                .Select(x => new ProductTagMapping
                {
                    ProductId = product.Id,
                    TagId = x.TagId,
                    DisplayOrder = x.DisplayOrder
                }).ToList();

            if (mappingsToAdd.Count > 0)
            {
                await _dbContext.ProductTagMappings.AddRangeAsync(mappingsToAdd, cancellationToken);
            }
        }

        private async Task UpdateVariantsAsync(ProductEntity product, List<ProductOptionRequest> options, List<ProductVariantRequest> requests,
            ProductVariantRequest? defaultVariantRequest, DateTime nowUtc, CancellationToken cancellationToken)
        {
            var hasRealVariants = requests.Count > 0;

            // =========================================================
            // VALIDATE
            // =========================================================

            ValidateVariantRequests(requests);

            await ValidateVariantSkusAsync(
                product.Id,
                requests,
                cancellationToken);

            var defaultVariant = product.Variants
                .FirstOrDefault(x => x.IsDefault);

            // Lấy tất cả variant thực, kể cả variant đã inactive.
            var existingVariants = product.Variants
                .Where(x => !x.IsDefault)
                .ToList();

            // =========================================================
            // NO VARIANT
            // =========================================================

            if (!hasRealVariants)
            {
                if (defaultVariant == null)
                {
                    throw new InvalidOperationException(
                        "Không tìm thấy variant mặc định của sản phẩm.");
                }

                if (defaultVariantRequest == null)
                {
                    throw new InvalidOperationException(
                        "Thông tin variant mặc định không hợp lệ.");
                }

                // SKU, Price, Weight được quản lý tại ProductVariant.
                defaultVariant.Name = product.Name;
                defaultVariant.Sku = defaultVariantRequest.Sku;
                defaultVariant.Price = defaultVariantRequest.Price;
                defaultVariant.Weight = defaultVariantRequest.Weight;

                defaultVariant.IsActive = true;
                defaultVariant.IsDefault = true;
                defaultVariant.DisplayOrder = 0;

                defaultVariant.UpdatedAt = nowUtc;
                // Ngừng sử dụng tất cả variant thực.
                foreach (var variant in existingVariants)
                {
                    variant.IsActive = false;
                    variant.IsDefault = false;
                }

                return;
            }

            // =========================================================
            // PRODUCT HAS REAL VARIANTS
            // =========================================================

            // Variant mặc định chỉ còn vai trò kỹ thuật.
            if (defaultVariant != null)
            {
                defaultVariant.IsActive = false;
                defaultVariant.IsDefault = true;
            }

            // =========================================================
            // REQUEST VARIANT IDS
            // =========================================================

            var requestIds = requests
                .Where(x => x.Id.HasValue)
                .Select(x => x.Id!.Value)
                .ToHashSet();

            // =========================================================
            // DETERMINE MAIN OPTION
            // =========================================================

            var mainOption = options.FirstOrDefault();

            if (mainOption == null || string.IsNullOrWhiteSpace(mainOption.Name))
            {
                throw new InvalidOperationException(
                    "Không xác định được option chính của variant.");
            }

            var mainOptionName = mainOption.Name.Trim();

            // =========================================================
            // REQUESTED MAIN VALUES
            // =========================================================

            var requestedMainValues = requests
                .Select(x => GetOptionValue(x.Options, mainOptionName))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // =========================================================
            // UPDATE / CREATE VARIANTS
            // =========================================================

            for (var i = 0; i < requests.Count; i++)
            {
                var request = requests[i];

                if (request.Id.HasValue)
                {
                    await UpdateExistingVariantAsync(
                        product,
                        request,
                        i, nowUtc,
                        cancellationToken);
                }
                else
                {
                    await CreateNewVariantAsync(
                        product,
                        request,
                        i, nowUtc,
                        cancellationToken);
                }
            }

            // =========================================================
            // DEACTIVATE VARIANTS NO LONGER EXIST
            // =========================================================

            foreach (var variant in existingVariants)
            {
                // Variant vẫn còn trong request.
                if (requestIds.Contains(variant.Id))
                {
                    continue;
                }

                var mainValue = GetMainVariantValue(
                    variant,
                    mainOptionName);

                if (string.IsNullOrWhiteSpace(mainValue))
                {
                    variant.IsActive = false;
                    variant.IsDefault = false;
                    continue;
                }

                if (!requestedMainValues.Contains(mainValue))
                {
                    await DeactivateVariantGroupAsync(
                        product,
                        mainOptionName,
                        mainValue,
                        cancellationToken);
                }
                else
                {
                    variant.IsActive = false;
                    variant.IsDefault = false;
                }
            }
        }
        private async Task UpdateInventoryAsync(ProductEntity product, int? productStock, ProductVariantRequest defaultVariantRequest, List<ProductVariantRequest> variants, CancellationToken cancellationToken)
        {
            var warehouseId = WarehouseConstants.MainWarehouseId;
            var now = DateTime.UtcNow;

            // Sản phẩm không có variants phân loại
            if (variants.Count == 0)
            {
                var defaultVariant = product.Variants
                    .FirstOrDefault(x => x.IsActive && x.IsDefault);

                if (defaultVariant == null)
                {
                    throw new InvalidOperationException(
                        $"Product {product.Id} không có default variant.");
                }

                if (defaultVariantRequest == null)
                {
                    throw new InvalidOperationException(
                        "Thông tin default variant không hợp lệ.");
                }

                // Đảm bảo request đang cập nhật đúng variant mặc định
                if (defaultVariantRequest.Id.HasValue &&
                    defaultVariantRequest.Id.Value != defaultVariant.Id)
                {
                    throw new InvalidOperationException(
                        "Default variant không hợp lệ.");
                }

                var stock = defaultVariant.InventoryStocks
                    .FirstOrDefault(x => x.WarehouseId == warehouseId);

                var quantity = defaultVariantRequest.Stock;
                var oldStock = stock?.AvailableQuantity ?? 0;
                var delta = quantity - oldStock;

                if (stock == null)
                {
                    stock = new InventoryStock
                    {
                        WarehouseId = warehouseId,
                        ProductVariantId = defaultVariant.Id,
                        AvailableQuantity = quantity,
                        ReservedQuantity = 0,
                        MinStock = 0,
                        CreateAt = now,
                        UpdatedAt = now
                    };

                    await _dbContext.InventoryStocks.AddAsync(
                        stock, cancellationToken);
                }
                else
                {
                    stock.AvailableQuantity = quantity;
                    stock.UpdatedAt = now;
                }

                if (delta != 0)
                {
                    await _dbContext.InventoryTransactions.AddAsync(
                        new InventoryTransaction
                        {
                            WarehouseId = warehouseId,
                            ProductVariantId = defaultVariant.Id,
                            Type = InventoryTransactionType.Adjustment,
                            ReferenceId = product.Id,
                            Note = "Cập nhật sản phẩm",
                            CreatedAt = now
                        },
                        cancellationToken);
                }

                return;
            }

            // Sản phẩm có variants phân loại
            var variantIds = product.Variants
                .Where(x => x.IsActive)
                .Select(x => x.Id)
                .ToList();

            var stocks = await _dbContext.InventoryStocks
                .Where(x =>
                    x.WarehouseId == warehouseId &&
                    variantIds.Contains(x.ProductVariantId))
                .ToListAsync(cancellationToken);

            foreach (var variantRequest in variants)
            {
                var variant = variantRequest.Id.HasValue
                    ? product.Variants.FirstOrDefault(
                        x => x.Id == variantRequest.Id.Value)
                    : product.Variants.FirstOrDefault(
                        x => string.Equals(
                            x.Sku,
                            variantRequest.Sku?.Trim(),
                            StringComparison.OrdinalIgnoreCase));

                if (variant == null)
                {
                    continue;
                }

                var stock = stocks.FirstOrDefault(
                    x => x.ProductVariantId == variant.Id);

                var quantity = variantRequest.Stock;
                var oldStock = stock?.AvailableQuantity ?? 0;
                var delta = quantity - oldStock;

                if (stock == null)
                {
                    stock = new InventoryStock
                    {
                        WarehouseId = warehouseId,
                        ProductVariantId = variant.Id,
                        AvailableQuantity = quantity,
                        ReservedQuantity = 0,
                        MinStock = 0,
                        CreateAt = now,
                        UpdatedAt = now
                    };

                    await _dbContext.InventoryStocks.AddAsync(
                        stock, cancellationToken);
                }
                else
                {
                    stock.AvailableQuantity = quantity;
                    stock.UpdatedAt = now;
                }

                if (delta != 0)
                {
                    await _dbContext.InventoryTransactions.AddAsync(
                        new InventoryTransaction
                        {
                            WarehouseId = warehouseId,
                            ProductVariantId = variant.Id,
                            Type = InventoryTransactionType.Adjustment,
                            ReferenceId = product.Id,
                            Note = "Cập nhật sản phẩm",
                            CreatedAt = now
                        },
                        cancellationToken);
                }
            }
        }

        private static string? GetOptionValue(Dictionary<string, string>? options, string optionName)
        {
            if (options == null || options.Count == 0 || string.IsNullOrWhiteSpace(optionName))
                return null;

            var option = options.FirstOrDefault(x =>
                string.Equals(x.Key?.Trim(), optionName.Trim(), StringComparison.OrdinalIgnoreCase));

            return string.IsNullOrWhiteSpace(option.Key) ? null : option.Value?.Trim();
        }
        private static string? GetMainVariantValue(ProductVariant variant, string mainOptionName)
        {
            if (variant.VariantAttributes == null || variant.VariantAttributes.Count == 0 || string.IsNullOrWhiteSpace(mainOptionName))
                return null;

            mainOptionName = mainOptionName.Trim();

            var attributeValue = variant.VariantAttributes.Select(x => x.AttributeValue)
                .FirstOrDefault(x => x.Attribute != null &&
                    (
                        string.Equals(x.Attribute.Code, mainOptionName, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(x.Attribute.Name, mainOptionName, StringComparison.OrdinalIgnoreCase)
                    ));

            return attributeValue?.Value?.Trim();
        }
        private async Task DeactivateVariantGroupAsync(ProductEntity product, string mainOptionName, string mainValue,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(mainOptionName) || string.IsNullOrWhiteSpace(mainValue))
                return;

            mainOptionName = mainOptionName.Trim();
            mainValue = mainValue.Trim();

            var attribute = await _dbContext.Attributes
                .FirstOrDefaultAsync(x => x.Code == mainOptionName || x.Name == mainOptionName, cancellationToken);

            if (attribute == null)
                throw new InvalidOperationException($"Không tìm thấy Attribute '{mainOptionName}'.");

            var attributeValue = await _dbContext.AttributeValues
                    .FirstOrDefaultAsync(x => x.AttributeId == attribute.Id && x.Value == mainValue, cancellationToken);

            if (attributeValue == null)
                throw new InvalidOperationException($"Không tìm thấy AttributeValue '{mainValue}'.");

            //FIND VARIANTS IN GROUP
            var groupVariants = product.Variants.Where(x => !x.IsDefault && x.VariantAttributes
                .Any(va => va.AttributeValueId == attributeValue.Id)).ToList();

            if (groupVariants.Count == 0)
                return;

            //DEACTIVATE
            foreach (var variant in groupVariants)
            {
                variant.IsActive = false;
                variant.IsDefault = false;
            }
        }
        private static void ValidateVariantRequests(List<ProductVariantRequest> requests)
        {
            if (requests == null || requests.Count == 0)
                return;

            //CHECK VALIDATE EACH VARIANT
            foreach (var request in requests)
            {
                if (request == null)
                    throw new InvalidOperationException("Dữ liệu variant không hợp lệ.");

                if (string.IsNullOrWhiteSpace(request.Sku))
                    throw new InvalidOperationException("SKU variant không được để trống.");

                if (request.Price < 0)
                    throw new InvalidOperationException($"Giá của variant '{request.Sku}' không hợp lệ.");

                if (request.Stock < 0)
                    throw new InvalidOperationException($"Tồn kho của variant '{request.Sku}' không hợp lệ.");

                if (request.Options == null || request.Options.Count == 0)
                    throw new InvalidOperationException($"Variant '{request.Sku}' phải có option.");

                foreach (var option in request.Options)
                {
                    if (string.IsNullOrWhiteSpace(option.Key))
                        throw new InvalidOperationException($"Variant '{request.Sku}' có tên option không hợp lệ.");

                    if (string.IsNullOrWhiteSpace(option.Value))
                        throw new InvalidOperationException($"Variant '{request.Sku}' có giá trị option không hợp lệ.");
                }
            }
            //CHECK DUPLICATE SKU
            var duplicateSku = requests.Where(x => !string.IsNullOrWhiteSpace(x.Sku)).GroupBy(x => x.Sku.Trim(), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(x => x.Count() > 1);

            if (duplicateSku != null)
                throw new InvalidOperationException($"SKU variant '{duplicateSku.Key}' bị trùng.");

            var duplicateIds = requests.Where(x => x.Id.HasValue).GroupBy(x => x.Id!.Value).FirstOrDefault(x => x.Count() > 1);

            if (duplicateIds != null)
                throw new InvalidOperationException($"Variant ID '{duplicateIds.Key}' bị trùng.");
        }
        private async Task<ProductVariant> CreateNewVariantAsync(ProductEntity product, ProductVariantRequest request, int displayOrder, DateTime nowUtc,
        CancellationToken cancellationToken = default)
        {
            var sku = request.Sku?.Trim();

            if (string.IsNullOrWhiteSpace(sku))
                throw new InvalidOperationException("SKU variant không được để trống.");

            // Tìm variant cũ đã inactive
            var existingVariant = product.Variants.FirstOrDefault(x => !x.IsActive && !x.IsDefault &&
                string.Equals(x.Sku, sku, StringComparison.OrdinalIgnoreCase));

            if (existingVariant != null)
            {
                // Reactivate variant cũ
                existingVariant.IsActive = true;
                existingVariant.IsDefault = false;
                existingVariant.Name = BuildVariantName(request.Options);
                existingVariant.Price = request.Price;
                existingVariant.Weight = request.Weight;
                existingVariant.DisplayOrder = displayOrder;
                existingVariant.UpdatedAt = nowUtc;
                await UpdateVariantAttributesAsync(existingVariant, request.Options, nowUtc, cancellationToken);

                return existingVariant;
            }

            var variant = BuildVariant(product, request, displayOrder);
            product.Variants.Add(variant);

            await AddVariantAttributesAsync(variant, request.Options, nowUtc, cancellationToken);

            return variant;
        }

        private async Task UpdateVariantAttributesAsync(ProductVariant variant, Dictionary<string, string>? options, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            var existingAttributes = variant.VariantAttributes.ToList();

            if (existingAttributes.Count > 0)
                _dbContext.VariantAttributes.RemoveRange(existingAttributes);

            await AddVariantAttributesAsync(variant, options, nowUtc, cancellationToken);
        }

        private async Task UpdateExistingVariantAsync(
    ProductEntity product,
    ProductVariantRequest request,
    int displayOrder, DateTime nowUtc,
    CancellationToken cancellationToken = default)
        {
            if (!request.Id.HasValue)
                throw new InvalidOperationException("Variant ID không hợp lệ.");

            var variant = product.Variants
                .FirstOrDefault(x => x.Id == request.Id.Value);

            if (variant == null)
            {
                throw new InvalidOperationException(
                    $"Variant ID {request.Id.Value} không thuộc sản phẩm.");
            }

            variant.Name = BuildVariantName(request.Options);
            variant.Sku = request.Sku.Trim().ToUpperInvariant();
            variant.Price = request.Price;
            variant.Weight = request.Weight;
            variant.DisplayOrder = displayOrder;

            variant.IsDefault = false;
            variant.IsActive = true;

            // Nếu entity có UpdatedAt
            variant.UpdatedAt = nowUtc;

            await UpdateVariantAttributesAsync(
                variant,
                request.Options, nowUtc,
                cancellationToken);
        }

        private async Task UpdateVariantImagesAsync(ProductEntity product, List<ProductVariantImageRequest> requests, List<MediaFile> filesToDelete,
        CancellationToken cancellationToken)
        {
            var existingImages = await GetExistingVariantImagesAsync(product, cancellationToken);
            var requestIds = requests.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();

            foreach (var image in existingImages)
            {
                if (requestIds.Contains(image.Id))
                    continue;

                await DeleteVariantImageAsync(image, filesToDelete, cancellationToken);
            }

            foreach (var request in requests)
            {
                if (request.Id.HasValue)
                {
                    var image = existingImages.FirstOrDefault(x => x.Id == request.Id.Value);

                    if (image == null)
                        throw new InvalidOperationException($"Variant image {request.Id} không hợp lệ.");

                    if (request.File != null)
                        await ReplaceVariantImageAsync(image, request.File, filesToDelete, cancellationToken);

                    continue;
                }

                // New VARIANT IMAGE
                if (request.File == null)
                    continue;

                await AddNewVariantImageAsync(product, request, cancellationToken);
            }
        }

        private async Task<List<ProductVariantMedia>> GetExistingVariantImagesAsync(ProductEntity product, CancellationToken cancellationToken)
        {
            return await _dbContext.ProductVariantMedias.Include(x => x.MediaFile).Include(x => x.AttributeValue)
                .Where(x => x.ProductVariant.ProductId == product.Id).ToListAsync(cancellationToken);
        }
        private async Task DeleteVariantImageAsync(ProductVariantMedia image, List<MediaFile> filesToDelete, CancellationToken cancellationToken)
        {
            if (image == null)
                return;

            var mediaFile = image.MediaFile;

            var isUsedElsewhere = mediaFile != null && await _dbContext.ProductVariantMedias.AnyAsync(
                        x => x.MediaFileId == mediaFile.Id && x.Id != image.Id, cancellationToken);

            _dbContext.ProductVariantMedias.Remove(image);

            if (mediaFile == null || isUsedElsewhere)
                return;

            _dbContext.MediaFiles.Remove(mediaFile);
            filesToDelete.Add(mediaFile);
        }
        private async Task AddNewVariantImageAsync(ProductEntity product, ProductVariantImageRequest request, CancellationToken cancellationToken)
        {
            if (request.File == null)
                return;

            var parts = request.Key.Split(':', 2, StringSplitOptions.TrimEntries);

            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                throw new InvalidOperationException($"Variant image key '{request.Key}' không hợp lệ.");

            var attributeName = parts[0];
            var valueName = parts[1];

            //FIND ATTRIBUTE
            var attribute = await _dbContext.Attributes
                .FirstOrDefaultAsync(x => x.Code == attributeName || x.Name == attributeName, cancellationToken);

            if (attribute == null)
                throw new InvalidOperationException($"Không tìm thấy Attribute '{attributeName}'.");

            //FIND ATTRIBUTE VALUE
            var attributeValue = product.Variants.Where(x => x.IsActive)
            .SelectMany(x => x.VariantAttributes).Select(x => x.AttributeValue)
            .FirstOrDefault(x => x.AttributeId == attribute.Id && string.Equals(x.Value, valueName, StringComparison.OrdinalIgnoreCase));

            if (attributeValue == null)
                throw new InvalidOperationException($"Không tìm thấy AttributeValue '{valueName}'.");

            //FIND ALL VARIANTS
            var variants = product.Variants
            .Where(x => x.IsActive && x.VariantAttributes.
            Any(va => va.AttributeValueId == attributeValue.Id)).ToList();

            if (variants.Count == 0)
                throw new InvalidOperationException($"Không tìm thấy variant chứa '{request.Key}'.");

            //SAVE MEDIA ONCE
            var mediaFile = await SaveMediaFileAsync(request.File, cancellationToken);

            //CREATE MAPPING FOR ALL VARIANTS
            foreach (var variant in variants)
            {
                var variantMedia = new ProductVariantMedia
                {
                    DisplayOrder = 0,

                    ProductVariant = variant,

                    AttributeValue = attributeValue,

                    MediaFile = mediaFile
                };

                variant.VariantMedias.Add(variantMedia);
            }
        }
        private async Task ReplaceVariantImageAsync(ProductVariantMedia image, IFormFile file, List<MediaFile> filesToDelete, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
                return;

            var oldMediaFile = image.MediaFile;

            var productVariant = image.ProductVariant;
            var attributeValue = image.AttributeValue;
            var displayOrder = image.DisplayOrder;

            var newMediaFile = await SaveMediaFileAsync(file, cancellationToken);

            //REMOVE OLD MAPPING
            _dbContext.ProductVariantMedias.Remove(image);

            // CREATE NEW MAPPING
            var newVariantMedia = new ProductVariantMedia
            {
                ProductVariant = productVariant,
                AttributeValue = attributeValue,
                MediaFile = newMediaFile,
                DisplayOrder = displayOrder
            };

            productVariant.VariantMedias.Add(newVariantMedia);

            //DELETE OLD MEDIA
            if (oldMediaFile != null)
            {
                _dbContext.MediaFiles.Remove(oldMediaFile);
                filesToDelete.Add(oldMediaFile);
            }
        }
        private async Task<ServiceResult<int>> ValidateUpdateProductAsync(ProductEntity product, ProductRequest request, CancellationToken cancellationToken)
        {
            var sku = request.Sku.Trim();

            var skuExists = await _dbContext.Products.AnyAsync(x => x.Id != product.Id && x.Sku == sku, cancellationToken);

            if (skuExists)
                return ServiceResult<int>.Fail("SKU đã tồn tại.");

            var slug = request.Slug.Trim();

            var slugExists = await _dbContext.Products.AnyAsync(x => x.Id != product.Id && x.Slug == slug, cancellationToken);

            if (slugExists)
                return ServiceResult<int>.Fail("Slug đã tồn tại.");

            return ServiceResult<int>.Success(product.Id);
        }
        #endregion Update product

        public async Task<ServiceResult> MoveToDraftAsync(DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var product = await _dbContext.Products.FirstOrDefaultAsync(x => x.Id == request.Id && !x.IsDeleted, cancellationToken);

            if (product == null)
                return ServiceResult.Fail("Product", "Không tìm thấy sản phẩm.");

            product.Status = ProductStatus.Draft;
            product.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await _logSafetyService.TryLogActivityAsync(ActivityType.ProductUpdated, "Product", product.Id.ToString(),
                $"Chuyển sản phẩm '{product.Name}' về bản nháp");
            return ServiceResult.Success();
        }

        public async Task<ServiceResult<ProductStatus>> ToggleSuspendAsync(int productId, CancellationToken cancellationToken)
        {
            var product = await _dbContext.Products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken);

            if (product == null)
                return ServiceResult<ProductStatus>.Fail("Product not found.");

            try
            {
                if (product.Status == ProductStatus.Active)
                {
                    product.Status = ProductStatus.Draft;
                    product.UpdatedAt = DateTime.UtcNow;

                    await _dbContext.SaveChangesAsync(cancellationToken);
                    await _logSafetyService.TryLogActivityAsync(ActivityType.ProductUpdated, "Product", product.Id.ToString(),
                        $"Tạm ngưng sản phẩm '{product.Name}'");
                    return new ServiceResult<ProductStatus>
                    {
                        Succeeded = true,
                        Data = ProductStatus.Draft,
                        Message = $"Tạm ngưng sản phẩm '{product.Name}'"
                    };
                }

                if (product.Status == ProductStatus.Draft)
                {
                    product.Status = ProductStatus.Active;
                    product.UpdatedAt = DateTime.UtcNow;

                    await _dbContext.SaveChangesAsync(cancellationToken);
                    await _logSafetyService.TryLogActivityAsync(ActivityType.ProductUpdated, "Product", product.Id.ToString(),
                        $"Kích hoạt lại sản phẩm '{product.Name}'");
                    return new ServiceResult<ProductStatus>
                    {
                        Succeeded = true,
                        Data = ProductStatus.Active,
                        Message = $"Kích hoạt lại sản phẩm '{product.Name}'"
                    };
                }

                return new ServiceResult<ProductStatus>
                {
                    Succeeded = false,
                    Data = product.Status,
                    Message = "Product cannot be suspended or unsuspended."
                };
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Lỗi DB khi thay đổi trạng thái sản phẩm. ProductId: {ProductId}, CurrentStatus: {Status}",
                        product.Id, product.Status);
                return new ServiceResult<ProductStatus>
                {
                    Succeeded = false,
                    Data = product.Status,
                    Message = $"Lỗi DB khi thay đổi trạng thái sản phẩm. ProductId: {product.Id}, CurrentStatus: {product.Status}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thay đổi trạng thái sản phẩm. ProductId: {ProductId}, CurrentStatus: {Status}",
                        product.Id, product.Status);
                return new ServiceResult<ProductStatus>
                {
                    Succeeded = false,
                    Data = product.Status,
                    Message = $"Lỗi khi thay đổi trạng thái sản phẩm. ProductId: {product.Id}, CurrentStatus: {product.Status}"
                };
            }
        }

        public async Task<bool> ExistsBySKUProductAsync(
    string sku,
    int? excludeProductId = null)
        {
            if (string.IsNullOrWhiteSpace(sku))
                return false;

            sku = sku.Trim();

            return await _dbContext.Products
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Sku == sku &&
                    !x.IsDeleted &&
                    (!excludeProductId.HasValue || x.Id != excludeProductId.Value));
        }

        public async Task<bool> ExistsBySlugProductAsync(
            string slug,
            int? excludeProductId = null)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return false;

            slug = slug.Trim();

            return await _dbContext.Products
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Slug == slug &&
                    !x.IsDeleted &&
                    (!excludeProductId.HasValue || x.Id != excludeProductId.Value));
        }

        public async Task<string> GenerateUniqueSlugProductAsync(string name)
        {
            var baseSlug = SlugHelper.Generate(name);

            var slug = baseSlug;
            var index = 2;

            while (await _dbContext.ProductCategories.AnyAsync(x => !x.IsActive && x.Slug == slug))
            {
                slug = $"{baseSlug}-{index}";
                index++;
            }

            return slug;
        }

        private async Task ValidateVariantSkusAsync(
    int productId,
    ICollection<ProductVariantRequest> requests,
    CancellationToken cancellationToken = default)
        {
            if (requests == null || requests.Count == 0)
                return;

            // Chuẩn hóa SKU trước khi kiểm tra
            var items = requests
                .Select(x => new
                {
                    x.Id,
                    Sku = x.Sku?.Trim()
                })
                .ToList();

            if (items.Any(x => string.IsNullOrWhiteSpace(x.Sku)))
                throw new InvalidOperationException("SKU variant không được để trống.");

            // Kiểm tra SKU trùng trong request
            var duplicateSkus = items
                .GroupBy(x => x.Sku!, StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToList();

            if (duplicateSkus.Count > 0)
            {
                throw new InvalidOperationException(
                    $"SKU variant bị trùng: {string.Join(", ", duplicateSkus)}.");
            }

            // Load SKU của tất cả variant thuộc sản phẩm,
            // bao gồm cả variant đã inactive.
            var existingVariants = await _dbContext.ProductVariants
                .AsNoTracking()
                .Where(x => x.ProductId == productId)
                .Select(x => new
                {
                    x.Id,
                    x.Sku
                })
                .ToListAsync(cancellationToken);

            var existingSkuMap = existingVariants
                .Where(x => !string.IsNullOrWhiteSpace(x.Sku))
                .ToDictionary(
                    x => x.Id,
                    x => x.Sku.Trim(),
                    EqualityComparer<int>.Default);

            foreach (var item in items)
            {
                var conflict = existingSkuMap.Any(x =>
                    x.Key != item.Id &&
                    string.Equals(
                        x.Value,
                        item.Sku,
                        StringComparison.OrdinalIgnoreCase));

                if (conflict)
                {
                    throw new InvalidOperationException(
                        $"SKU variant '{item.Sku}' đã tồn tại trong sản phẩm.");
                }
            }
        }

        private static ProductVariant BuildVariant(ProductEntity product, ProductVariantRequest request, int displayOrder = 0)
        {
            return new ProductVariant
            {
                ProductId = product.Id,

                Name = BuildVariantName(request.Options),

                Sku = request.Sku.Trim(),

                Price = request.Price,

                Weight = request.Weight,

                IsDefault = false,

                IsActive = true,

                DisplayOrder = displayOrder,

                CreatedAt = DateTime.UtcNow,

                VariantAttributes = [],
                VariantMedias = []
            };
        }

        private async Task AddVariantAttributesAsync(ProductVariant variant, Dictionary<string, string>? options, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            if (options == null || options.Count == 0)
                return;

            var attributeNames = options.Keys.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (attributeNames.Count == 0)
                return;

            var attributes = await _dbContext.Attributes.Include(x => x.Values)
                .Where(x => attributeNames.Contains(x.Code)).ToListAsync(cancellationToken);

            foreach (var option in options)
            {
                var attributeName = option.Key?.Trim();
                var valueName = option.Value?.Trim();

                if (string.IsNullOrWhiteSpace(attributeName) || string.IsNullOrWhiteSpace(valueName))
                    continue;

                var attribute = attributes.FirstOrDefault(x =>
                    string.Equals(x.Code, attributeName, StringComparison.OrdinalIgnoreCase));

                if (attribute == null)
                    throw new InvalidOperationException($"Không tìm thấy Attribute '{attributeName}'.");

                var attributeValue = attribute.Values.FirstOrDefault(x =>
                    string.Equals(x.Value, valueName, StringComparison.OrdinalIgnoreCase));

                if (attributeValue == null)
                {
                    attributeValue = new AttributeValue
                    {
                        Attribute = attribute,
                        Value = valueName,
                        CreatedAt = nowUtc
                    };

                    attribute.Values.Add(attributeValue);
                }

                variant.VariantAttributes.Add(
                    new VariantAttribute
                    {
                        ProductVariant = variant,
                        AttributeValue = attributeValue,
                    });
            }
        }

        #region Caterogy 
        public async Task<PagedResult<ProductCategoryListResult>> GetCategoryListAsync(DataTableRequest request)
        {
            var query = _dbContext.ProductCategories.AsNoTracking().Where(x => !x.IsDeleted);

            // Total
            var totalCount = await query.CountAsync();

            // Search
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x => x.Name.Contains(search) || x.Slug.Contains(search));
            }

            var filteredCount = await query.CountAsync();

            // Sort by DisplayOrder
            query = query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name);

            var items = await query.Skip(request.Start).Take(request.Length)
                .Select(x => new ProductCategoryListResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    IsActive = x.IsActive,
                    ProductCount = x.Products.Count(p => !p.IsDeleted)
                })
                .ToListAsync();

            return new PagedResult<ProductCategoryListResult>
            {
                Items = items,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }
        
        public async Task<EditProductCategoryRequest> GetCategoryIdAsync(int categoryId)
        {
            var category = _dbContext.ProductCategories.SingleOrDefault(x => x.Id == categoryId);
            var result = new EditProductCategoryRequest
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,

                SeoTitle = category.SeoTitle,
                SeoDescription = category.SeoDescription,
                SeoKeywords = category.SeoKeywords,
                CanonicalUrl = category.CanonicalUrl,
                NoIndex = category.NoIndex,

                DisplayOrder = category.DisplayOrder,
                IsActive = category.IsActive
            };
            return result;
        }

        public async Task<bool> ExistsBySlugCategoryAsync(string slug, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return false;

            var normalizedSlug = slug.Trim().ToLower();

            return await _dbContext.ProductCategories.AnyAsync(x => x.Slug == normalizedSlug && !x.IsDeleted &&
                    (!excludeId.HasValue || x.Id != excludeId.Value));
        }

        public async Task<string> GenerateUniqueSlugCategoryAsync(string name)
        {
            var baseSlug = SlugHelper.Generate(name);

            var slug = baseSlug;
            var index = 2;

            while (await _dbContext.ProductCategories.AnyAsync(x => !x.IsActive && x.Slug == slug))
            {
                slug = $"{baseSlug}-{index}";
                index++;
            }

            return slug;
        }

        public async Task<ServiceResult<int>> SaveCategoryAsync(EditProductCategoryRequest model, CancellationToken cancellationToken = default)
        {
            if (model.Id == 0)
                return await CreateProductCategoryAsync(model, cancellationToken);

            return await UpdateProductCategoryAsync(model, cancellationToken);
        }
        private async Task<ServiceResult<int>> CreateProductCategoryAsync(EditProductCategoryRequest request, CancellationToken cancellationToken = default)
        {
            var name = request.Name.Trim();
            var slug = SlugHelper.Generate(request.Slug);

            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<int>.Fail($"Tên không để trống.");

            if (string.IsNullOrWhiteSpace(slug))
                return ServiceResult<int>.Fail($"Đường dẫn không để trống.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var displayOrder = await NormalizeDisplayOrderAsync(request.DisplayOrder, cancellationToken: cancellationToken
);
                await _dbContext.ProductCategories
                    .Where(x => !x.IsDeleted && x.DisplayOrder >= displayOrder)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            x => x.DisplayOrder,
                            x => x.DisplayOrder + 1),
                        cancellationToken);
                var category = new ProductCategory
                {
                    Name = name,
                    Slug = slug,

                    Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                    SeoTitle = string.IsNullOrWhiteSpace(request.SeoTitle) ? null : request.SeoTitle.Trim(),
                    SeoDescription = string.IsNullOrWhiteSpace(request.SeoDescription) ? null : request.SeoDescription.Trim(),
                    SeoKeywords = string.IsNullOrWhiteSpace(request.SeoKeywords) ? null : request.SeoKeywords.Trim(),
                    CanonicalUrl = string.IsNullOrWhiteSpace(request.CanonicalUrl) ? null : request.CanonicalUrl.Trim(),
                    NoIndex = request.NoIndex,
                    
                    IsActive = request.IsActive,
                    DisplayOrder = displayOrder,
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.ProductCategories.Add(category);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductCategoryCreated, "ProductCategory",
                    category.Id.ToString(), $"Tạo danh mục sản phẩm '{category.Name}'");
                return ServiceResult<int>.Success(category.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Lỗi khi tạo danh mục sản phẩm. Name: {Name}, Slug: {Slug}", name, slug);
                return ServiceResult<int>.Fail("Thêm danh mục thất bại");
            }
        }
        private async Task<ServiceResult<int>> UpdateProductCategoryAsync(EditProductCategoryRequest request, CancellationToken cancellationToken = default)
        {
            var category = await _dbContext.ProductCategories.FirstOrDefaultAsync(x => x.Id == request.Id);

            if (category == null)
                return ServiceResult<int>.Fail("Danh mục không tồn tại.");

            var name = request.Name.Trim();
            var slug = SlugHelper.Generate(request.Slug);

            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<int>.Fail($"Tên không để trống.");

            if (string.IsNullOrWhiteSpace(slug))
                return ServiceResult<int>.Fail($"Đường dẫn không để trống.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var oldOrder = category.DisplayOrder;

                var newOrder = await NormalizeDisplayOrderAsync(
                    request.DisplayOrder,
                    category.Id,
                    cancellationToken);

                if (newOrder < oldOrder)
                {
                    // Di chuyển lên trên: các danh mục ở giữa tăng 1
                    await _dbContext.ProductCategories
                        .Where(x =>
                            !x.IsDeleted &&
                            x.Id != category.Id &&
                            x.DisplayOrder >= newOrder &&
                            x.DisplayOrder < oldOrder)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.DisplayOrder,
                                x => x.DisplayOrder + 1),
                            cancellationToken);
                }
                else if (newOrder > oldOrder)
                {
                    // Di chuyển xuống dưới: các danh mục ở giữa giảm 1
                    await _dbContext.ProductCategories
                        .Where(x =>
                            !x.IsDeleted &&
                            x.Id != category.Id &&
                            x.DisplayOrder > oldOrder &&
                            x.DisplayOrder <= newOrder)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.DisplayOrder,
                                x => x.DisplayOrder - 1),
                            cancellationToken);
                }

                category.DisplayOrder = newOrder;

                category.Name = name;
                category.Slug = slug;
                category.Description = request.Description;

                category.SeoTitle = string.IsNullOrWhiteSpace(request.SeoTitle) ? null : request.SeoTitle.Trim();
                category.SeoDescription = string.IsNullOrWhiteSpace(request.SeoDescription) ? null : request.SeoDescription.Trim();
                category.SeoKeywords = string.IsNullOrWhiteSpace(request.SeoKeywords) ? null : request.SeoKeywords.Trim();
                category.CanonicalUrl = string.IsNullOrWhiteSpace(request.CanonicalUrl)? null : request.CanonicalUrl.Trim();
                category.NoIndex = request.NoIndex;

                category.IsActive = request.IsActive;
                category.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductCategoryUpdated, "ProductCategory",
                    category.Id.ToString(), $"Cập nhật danh mục sản phẩm '{category.Name}'");
                return ServiceResult<int>.Success(category.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Lỗi khi cập nhật danh mục sản phẩm. CategoryId: {CategoryId}, Name: {Name}, Slug: {Slug}",
                    category.Id, category.Name, category.Slug);
                return ServiceResult<int>.Fail("Cập nhật danh mục thất bại");
            }
        }
        
        public async Task<ServiceResult<int>> DeleteCategoryAsync(DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var category = await _dbContext.ProductCategories.FirstOrDefaultAsync(x => x.Id == request.Id);

            if (category == null)
            {
                return ServiceResult<int>.Fail(
                    new ServiceError
                    {
                        Message = "Category không tồn tại hoặc đã được xóa."
                    });
            }

            // Nếu category đang được sử dụng bởi product
            var hasProducts = await _dbContext.Products.AnyAsync(x => x.CategoryId == request.Id && !x.IsDeleted);

            if (hasProducts)
            {
                return ServiceResult<int>.Fail(
                    new ServiceError
                    {
                        Message = "Không thể xóa category đang có sản phẩm."
                    });
            }
            var deletedOrder = category.DisplayOrder;

            category.IsDeleted = true;
            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            await _dbContext.ProductCategories
                .Where(x =>
                    !x.IsDeleted &&
                    x.DisplayOrder > deletedOrder)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.DisplayOrder,
                        x => x.DisplayOrder - 1),
                    cancellationToken);

            category.IsDeleted = true;
            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            await _logSafetyService.TryLogActivityAsync(ActivityType.ProductCategoryDeleted, "ProductCategory",
                category.Id.ToString(), $"Xóa danh mục sản phẩm '{category.Name}'");
            return ServiceResult<int>.Success(category.Id);
        }

        private async Task<int> NormalizeDisplayOrderAsync(int requestedOrder, int? excludeId = null,
    CancellationToken cancellationToken = default)
        {
            var query = _dbContext.ProductCategories
                .Where(x => !x.IsDeleted);

            if (excludeId.HasValue)
                query = query.Where(x => x.Id != excludeId.Value);

            var count = await query.CountAsync(cancellationToken);

            return Math.Clamp(requestedOrder, 1, count + 1);
        }
        #endregion Category

        #region Attribute
        public async Task<PagedResult<ProductAttributeListResult>> GetAttributeListAsync(DataTableRequest request)
        {
            var query = _dbContext.Attributes.AsNoTracking().Where(x => !x.IsDeleted);

            // Search
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x => x.Name.Contains(search) || x.Code.Contains(search));
            }

            var filteredCount = await query.CountAsync();

            query = query.OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt).ThenBy(x => x.Name);

            var totalCount = await _dbContext.Attributes.CountAsync();
            var items = await query.Skip(request.Start).Take(request.Length)
                .Select(x => new ProductAttributeListResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Code = x.Code,
                    ProductCount = x.Values.SelectMany(v => v.VariantAttributes).Select(va => va.ProductVariant.ProductId)
                    .Distinct().Count(),
                    IsDeleted = x.IsDeleted,
                    CreatedAt = x.CreatedAt
                }).ToListAsync();

            return new PagedResult<ProductAttributeListResult>
            {
                Items = items,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }
        public async Task<AttributeEntity> GetAttributeIdAsync(int attributeId)
        {
            var attribute = _dbContext.Attributes.SingleOrDefault(x => x.Id == attributeId);
            var result = new AttributeEntity
            {
                Id = attribute.Id,
                Name = attribute.Name,
                Code = attribute.Code,
                CreatedAt = attribute.CreatedAt,
            };
            return result;
        }
        public async Task<ServiceResult<int>> SaveAttributeAsync(AttributeEntity model, CancellationToken cancellationToken = default)
        {
            if (model.Id == 0)
                return await CreateProductAttributeAsync(model, cancellationToken);

            return await UpdateProductAttributeAsync(model, cancellationToken);
        }
        private async Task<ServiceResult<int>> CreateProductAttributeAsync(AttributeEntity request, CancellationToken cancellationToken = default)
        {
            var name = request.Name.Trim();
            var code = request.Code.Trim().ToLower();

            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<int>.Fail($"Tên không để trống.");

            if (string.IsNullOrWhiteSpace(code))
                return ServiceResult<int>.Fail($"Code không để trống.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {

                var attribute = new AttributeEntity
                {
                    Name = name,
                    Code = code,
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.Attributes.Add(attribute);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductAttributeCreated, "Attribute",
                    attribute.Id.ToString(), $"Tạo thuộc tính '{attribute.Name}'");
                return ServiceResult<int>.Success(attribute.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Lỗi khi tạo thuộc tính. Name: {Name}, Code: {Code}", name, code);
                return ServiceResult<int>.Fail("Thêm biến thể thất bại");
            }
        }
        private async Task<ServiceResult<int>> UpdateProductAttributeAsync(AttributeEntity request, CancellationToken cancellationToken = default)
        {
            var attribute = await _dbContext.Attributes.FirstOrDefaultAsync(x => x.Id == request.Id);

            if (attribute == null)
                return ServiceResult<int>.Fail($"Biến thể không tồn tại.");

            var name = request.Name.Trim();
            var code = SlugHelper.Generate(request.Code);
            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<int>.Fail($"Tên không để trống.");

            if (string.IsNullOrWhiteSpace(code))
                return ServiceResult<int>.Fail($"Code không để trống.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                attribute.Name = name;
                attribute.Code = code;
                attribute.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await _logSafetyService.TryLogActivityAsync(ActivityType.ProductAttributeUpdated, "Attribute",
                    attribute.Id.ToString(), $"Cập nhật thuộc tính '{attribute.Name}'");
                return ServiceResult<int>.Success(attribute.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "Lỗi khi cập nhật thuộc tính. AttributeId: {AttributeId}, Name: {Name}, Code: {Code}",
                    attribute.Id, name, code);
                return ServiceResult<int>.Fail("Cập nhật thất bại");
            }
        }
        public async Task<ServiceResult<int>> DeleteAttributeAsync(DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var attribute = await _dbContext.Attributes.FirstOrDefaultAsync(x => x.Id == request.Id);

            if (attribute == null)
            {
                return ServiceResult<int>.Fail(
                    new ServiceError
                    {
                        Message = "Biến thể không tồn tại hoặc đã được xóa."
                    });
            }

            // Nếu attribute đang được sử dụng bởi product
            var isUsed = await _dbContext.VariantAttributes.AnyAsync(x => x.AttributeValue.AttributeId == attribute.Id, cancellationToken);

            if (isUsed)
                return ServiceResult<int>.Fail("Không thể xóa thuộc tính đang có sản phẩm sử dụng.");

            attribute.IsDeleted = true;
            attribute.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            await _logSafetyService.TryLogActivityAsync(ActivityType.ProductAttributeDeleted, "Attribute",
                attribute.Id.ToString(), $"Xóa thuộc tính '{attribute.Name}'");
            return ServiceResult<int>.Success(attribute.Id);
        }

        public async Task<bool> ExistsByCodeAttributeAsync(string code)
        {
            var normalizedCode = code.Trim().ToLower();
            return await _dbContext.Attributes.AnyAsync(x => x.Code == normalizedCode && !x.IsDeleted);
        }
        #endregion

        #region Brand
        public async Task<bool> ExistsBySlugBrandAsync(string slug, int excludeId)
        {
            slug = slug.Trim();

            return await _dbContext.Brands.AsNoTracking().AnyAsync(x => x.Slug == slug && !x.IsDeleted && x.Id != excludeId);
        }

        public async Task<ServiceResult<int>> SaveBrandAsync(EditBrandRequest request, CancellationToken cancellationToken = default)
        {
            var name = request.Name.Trim();
            var slug = request.Slug.Trim();

            MediaFile? uploadedMedia = null;

            try
            {
                if (request.LogoFile is { Length: > 0 })
                {
                    uploadedMedia = await _mediaService.UploadAsync(request.LogoFile, "Brand", cancellationToken);

                    _dbContext.MediaFiles.Add(uploadedMedia);
                }

                if (request.Id == 0)
                {
                    var brand = new Brand
                    {
                        Name = name,
                        Slug = slug,
                        Description = request.Description,
                        LogoUrl = uploadedMedia?.StoragePath,
                        SeoTitle = request.SeoTitle,
                        SeoDescription = request.SeoDescription,
                        SeoKeywords = request.SeoKeywords,
                        NoIndex = request.NoIndex,
                        IsActive = request.IsActive,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Brands.AddAsync(
                        brand, cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    return ServiceResult<int>.Success(brand.Id);
                }

                var existingBrand = await _dbContext.Brands
                    .FirstOrDefaultAsync(
                        x => x.Id == request.Id && !x.IsDeleted,
                        cancellationToken);

                if (existingBrand == null)
                {
                    return ServiceResult<int>.Fail(
                        "Không tìm thấy thương hiệu.");
                }

                existingBrand.Name = name;
                existingBrand.Slug = slug;
                existingBrand.Description = request.Description;

                // Chỉ thay logo khi upload file mới.
                if (uploadedMedia != null)
                {
                    existingBrand.LogoUrl = uploadedMedia.StoragePath;
                }

                existingBrand.SeoTitle = request.SeoTitle;
                existingBrand.SeoDescription = request.SeoDescription;
                existingBrand.SeoKeywords = request.SeoKeywords;
                existingBrand.NoIndex = request.NoIndex;
                existingBrand.IsActive = request.IsActive;
                existingBrand.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                return ServiceResult<int>.Success(existingBrand.Id);
            }
            catch
            {
                // Upload thành công nhưng lưu DB thất bại:
                // dọn file vật lý vừa upload.
                if (uploadedMedia != null)
                {
                    await _mediaService.DeleteAsync(uploadedMedia);
                }

                throw;
            }
        }

        public async Task<ServiceResult<int>> DeleteBrandAsync(DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var brand = await _dbContext.Brands.FirstOrDefaultAsync(x => x.Id == request.Id && !x.IsDeleted, cancellationToken);

            if (brand == null)
            {
                return ServiceResult<int>.Fail("Không tìm thấy thương hiệu.");
            }

            var isUsed = await _dbContext.Products.AnyAsync(x => x.BrandId == brand.Id, cancellationToken);

            if (isUsed)
            {
                return ServiceResult<int>.Fail("Không thể xóa thương hiệu vì vẫn còn sản phẩm đang sử dụng.");
            }

            brand.IsDeleted = true;
            brand.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<int>.Success(brand.Id);
        }


        public async Task<PagedResult<BrandListResult>> GetBrandListAsync(DataTableRequest request)
        {
            var query = _dbContext.Brands.AsNoTracking().Where(x => !x.IsDeleted);

            var totalCount = await query.CountAsync();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x => x.Name.Contains(search) || x.Slug.Contains(search));
            }

            var filteredCount = await query.CountAsync();

            query = (request.SortColumn?.ToLower(), request.SortDirection?.ToLower()) switch
            {
                ("name", "desc") => query.OrderByDescending(x => x.Name),
                ("name", _) => query.OrderBy(x => x.Name),

                ("slug", "desc") => query.OrderByDescending(x => x.Slug),
                ("slug", _) => query.OrderBy(x => x.Slug),

                ("isactive", "desc") => query.OrderByDescending(x => x.IsActive),
                ("isactive", _) => query.OrderBy(x => x.IsActive),

                ("productcount", "desc") => query.OrderByDescending(
                    x => x.Products.Count(p => !p.IsDeleted)),
                ("productcount", _) => query.OrderBy(
                    x => x.Products.Count(p => !p.IsDeleted)),

                ("id", "desc") => query.OrderByDescending(x => x.Id),
                _ => query.OrderByDescending(x => x.Id)
            };

            var pageSize = request.Length > 0 ? request.Length : 10;
            var page = request.Start / pageSize + 1;

            var items = await query
                .Skip(request.Start)
                .Take(pageSize)
                .Select(x => new BrandListResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    ImageUrl = x.LogoUrl ?? "",
                    IsActive = x.IsActive,
                    ProductCount = x.Products.Count(p => !p.IsDeleted)
                })
                .ToListAsync();

            return new PagedResult<BrandListResult>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }

        public async Task<Brand> GetBrandIdAsync(int id)
        {
            return await _dbContext.Brands
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted)
                ?? throw new KeyNotFoundException(
                    "Không tìm thấy thương hiệu.");
        }
        public async Task<string> GenerateUniqueSlugBrandAsync(string name)
        {
            var baseSlug = SlugHelper.Generate(name);
            var slug = baseSlug;
            var count = 1;

            while (await _dbContext.Brands.AnyAsync(x =>
                x.Slug == slug &&
                !x.IsDeleted))
            {
                slug = $"{baseSlug}-{count++}";
            }

            return slug;
        }


        #endregion

        #region Collection
        public async Task<bool> ExistsBySlugCollectionAsync(string slug, int excludeId)
        {
            slug = slug.Trim();

            return await _dbContext.Collections.AsNoTracking().AnyAsync(x =>
                    x.Slug == slug && !x.IsDeleted &&
                    x.Id != excludeId);
        }

        public async Task<ServiceResult<int>> SaveCollectionAsync(EditCollectionRequest request, CancellationToken cancellationToken = default)
        {
            var name = request.Name.Trim();
            var slug = request.Slug.Trim();

            MediaFile? uploadedMedia = null;
            try
            {
                if (request.ImageUrl is { Length: > 0 })
                {
                    uploadedMedia = await _mediaService.UploadAsync(request.ImageUrl, "Collection", cancellationToken);

                    _dbContext.MediaFiles.Add(uploadedMedia);
                }
                if (request.Id == 0)
                {
                    var collection = new Collection
                    {
                        Name = name,
                        Slug = slug,
                        Description = request.Description,
                        ImageUrl = uploadedMedia?.StoragePath,
                        SeoTitle = request.SeoTitle,
                        SeoDescription = request.SeoDescription,
                        SeoKeywords = request.SeoKeywords,
                        NoIndex = request.NoIndex,
                        IsActive = request.IsActive,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Collections.AddAsync(collection, cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    return ServiceResult<int>.Success(collection.Id);
                }

                var existingCollection = await _dbContext.Collections.FirstOrDefaultAsync(
                        x => x.Id == request.Id && !x.IsDeleted, cancellationToken);

                if (existingCollection == null)
                {
                    return ServiceResult<int>.Fail("Không tìm thấy bộ sưu tập.");
                }

                existingCollection.Name = name;
                existingCollection.Slug = slug;
                existingCollection.Description = request.Description;
                if (uploadedMedia != null)
                {
                    existingCollection.ImageUrl = uploadedMedia.StoragePath;
                }
                existingCollection.SeoTitle = request.SeoTitle;
                existingCollection.SeoDescription = request.SeoDescription;
                existingCollection.SeoKeywords = request.SeoKeywords;
                existingCollection.NoIndex = request.NoIndex;
                existingCollection.IsActive = request.IsActive;
                existingCollection.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);
                return ServiceResult<int>.Success(existingCollection.Id);
            }
            catch
            {
                if (uploadedMedia != null)
                {
                    await _mediaService.DeleteAsync(uploadedMedia);
                }

                throw;
            }

        }
        public async Task<ServiceResult<int>> DeleteCollectionAsync(DeleteFormRequest request, CancellationToken cancellationToken)
        {
            var collection = await _dbContext.Collections
                .FirstOrDefaultAsync(x =>
                    x.Id == request.Id &&
                    !x.IsDeleted, cancellationToken);

            if (collection == null)
            {
                return ServiceResult<int>.Fail(
                    "Không tìm thấy bộ sưu tập.");
            }

            collection.IsDeleted = true;
            collection.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<int>.Success(collection.Id);
        }

        public async Task<Collection> GetCollectionIdAsync(int id)
        {
            var collection = await _dbContext.Collections.AsNoTracking().FirstOrDefaultAsync(x =>
                    x.Id == id && !x.IsDeleted);

            return collection ?? throw new KeyNotFoundException("Không tìm thấy bộ sưu tập.");
        }

        public async Task<PagedResult<CollectionListResult>> GetCollectionListAsync(
    DataTableRequest request)
        {
            var query = _dbContext.Collections
                .AsNoTracking()
                .Where(x => !x.IsDeleted);

            var totalCount = await query.CountAsync();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x =>
                    x.Name.Contains(search) ||
                    x.Slug.Contains(search));
            }

            var filteredCount = await query.CountAsync();

            query = (
                request.SortColumn?.ToLower(),
                request.SortDirection?.ToLower()
            ) switch
            {
                ("name", "desc") =>
                    query.OrderByDescending(x => x.Name),

                ("name", _) =>
                    query.OrderBy(x => x.Name),

                ("slug", "desc") =>
                    query.OrderByDescending(x => x.Slug),

                ("slug", _) =>
                    query.OrderBy(x => x.Slug),

                ("isactive", "desc") =>
                    query.OrderByDescending(x => x.IsActive),

                ("isactive", _) =>
                    query.OrderBy(x => x.IsActive),

                ("productcount", "desc") =>
                    query.OrderByDescending(x =>
                        x.ProductCollections.Count(pc => !pc.Product.IsDeleted)),

                ("productcount", _) =>
                    query.OrderBy(x =>
                        x.ProductCollections.Count(pc => !pc.Product.IsDeleted)),

                ("id", "desc") =>
                    query.OrderByDescending(x => x.Id),

                _ => query.OrderByDescending(x => x.Id)
            };

            var pageSize = request.Length > 0 ? request.Length : 10;
            var start = Math.Max(request.Start, 0);
            var page = start / pageSize + 1;

            var items = await query
                .Skip(start)
                .Take(pageSize)
                .Select(x => new CollectionListResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    IsActive = x.IsActive,
                    ProductCount = x.ProductCollections.Count(pc =>
                        !pc.Product.IsDeleted)
                })
                .ToListAsync();

            return new PagedResult<CollectionListResult>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                FilteredCount = filteredCount
            };
        }

        public async Task<string> GenerateUniqueSlugCollectionAsync(string name)
        {
            var baseSlug = SlugHelper.Generate(name);
            var slug = baseSlug;
            var count = 1;

            while (await _dbContext.Collections.AnyAsync(x =>
                x.Slug == slug &&
                !x.IsDeleted))
            {
                slug = $"{baseSlug}-{count++}";
            }

            return slug;
        }


        #endregion

        #region HOMEPage 
        public async Task<List<FeaturedProductResult>> GetProductsDemoAsync(
    string? keyword = null,
    string? categorySlug = null,
    decimal? minPrice = null,
    decimal? maxPrice = null,
    string? sortBy = "featured",
    int skip = 0,
    int take = 12,
    CancellationToken cancellationToken = default)
        {
            take = Math.Clamp(take, 1, 100);
            skip = Math.Max(0, skip);

            keyword = keyword?.Trim();
            categorySlug = categorySlug?.Trim();
            sortBy = string.IsNullOrWhiteSpace(sortBy)
                ? "featured"
                : sortBy.Trim().ToLowerInvariant();

            var warehouseId = WarehouseConstants.MainWarehouseId;

            var query = _dbContext.Products
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    x.Status == ProductStatus.Active &&
                    !x.Category.IsDeleted &&
                    x.Category.IsActive &&
                    x.Variants.Any(v => v.IsActive));

            // Tìm kiếm
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x =>
                    x.Name.Contains(keyword) ||
                    x.Category.Name.Contains(keyword));
            }

            // Lọc danh mục
            if (!string.IsNullOrWhiteSpace(categorySlug))
            {
                query = query.Where(x =>
                    x.Category.Slug == categorySlug);
            }

            // Lọc giá
            if (minPrice.HasValue)
            {
                query = query.Where(x =>
                    x.Variants
                        .Where(v => v.IsActive)
                        .Any(v => v.Price >= minPrice.Value));
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(x =>
                    x.Variants
                        .Where(v => v.IsActive)
                        .Any(v => v.Price <= maxPrice.Value));
            }

            // Sắp xếp
            query = sortBy switch
            {
                "latest" => query
                    .OrderByDescending(x => x.CreatedAt),

                "price-asc" => query
                    .OrderBy(x => x.Variants
                        .Where(v => v.IsActive)
                        .Min(v => v.Price)),

                "price-desc" => query
                    .OrderByDescending(x => x.Variants
                        .Where(v => v.IsActive)
                        .Min(v => v.Price)),

                _ => query
                    .OrderByDescending(x => x.IsFeatured)
                    .ThenBy(x => x.DisplayOrder)
                    .ThenByDescending(x => x.CreatedAt)
            };

            var products = await query
                .Skip(skip)
                .Take(take)
                .Select(x => new FeaturedProductResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    ShortDescription = x.ShortDescription,

                    CategoryName = x.Category.Name,

                    ImageUrl = x.ProductMedias
                        .Where(m => m.IsPrimary)
                        .Select(m =>
                            m.MediaFile.StoragePath == null
                                ? null
                                : m.MediaFile.StoragePath.StartsWith("/uploads/")
                                    ? m.MediaFile.StoragePath
                                    : "/uploads/" + m.MediaFile.StoragePath)
                        .FirstOrDefault(),

                    MinPrice = x.Variants
                        .Where(v => v.IsActive)
                        .Select(v => (decimal?)v.Price)
                        .Min() ?? 0,

                    MaxPrice = x.Variants
                        .Where(v => v.IsActive)
                        .Select(v => (decimal?)v.Price)
                        .Max() ?? 0,

                    HasVariants = x.Variants.Count(v => v.IsActive) > 1,

                    Variants = x.Variants
                        .Where(v => v.IsActive)
                        .OrderByDescending(v => v.IsDefault)
                        .ThenBy(v => v.DisplayOrder)
                        .Select(v => new FeaturedProductVariantResult
                        {
                            Id = v.Id,
                            Name = v.Name,
                            Sku = v.Sku,
                            Price = v.Price,
                            CompareAtPrice = v.CompareAtPrice,
                            IsDefault = v.IsDefault,
                            DisplayOrder = v.DisplayOrder,

                            // Ảnh riêng của phân loại
                            ImageUrl = _dbContext.ProductVariantMedias
                                .Where(m => m.ProductVariantId == v.Id)
                                .OrderBy(m => m.DisplayOrder)
                                .Select(m =>
                                    m.MediaFile.StoragePath == null
                                        ? null
                                        : m.MediaFile.StoragePath.StartsWith("/uploads/")
                                            ? m.MediaFile.StoragePath
                                            : "/uploads/" + m.MediaFile.StoragePath)
                                .FirstOrDefault(),

                            Quantity = v.InventoryStocks
                                .Where(s => s.WarehouseId == warehouseId)
                                .Select(s => (int?)(
                                    s.AvailableQuantity - s.ReservedQuantity))
                                .Sum() ?? 0
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            foreach (var product in products)
            {
                foreach (var variant in product.Variants)
                {
                    variant.Quantity = Math.Max(0, variant.Quantity);
                }

                product.InStock = product.Variants.Any(v => v.Quantity > 0);
            }

            return products;
        }
        public async Task<List<FeaturedProductResult>> GetFeaturedProductsAsync(
    int take = 4,
    CancellationToken cancellationToken = default)
        {
            take = Math.Clamp(take, 1, 20);

            var warehouseId = WarehouseConstants.MainWarehouseId;

            var query = _dbContext.Products
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&
                    x.Status == ProductStatus.Active &&
                    x.IsFeatured &&
                    !x.Category.IsDeleted &&
                    x.Category.IsActive &&
                    x.Variants.Any(v => v.IsActive));

            var products = await query
                .OrderBy(x => x.DisplayOrder)
                .ThenByDescending(x => x.PublishedAt)
                .ThenByDescending(x => x.CreatedAt)
                .Take(take)
                .Select(x => new FeaturedProductResult
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    ShortDescription = x.ShortDescription,

                    CategoryName = x.Category.Name,

                    ImageUrl = x.ProductMedias
                        .Where(m => m.IsPrimary)
                        .Select(m =>
                            m.MediaFile.StoragePath == null
                                ? null
                                : m.MediaFile.StoragePath.StartsWith("/uploads/")
                                    ? m.MediaFile.StoragePath
                                    : "/uploads/" + m.MediaFile.StoragePath)
                        .FirstOrDefault(),

                    MinPrice = x.Variants
                        .Where(v => v.IsActive)
                        .Select(v => (decimal?)v.Price)
                        .Min() ?? 0,

                    MaxPrice = x.Variants
                        .Where(v => v.IsActive)
                        .Select(v => (decimal?)v.Price)
                        .Max() ?? 0,

                    HasVariants = x.Variants.Count(v => v.IsActive) > 1,

                    Variants = x.Variants
                        .Where(v => v.IsActive)
                        .OrderByDescending(v => v.IsDefault)
                        .ThenBy(v => v.DisplayOrder)
                        .Select(v => new FeaturedProductVariantResult
                        {
                            Id = v.Id,
                            Name = v.Name,
                            Sku = v.Sku,
                            Price = v.Price,
                            CompareAtPrice = v.CompareAtPrice,
                            IsDefault = v.IsDefault,
                            DisplayOrder = v.DisplayOrder,

                            Quantity = v.InventoryStocks
                                .Where(s => s.WarehouseId == warehouseId)
                                .Select(s => (int?)(
                                    s.AvailableQuantity - s.ReservedQuantity))
                                .Sum() ?? 0
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            foreach (var product in products)
            {
                foreach (var variant in product.Variants)
                {
                    variant.Quantity = Math.Max(0, variant.Quantity);
                }

                product.InStock = product.Variants.Any(v => v.Quantity > 0);
            }

            return products;
        }

        public async Task<List<FlashSalePreviewProductResult>> GetFlashSalePreviewProductsAsync(
            int take = 4,
            CancellationToken cancellationToken = default)
        {
            take = Math.Clamp(take, 1, 20);

            var now = GetVietnamNow();
            var warehouseId = WarehouseConstants.MainWarehouseId;

            // Lấy các Variant đang tham gia Flash Sale hợp lệ và còn khả năng bán.
            var items = await _dbContext.FlashSaleItems
                .AsNoTracking()
                .Where(item =>
                    item.IsActive &&

                    // Flash Sale đang diễn ra
                    item.FlashSale.IsPublished &&
                    !item.FlashSale.IsDeleted &&
                    item.FlashSale.StartAt <= now &&
                    item.FlashSale.EndAt > now &&

                    // Product hợp lệ
                    !item.ProductVariant.Product.IsDeleted &&
                    item.ProductVariant.Product.Status == ProductStatus.Active &&
                    !item.ProductVariant.Product.Category.IsDeleted &&
                    item.ProductVariant.Product.Category.IsActive &&

                    // Variant hợp lệ
                    item.ProductVariant.IsActive &&

                    // Còn số lượng Flash Sale
                    item.QuantityLimit > item.SoldQuantity + item.ReservedQuantity)
                .Select(item => new
                {
                    ProductId = item.ProductVariant.Product.Id,
                    ProductName = item.ProductVariant.Product.Name,
                    ProductSlug = item.ProductVariant.Product.Slug,
                    ProductFeatured = item.ProductVariant.Product.IsFeatured,
                    ProductDisplayOrder = item.ProductVariant.Product.DisplayOrder,
                    ProductPublishedAt = item.ProductVariant.Product.PublishedAt,
                    ProductCreatedAt = item.ProductVariant.Product.CreatedAt,
                    CategoryName = item.ProductVariant.Product.Category.Name,

                    ProductImageUrl = item.ProductVariant.Product.ProductMedias
                        .Where(m => m.IsPrimary)
                        .OrderBy(m => m.DisplayOrder)
                        .Select(m =>
                            m.MediaFile.StoragePath == null
                                ? null
                                : m.MediaFile.StoragePath.StartsWith("/uploads/")
                                    ? m.MediaFile.StoragePath
                                    : "/uploads/" + m.MediaFile.StoragePath)
                        .FirstOrDefault(),

                    VariantId = item.ProductVariant.Id,
                    VariantName = item.ProductVariant.Name,
                    VariantSku = item.ProductVariant.Sku,
                    VariantIsDefault = item.ProductVariant.IsDefault,
                    VariantDisplayOrder = item.ProductVariant.DisplayOrder,

                    VariantImageUrl = item.ProductVariant.VariantMedias
                        .OrderBy(m => m.DisplayOrder)
                        .ThenBy(m => m.Id)
                        .Select(m =>
                            m.MediaFile.StoragePath == null
                                ? null
                                : m.MediaFile.StoragePath.StartsWith("/uploads/")
                                    ? m.MediaFile.StoragePath
                                    : "/uploads/" + m.MediaFile.StoragePath)
                        .FirstOrDefault(),

                    // Giá Flash Sale
                    SalePrice = item.SalePrice,

                    // Giá gốc
                    OriginalPrice = item.ProductVariant.Price,

                    CompareAtPrice = item.ProductVariant.CompareAtPrice,

                    // Số lượng còn lại của chương trình
                    PromoRemaining =
                        item.QuantityLimit -
                        item.SoldQuantity -
                        item.ReservedQuantity,

                    // Tồn kho thực tế tại kho chính
                    StockQuantity = item.ProductVariant.InventoryStocks
                        .Where(s => s.WarehouseId == warehouseId)
                        .Select(s =>
                            s.AvailableQuantity > s.ReservedQuantity
                                ? s.AvailableQuantity - s.ReservedQuantity
                                : 0)
                        .Sum()
                })
                .ToListAsync(cancellationToken);

            // Nhóm theo Product và chỉ giữ Variant thực sự còn bán được.
            var products = items
                .Select(item => new
                {
                    Item = item,

                    Quantity = item.StockQuantity < item.PromoRemaining
                        ? item.StockQuantity
                        : item.PromoRemaining
                })
                .Where(x => x.Quantity > 0)
                .GroupBy(x => new
                {
                    x.Item.ProductId,
                    x.Item.ProductName,
                    x.Item.ProductSlug,
                    x.Item.ProductFeatured,
                    x.Item.ProductDisplayOrder,
                    x.Item.ProductPublishedAt,
                    x.Item.ProductCreatedAt,
                    x.Item.CategoryName,
                    x.Item.ProductImageUrl
                })
                .Select(group =>
                {
                    var variants = group
                        .OrderByDescending(x => x.Item.VariantIsDefault)
                        .ThenBy(x => x.Item.VariantDisplayOrder)
                        .ThenBy(x => x.Item.VariantId)
                        .Select(x => new FlashSalePreviewVariantResult
                        {
                            Id = x.Item.VariantId,
                            Name = x.Item.VariantName,
                            Sku = x.Item.VariantSku,

                            ImageUrl = x.Item.VariantImageUrl,

                            Price = x.Item.SalePrice,

                            CompareAtPrice = x.Item.OriginalPrice,

                            IsDefault = x.Item.VariantIsDefault,
                            DisplayOrder = x.Item.VariantDisplayOrder,

                            Quantity = x.Quantity
                        })
                        .ToList();

                    return new
                    {
                        Product = new FlashSalePreviewProductResult
                        {
                            Id = group.Key.ProductId,
                            Name = group.Key.ProductName,
                            Slug = group.Key.ProductSlug,
                            CategoryName = group.Key.CategoryName,
                            ImageUrl = group.Key.ProductImageUrl,

                            MinPrice = variants.Min(v => v.Price),
                            MaxPrice = variants.Max(v => v.Price),

                            HasVariants = variants.Count > 1,

                            InStock = variants.Any(v => v.Quantity > 0),

                            Variants = variants
                        },

                        group.Key.ProductFeatured,
                        group.Key.ProductDisplayOrder,
                        group.Key.ProductPublishedAt,
                        group.Key.ProductCreatedAt
                    };
                })
                .OrderByDescending(x => x.ProductFeatured)
                .ThenBy(x => x.ProductDisplayOrder)
                .ThenByDescending(x => x.ProductPublishedAt)
                .ThenByDescending(x => x.ProductCreatedAt)
                .Take(take)
                .Select(x => x.Product)
                .ToList();

            return products;
        }
        #endregion HOMEPAGE
    }
}
