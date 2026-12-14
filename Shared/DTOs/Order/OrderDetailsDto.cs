using Shared.DTOs.Payment;
using Shared.Enums;

namespace Shared.DTOs.Order
{
    public class OrderDetailsDto
    {
        public int Id { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public int? PaymentMethodId { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }

        public decimal SubTotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Note { get; set; }
        public string? PaymentMethodCode { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentMethodName { get; set; }

        public string? CarrierName { get; set; }

        public string? TrackingNumber { get; set; }
        public bool CanPay { get; set; }
        public bool CanRetryPayment { get; set; }
        public bool IsPaymentProcessing { get; set; }
        public bool IsPaymentPaid { get; set; }
        public DateTime? EstimatedDeliveryAt { get; set; }

        public OrderAddressDto? ShippingAddress { get; set; }

        public List<OrderItemDto> Items { get; set; } = [];

        public List<OrderHistoryDto> Histories { get; set; } = [];
        public List<PaymentMethodOptionDto> AvailablePaymentMethods { get; set; } = [];
    }
}