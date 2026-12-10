using Shared.Enums;

namespace Website.Areas.Admin.Models.Order
{
    public sealed class OrderTimelineItemViewModel
    {
        public OrderStatus Status { get; init; }

        public string StatusDescription { get; init; } = string.Empty;

        public string? Note { get; init; }

        public DateTime CreatedAt { get; init; }
    }
}
