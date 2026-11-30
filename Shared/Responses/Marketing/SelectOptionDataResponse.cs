using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Responses.Marketing
{
    public sealed class SelectOptionDataResponse
    {
        public List<SelectOptionResponse> Results { get; set; } = [];
        public SelectOptionPagination Pagination { get; set; } = new();
    }

    public sealed class SelectOptionPagination
    {
        public bool More { get; set; }
    }
}
