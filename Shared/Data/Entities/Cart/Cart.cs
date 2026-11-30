
using Shared.Data.Entities.Identity;
using System.ComponentModel.DataAnnotations;

namespace Shared.Data.Entities.Cart
{

    public class Cart
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public AppUser User { get; set; } = null!;

        public ICollection<CartItem> CartItems { get; set; } = [];
    }
}
