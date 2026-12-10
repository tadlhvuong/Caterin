using Shared.Data.Entities.Order;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.ReturnRequest
{
    public class ReturnRequestItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ReturnRequestId { get; set; }

        [Required]
        public int OrderItemId { get; set; }

        [Required, MaxLength(250)]
        public string ProductName { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string VariantName { get; set; } = string.Empty;
        [MaxLength(500)]
        public string? ImageUrl { get; set; }
        [Required]
        public decimal UnitPrice { get; set; }

        [Required]
        public int PurchasedQuantity { get; set; }

        [Required]
        public int ReturnQuantity { get; set; }

        public virtual ReturnRequest ReturnRequest { get; set; } = null!;

        public virtual OrderItem OrderItem { get; set; } = null!;
    }
}
