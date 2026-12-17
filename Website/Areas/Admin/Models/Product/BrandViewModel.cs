using Microsoft.AspNetCore.Mvc.Rendering;
using Shared.Requests.Product.Brand;

namespace Website.Areas.Admin.Models.Product
{
    public class BrandViewModel
    {
        public List<SelectListItem> Statuses { get; set; } = [];

        public EditBrandRequest EditBrand { get; set; } = new();
    }
}
