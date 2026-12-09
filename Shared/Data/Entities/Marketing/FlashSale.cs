using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Marketing
{
    public class FlashSale
    {
        public int Id { get; set; }
        public int TimeSlotId { get; set; }
        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public bool IsPublished { get; set; } = false;

        public bool IsDeleted { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public FlashSaleTimeSlot TimeSlot { get; set; } = null!;
        public ICollection<FlashSaleProduct> Products { get; set; }
            = new List<FlashSaleProduct>();

        public ICollection<FlashSaleItem> Items { get; set; }
            = new List<FlashSaleItem>();
    }
}
