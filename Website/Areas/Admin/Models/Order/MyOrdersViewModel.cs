using Shared.Enums;

namespace Website.Areas.Admin.Models.Order
{
    public sealed class MyOrdersViewModel
    {
        public IReadOnlyList<OrderListItemViewModel> Items { get; init; } = [];

        public int Page { get; init; } = 1;

        public int PageSize { get; init; } = 10;

        public int TotalCount { get; init; }

        public int TotalPages { get; init; }

        public string? Search { get; init; }

        public OrderStatus? Status { get; init; }
    }
}
