using Shared.Enums;
using Shared.DTOs.Order;

namespace Shared.DTOs.Profile
{
    public class OrderListItemDto
    {
        public int Id { get; set; }

        public string OrderCode { get; set; } = string.Empty;

        public OrderStatus Status { get; set; }

        public PaymentStatus PaymentStatus { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; }

        public int TotalQuantity { get; set; }

        public string? FirstProductName { get; set; }

        public string? FirstProductImage { get; set; }
        public List<Order.OrderItemDto> Items { get; set; } = [];
    }
}
