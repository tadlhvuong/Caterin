using Microsoft.EntityFrameworkCore;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Identity.Core;
using Shared.Data.Entities.Inventory;
using Shared.Data.Entities.Shipping;

namespace Shared.Data.Seeders
{
    public static class SeedShipping
    {
        public static async Task SeedAsync(AppDbContext _dbContext)
        {
            if (await _dbContext.ShippingMethods.AnyAsync())
                return;

            await _dbContext.ShippingMethods.AddRangeAsync(
            [
                new ShippingMethod
                {
                    Id = 1,
                    Code = "STANDARD",
                    Name = "Giao hàng tiêu chuẩn",
                    Description = "Giao hàng tiêu chuẩn",
                    ShippingFee = 30000,
                    EstimatedMinDays = 3,
                    EstimatedMaxDays = 5,
                    IsActive = true,
                    DisplayOrder = 1,
                    CreatedAt = DateTime.UtcNow
                },
                new ShippingMethod
                {
                    Id = 2,
                    Code = "EXPRESS",
                    Name = "Giao hàng nhanh",
                    Description = "Giao hàng nhanh",
                    ShippingFee = 50000,
                    EstimatedMinDays = 1,
                    EstimatedMaxDays = 2,
                    IsActive = true,
                    DisplayOrder = 2,
                    CreatedAt = DateTime.UtcNow
                }
            ]);

            await _dbContext.SaveChangesAsync();
        }
    }
}
