using Shared.DTOs.Product;
using Shared.Responses.Banner;
using Shared.Responses.Marketing;
using Website.Models.Shop;

namespace Website.Models.Home
{
    public class HomeViewModel
    {
        public IReadOnlyList<BannerResponse> Banners { get; set; } = [];
        public List<CouponListResponse> FeaturedCoupons { get; set; } = [];
        public IEnumerable<FlashSalePreviewProductResult> FlashSaleProducts { get; set; } = [];
        public IEnumerable<FeaturedProductResult> RecommendedProducts { get; set; } = [];
    }
}
