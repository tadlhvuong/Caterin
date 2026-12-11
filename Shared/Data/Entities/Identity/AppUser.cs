using Microsoft.AspNetCore.Identity;
using Shared.Data.Entities.Identity.Core;
using Shared.Data.Entities.Marketing;
using Shared.Data.Entities.Media;
using Shared.Data.Entities.Shipping;
using Shared.Enums;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using CartEntity = Shared.Data.Entities.Cart.Cart;
using WishlistEntity = Shared.Data.Entities.Wishlist.Wishlist;

namespace Shared.Data.Entities.Identity
{
    public class AppUser : IdentityUser
    {
        public string? TenantId { get; set; }
        public string? Avatar { get; set; }

        public long? AvatarMediaFileId { get; set; }

        [Display(Name = "Đã xóa")]
        public bool IsDeleted { get; set; } = false;
        [Display(Name = "Đã khóa")]
        public bool IsLocked { get; set; } = false;

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; } = true;
        public long PermissionVersion { get; set; } = 1;
        public int TokenVersion { get; set; } = 1;
        public string DisplayName { get; set; } = string.Empty;

        [Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Giới tính")]
        public Gender? Gender { get; set; }

        [Display(Name = "Địa chỉ chi tiết")]
        [StringLength(255)]
        public string? AddressDetail { get; set; }

        [Display(Name = "Tỉnh/Thành phố")]
        [StringLength(20)]
        public string? ProvinceCode { get; set; }

        [Display(Name = "Phường/Xã")]
        [StringLength(20)]
        public string? WardCode { get; set; }

        [Display(Name = "Trạng thái")]
        public EntityStatus Status { get; set; }

        [Display(Name = "Thời gian tạo")]
        [DisplayFormat(DataFormatString = "{0:dd-MM-yyyy HH:mm}")]
        public DateTime CreatedAt { get; set; }
        [StringLength(128)]
        [Display(Name = "Người tạo")]
        public string? CreatedById { get; set; }

        [Display(Name = "Thời gian tạo")]
        [DisplayFormat(DataFormatString = "{0:dd-MM-yyyy HH:mm}")]
        public DateTime? UpdatedAt { get; set; }
        [StringLength(128)]
        [Display(Name = "Người tạo")]
        public string? UpdatedById { get; set; }

        public AppUser? UpdatedByUser { get; set; } = null!;

        [Display(Name = "IP tạo")]
        [StringLength(60)]
        public string? CreatedIP { get; set; }

        [Display(Name = "LastLogin")]
        [DisplayFormat(DataFormatString = "{0:dd-MM-yyyy HH:mm}")]
        public DateTime? LastLogin { get; set; }

        [Display(Name = "IPLogin")]
        [StringLength(60)]
        public string? LastLoginIP { get; set; }

        public ICollection<RefreshToken> RefreshTokens { get; set; } = null!;

        public virtual ICollection<EmailAction> EmailActions { get; set; } = [];
        public virtual ICollection<AppUserRole> UserRoles { get; set; } = [];
        public ICollection<UserSocialLink> SocialLinks { get; set; } = [];
        public virtual MediaFile? AvatarMediaFile { get; set; }
        public ICollection<CouponUsage> CouponUsages { get; set; } = [];
        public CartEntity? Cart { get; set; }
        public WishlistEntity? Wishlist { get; set; }
        public ICollection<PromotionUsage> PromotionUsages { get; set; } = [];
        public ICollection<ShippingAddress> ShippingAddresses { get; set; } = [];
    }

}
