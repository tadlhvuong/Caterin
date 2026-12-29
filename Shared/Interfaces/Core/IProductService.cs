using Microsoft.AspNetCore.Mvc.Rendering;
using Shared.Data.Entities.Catelog;
using Shared.DTOs.Identity;
using Shared.DTOs.Product;
using Shared.Enums;
using Shared.Requests;
using Shared.Requests.Product;
using Shared.Requests.Product.Brand;
using Shared.Requests.Product.Category;
using Shared.Requests.Product.Collection;
using Shared.Responses;
using Shared.Responses.Datatables;
using Shared.Responses.Product;
using AttributeEntity = Shared.Data.Entities.Product.Attribute;

namespace Shared.Interfaces.Core
{
    public interface IProductService
    {
        #region IProduct

        /// <summary>
        /// Show product list
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<PagedResult<ProductListResult>> GetProductsAsync(ProductDataTableRequest request, CancellationToken cancellationToken);
        /// <summary>
        /// Get category list for view _ProductForm 
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<List<SelectListItem>> GetCreateProductCategoriesAsync(CancellationToken cancellationToken = default);

        Task<List<SelectListItem>> GetCreateProductBrandsAsync(
    CancellationToken cancellationToken = default);

        Task<List<SelectListItem>> GetCreateProductCollectionsAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get attribute list for view _ProductForm 
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<List<SelectListItem>> GetCreateAttributesAsync(CancellationToken cancellationToken = default);
        /// <summary>
        /// Generate unique slug product follow product name
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        Task<string> GenerateUniqueSlugProductAsync(string name);
        /// <summary>
        /// Change product type. use in view product list
        /// </summary>
        /// <param name="productId"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<ProductStatus>> ToggleSuspendAsync(int productId, CancellationToken cancellationToken);
        /// <summary>
        /// Check product SKU exist
        /// </summary>
        /// <param name="slug"></param>
        /// <returns></returns>
        Task<bool> ExistsBySKUProductAsync(
    string sku,
    int? excludeProductId = null);

        /// <summary>
        /// Check product slug exits
        /// </summary>
        /// <param name="slug"></param>
        /// <returns></returns>
        Task<bool> ExistsBySlugProductAsync(
            string slug,
            int? excludeProductId = null);
        /// <summary>
        /// Create product
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);
        /// <summary>
        /// Get data product updated
        /// </summary>
        /// <param name="id"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<ProductResponse>> GetUpdateProductAsync(int id, CancellationToken cancellationToken = default);
        /// <summary>
        /// Update product
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> UpdateAsync(ProductRequest request, CancellationToken cancellationToken = default);
        /// <summary>
        /// Soft delete  product
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult> MoveToDraftAsync(DeleteFormRequest request, CancellationToken cancellationToken);

        //HOMEPAGE
        Task<List<FeaturedProductResult>> GetProductsDemoAsync(
    string? keyword = null,
    string? categorySlug = null,
    decimal? minPrice = null,
    decimal? maxPrice = null,
    string? sortBy = "featured",
    int skip = 0,
    int take = 12,
    CancellationToken cancellationToken = default);
        Task<List<FeaturedProductResult>> GetFeaturedProductsAsync(
    int take = 4,
    CancellationToken cancellationToken = default);
        Task<List<FlashSalePreviewProductResult>> GetFlashSalePreviewProductsAsync(
    int take = 4,
    CancellationToken cancellationToken = default);
        #endregion IProduct

        #region ICategory
        /// <summary>
        /// Get category list
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<PagedResult<ProductCategoryListResult>> GetCategoryListAsync(DataTableRequest request);
        /// <summary>
        /// Get data follow id category
        /// </summary>
        /// <param name="categoryId"></param>
        /// <returns></returns>
        Task<EditProductCategoryRequest> GetCategoryIdAsync(int categoryId);
        /// <summary>
        /// Check category slug exits
        /// </summary>
        /// <param name="slug"></param>
        /// <returns></returns>
        Task<bool> ExistsBySlugCategoryAsync(string slug, int? excludeId = null);
        /// <summary>
        /// Generate unique category slug
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        Task<string> GenerateUniqueSlugCategoryAsync(string name);
        /// <summary>
        /// Create/Update category
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> SaveCategoryAsync(EditProductCategoryRequest request, CancellationToken cancellationToken);
        /// <summary>
        /// Soft Delete category
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> DeleteCategoryAsync(DeleteFormRequest request, CancellationToken cancellationToken);
        #endregion ICategory

        #region IAttribute
        /// <summary>
        /// Get Attribute list
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<PagedResult<ProductAttributeListResult>> GetAttributeListAsync(DataTableRequest request);
        /// <summary>
        /// Get data follow id attribute
        /// </summary>
        /// <param name="attributeId"></param>
        /// <returns></returns>
        Task<AttributeEntity> GetAttributeIdAsync(int attributeId);
        /// <summary>
        /// Check code attribute exits
        /// </summary>
        /// <param name="code"></param>
        /// <returns></returns>
        Task<bool> ExistsByCodeAttributeAsync(string code);
        /// <summary>
        /// Create/Update attribute
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> SaveAttributeAsync(AttributeEntity request, CancellationToken cancellationToken);
        /// <summary>
        /// Soft Delete attribute
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<ServiceResult<int>> DeleteAttributeAsync(DeleteFormRequest request, CancellationToken cancellationToken);
        #endregion IAttribute

        #region IBrand
        Task<bool> ExistsBySlugBrandAsync(string slug, int excludeId);

        Task<ServiceResult<int>> SaveBrandAsync(
            EditBrandRequest request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<int>> DeleteBrandAsync(DeleteFormRequest request, CancellationToken cancellation);

        Task<Brand> GetBrandIdAsync(int id);

        Task<PagedResult<BrandListResult>> GetBrandListAsync(
            DataTableRequest request);

        Task<string> GenerateUniqueSlugBrandAsync(string name);
        #endregion

        #region ICollection
        Task<bool> ExistsBySlugCollectionAsync(string slug, int excludeId);

        Task<ServiceResult<int>> SaveCollectionAsync(
            EditCollectionRequest request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<int>> DeleteCollectionAsync(DeleteFormRequest request, CancellationToken cancellation);

        Task<Collection> GetCollectionIdAsync(int id);

        Task<PagedResult<CollectionListResult>> GetCollectionListAsync(
            DataTableRequest request);

        Task<string> GenerateUniqueSlugCollectionAsync(string name);
        #endregion
    }
}
