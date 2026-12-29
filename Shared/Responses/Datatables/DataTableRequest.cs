using Shared.Enums.Banner;
using Shared.Enums.Marketing;
using Shared.Requests.Product;
using Shared.Responses.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Datatables
{
    public class DataTableRequest
    {
        public int Draw { get; set; }

        public int Start { get; set; }

        public int Length { get; set; }

        public string? Search { get; set; } = null;

        public string? SortColumn { get; set; }

        public string? SortDirection { get; set; }
    }
    public class UserDataTableRequest : DataTableRequest
    {
        public bool? IsActive { get; set; }

        public bool? IsIdentityLocked { get; set; }

        public string? RoleId { get; set; }

        public int? UserStatus { get; set; }
    }
    public class ProductDataTableRequest : DataTableRequest
    {
        public int? CategoryId {  get; set; }
        public int? Status { get; set; }

        public int? Stock { get; set; }
    }
    public class CustomerDataTableRequest : DataTableRequest
    {
        public int? Status { get; set; }
    }
    public class OrderDataTableRequest : DataTableRequest
    {
        public string OrderCode { get; set; }
        public int? OrderStatus { get; set; }
        public int? PaymentStatus { get; set; }

    }

    public class BannerDataTableRequest : DataTableRequest
    {
        public BannerStatus? Status { get; set; }

        public BannerPosition? Position { get; set; }

        public BannerLinkType? LinkType { get; set; }
    }

    public sealed class CouponDataTableRequest : DataTableRequest
    {
        public CouponStatus? Status { get; set; }

        public CouponDiscountType? DiscountType { get; set; }

        public bool? IsPublished { get; set; }

        public bool? IsFeatured { get; set; }
    }
    public sealed class CouponDataTableResponse
    {
        public int Draw { get; set; }

        public int RecordsTotal { get; set; }

        public int RecordsFiltered { get; set; }

        public List<CouponListResponse> Data { get; set; } = [];
    }
    public sealed class PromotionDataTableRequest : DataTableRequest
    {
        public PromotionStatus? Status { get; set; }

        public PromotionType? PromotionType { get; set; }

        public PromotionScope? PromotionScope { get; set; }

        public bool? IsPublished { get; set; }
    }
    public sealed class PromotionDataTableResponse
    {
        public int Draw { get; set; }

        public int RecordsTotal { get; set; }

        public int RecordsFiltered { get; set; }

        public List<PromotionListResponse> Data { get; set; } = [];
    }
}
