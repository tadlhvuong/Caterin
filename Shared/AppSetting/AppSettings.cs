using Shared.Data.Seeders;
using Shared.DTOs.Auth;
using Shared.AppSetting;

namespace Shared.AppSetting
{
    public sealed class AppSettings
    {
        public string WebsiteUrl { get; set; } = string.Empty;

        public EmailSetting Email { get; set; } = new();

        public ShippingSetting Shipping { get; set; } = new();

        public PaymentSetting Payment { get; set; } = new();

        public CheckoutSetting Checkout { get; set; } = new();

        public SeoSetting Seo { get; set; } = new();
    }
}
