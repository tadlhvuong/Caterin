using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Data.Entities.ReturnRequest
{
    public class ReturnRequest
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string RequestCode { get; set; } = string.Empty;

        [Required]
        public int OrderId { get; set; }

        [Required, MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(20)]
        public string RequestType { get; set; } = string.Empty; // Refund / Exchange

        [Required, MaxLength(50)]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required, MaxLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }

        public string? AdminNote { get; set; }

        public virtual OrderEntity Order { get; set; } = null!;

        public virtual ICollection<ReturnRequestItem> Items { get; set; } = [];
    }
}
