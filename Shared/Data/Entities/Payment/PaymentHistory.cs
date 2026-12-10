using Shared.Data.Entities.Identity;
using Shared.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OrderEntity = Shared.Data.Entities.Order.Order;

namespace Shared.Data.Entities.Payment
{
    public class PaymentHistory
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public PaymentStatus? OldStatus { get; set; }

        public PaymentStatus NewStatus { get; set; }

        [MaxLength(1000)]
        public string? Note { get; set; }

        [MaxLength(450)]
        public string? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public OrderEntity Order { get; set; } = null!;

        public AppUser? User { get; set; }
    }
}
