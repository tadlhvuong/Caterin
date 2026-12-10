using Shared.DTOs.Order;
using Shared.Enums;

namespace Website.Areas.Admin.Models.Order
{
    public sealed class OrderDetailsViewModel
    {
        public int OrderId { get; init; }

        public string OrderCode { get; init; } = string.Empty;

        public string UserId { get; init; } = string.Empty;

        public OrderStatus Status { get; init; }

        public string OrderStatusDescription { get; init; } = string.Empty;

        public PaymentStatus PaymentStatus { get; init; }

        public DateTime OrderDate { get; init; }

        public decimal SubTotal { get; init; }

        public decimal ShippingFee { get; init; }

        public decimal Discount { get; init; }

        public decimal Total { get; init; }

        public string? PaymentMethod { get; init; }

        public string? Note { get; init; }

        public OrderAddressDto? Address { get; init; }

        public IReadOnlyList<OrderItemViewModel> Items { get; init; } = [];

        public IReadOnlyList<OrderTimelineItemViewModel> Histories { get; init; } = [];


    }
}
