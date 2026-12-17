using Microsoft.AspNetCore.Mvc.Rendering;
using Shared.Requests.Product.Collection;

namespace Website.Areas.Admin.Models.Product
{
    public class CollectionViewModel
    {
        public List<SelectListItem> Statuses { get; set; } = [];

        public EditCollectionRequest EditCollection { get; set; } = new();
    }
}
