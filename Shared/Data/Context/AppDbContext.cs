using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shared.Data.Entities.Cart;
using Shared.Data.Entities.Catelog;
using Shared.Data.Entities.Chat;
using Shared.Data.Entities.Identity;
using Shared.Data.Entities.Identity.Core;
using Shared.Data.Entities.Identity.Log;
using Shared.Data.Entities.Inventory;
using Shared.Data.Entities.Marketing;
using Shared.Data.Entities.Media;
using Shared.Data.Entities.Notification;
using Shared.Data.Entities.Order;
using Shared.Data.Entities.Payment;
using Shared.Data.Entities.Product;
using Shared.Data.Entities.ReturnRequest;
using Shared.Data.Entities.Review;
using Shared.Data.Entities.Shipping;
using Shared.Data.Entities.Wishlist;
using Attribute = Shared.Data.Entities.Product.Attribute;

namespace Shared.Data.Context
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, string,IdentityUserClaim<string>,  AppUserRole,
        IdentityUserLogin<string>, IdentityRoleClaim<string>, IdentityUserToken<string>>
    {
        public virtual DbSet<Setting> Settings { get; set; }
        public virtual DbSet<AuditLog> AuditLogs { get; set; }
        public virtual DbSet<SecurityLog> SecurityLogs { get; set; }
        public virtual DbSet<ActivityLog> ActivityLogs { get; set; }
        public virtual DbSet<Language> Languages { get; set; }
        public virtual DbSet<Currency> Currencies { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }
        public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
        public virtual DbSet<Permission> Permissions { get; set; }
        public virtual DbSet<PermissionLog> PermissionLogs { get; set; }
        public virtual DbSet<CMSModule> CMSModules { get; set; }
        public virtual DbSet<CMSCatalog> CMSCatalogs { get; set; }
        public virtual DbSet<RolePermission> RolePermissions { get; set; }
        public virtual DbSet<Menu> Menus { get; set; }
        public virtual DbSet<RoutePermission> RoutePermissions { get; set; }
        public virtual DbSet<EmailAction> EmailActions { get; set; }

        public virtual DbSet<MediaFile> MediaFiles { get; set; }

        public virtual DbSet<Attribute> Attributes { get; set; }
        public virtual DbSet<AttributeValue> AttributeValues { get; set; }
        public virtual DbSet<VariantAttribute> VariantAttributes { get; set; }

        public virtual DbSet<Product> Products { get; set; }
        public virtual DbSet<ProductCategory> ProductCategories { get; set; }
        public virtual DbSet<ProductVariant> ProductVariants { get; set; }
        public virtual DbSet<ProductVariantMedia> ProductVariantMedias { get; set; }
        public virtual DbSet<ProductMedia> ProductMedias { get; set; }
        public virtual DbSet<ProductTag> ProductTags { get; set; }
        public virtual DbSet<ProductTagMapping> ProductTagMappings { get; set; }

        public virtual DbSet<ProductReview> ProductReviews { get; set; }
        public virtual DbSet<ProductReviewImage> ProductReviewImages { get; set; }
        public DbSet<ProductRating> ProductRatings { get; set; }
        public DbSet<ProductComment> ProductComments { get; set; }

        public DbSet<Brand> Brands { get; set; }
        public DbSet<Collection> Collections { get; set; }
        public DbSet<ProductCollection> ProductCollections { get; set; }

        public virtual DbSet<Order> Orders { get; set; }
        public virtual DbSet<OrderItem> OrderItems { get; set; }
        public virtual DbSet<OrderAddress> OrderAddresses { get; set; }
        public virtual DbSet<OrderHistory> OrderHistories { get; set; }

        public virtual DbSet<Warehouse> Warehouses { get; set; }
        public virtual DbSet<InventoryStock> InventoryStocks { get; set; }
        public virtual DbSet<InventoryTransaction> InventoryTransactions { get; set; }

        public virtual DbSet<ChatInbox> ChatInboxes { get; set; }
        public virtual DbSet<ChatMessage> ChatMessages { get; set; }
        public virtual DbSet<ChatLabel> ChatLabels { get; set; }
        public virtual DbSet<ChatConversation> ChatConversations { get; set; }
        public virtual DbSet<ChatConversationLabel> ChatConversationLabels { get; set; }
        public virtual DbSet<ChatContact> ChatContacts { get; set; }
        public virtual DbSet<ChatContactInbox> ChatContactInboxes { get; set; }
        public virtual DbSet<ChatAttachment> ChatAttachments { get; set; }
        public virtual DbSet<ChatPendingUpload> ChatPendingUploads { get; set; }
        public virtual DbSet<ChatTeam> ChatTeams { get; set; }
        public virtual DbSet<ChatTeamMember> ChatTeamMembers { get; set; }
        public virtual DbSet<ChatGuestSession> ChatGuestSessions { get; set; }

        public virtual DbSet<Notification> Notifications { get; set; }
        public virtual DbSet<NotificationDelivery> NotificationDeliveries { get; set; }

        public DbSet<UserSocialLink> UserSocialLinks { get; set; }
        public virtual DbSet<Banner> Banners { get; set; }
        public virtual DbSet<BannerMedia> BannerMedias { get; set; }

        public virtual DbSet<Coupon> Coupons { get; set; }
        public virtual DbSet<CouponProduct> CouponProducts { get; set; }
        public virtual DbSet<CouponCategory> CouponCategories { get; set; }
        public virtual DbSet<CouponUsage> CouponUsages { get; set; }

        public virtual DbSet<Promotion> Promotions { get; set; }
        public virtual DbSet<PromotionProduct> PromotionProducts { get; set; }
        public virtual DbSet<PromotionCategory> PromotionCategories { get; set; }
        public virtual DbSet<PromotionRewardProduct> PromotionRewardProducts { get; set; }
        public virtual DbSet<PromotionUsage> PromotionUsages { get; set; }

        public DbSet<FlashSale> FlashSales { get; set; }
        public DbSet<FlashSaleItem> FlashSaleItems { get; set; }
        public DbSet<FlashSaleProduct> FlashSaleProducts { get; set; }
        public DbSet<FlashSaleTimeSlot> FlashSaleTimeSlots { get; set; }

        public virtual DbSet<Cart> Carts { get; set; }
        public virtual DbSet<CartItem> CartItems { get; set; }
        public DbSet<CartMergeRecord> CartMergeRecords { get; set; }

        public DbSet<Wishlist> Wishlists { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }

        public virtual DbSet<ShippingMethod> ShippingMethods { get; set; }

        public DbSet<Payment> Payments { get; set; }
        public DbSet<PaymentHistory> PaymentHistories { get; set; }
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }

        public DbSet<ReturnRequest> ReturnRequests { get; set; }
        public DbSet<ReturnRequestItem> ReturnRequestItems { get; set; }

        public DbSet<ShippingAddress> ShippingAddresses { get; set; }
        public DbSet<ShippingZone> ShippingZones { get; set; }
        public DbSet<ShippingZoneProvince> ShippingZoneProvinces { get; set; }
        public DbSet<ShippingRate> ShippingRates { get; set; }


        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
            
        }
    }
}
