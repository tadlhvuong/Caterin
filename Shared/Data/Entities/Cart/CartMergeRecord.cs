using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Entities.Cart
{
    public class CartMergeRecord
    {
        public long Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Guid MergeId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
