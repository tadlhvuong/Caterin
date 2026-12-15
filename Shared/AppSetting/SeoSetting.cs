using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.AppSetting
{
    public sealed class SeoSetting
    {
        public string SiteName { get; set; } = "Caterin";

        public string DefaultTitle { get; set; } = "Caterin - An toàn cho mọi nhà";

        public string DefaultDescription { get; set; } =
            "Caterin cung cấp các sản phẩm vệ sinh, chăm sóc nhà cửa an toàn và chất lượng.";

        public string DefaultKeywords { get; set; } = string.Empty;

        public string DefaultImage { get; set; } = "/images/seo/default-og-image.jpg";

        public string DefaultLocale { get; set; } = "vi_VN";

        public string TwitterCard { get; set; } = "summary_large_image";

        public bool EnableIndexing { get; set; } = true;
    }
}
