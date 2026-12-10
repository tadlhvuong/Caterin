
namespace Website.Models.Order
{
    public class ReturnRequestHistoryViewModel
    {
        public IReadOnlyList<ReturnRequestHistoryItemViewModel> Items { get; set; } = [];

        public string? Status { get; set; }

        public int TotalCount => Items.Count;
    }

    public class ReturnRequestHistoryItemViewModel
    {
        public int Id { get; set; }

        public string RequestCode { get; set; } = string.Empty;

        public string OrderCode { get; set; } = string.Empty;

        public string RequestType { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public DateTime RequestedAt { get; set; }

        public int ItemCount { get; set; }

        public decimal TotalAmount { get; set; }
    }
}
