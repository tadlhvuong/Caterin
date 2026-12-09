using Microsoft.EntityFrameworkCore;
using Shared.Data.Context;
using Shared.Data.Entities.Marketing;

namespace Shared.Data.Seeders
{
    public static class SeedFlashSaleTimeSlot
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            if (await db.FlashSaleTimeSlots.AnyAsync())
                return;

            var flashSaleTimeSlots = new[]
            {
                new FlashSaleTimeSlot
                {
                    Id = 1,
                    Name = "Buổi sáng",
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(10, 0),
                    DisplayOrder = 1,
                    IsActive = true
                },
                new FlashSaleTimeSlot
                {
                    Id = 2,
                    Name = "Buổi trưa",
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(12, 0),
                    DisplayOrder = 2,
                    IsActive = true
                },
                new FlashSaleTimeSlot
                {
                    Id = 3,
                    Name = "Buổi chiều",
                    StartTime = new TimeOnly(14, 0),
                    EndTime = new TimeOnly(16, 0),
                    DisplayOrder = 3,
                    IsActive = true
                },
                new FlashSaleTimeSlot
                {
                    Id = 4,
                    Name = "Buổi tối",
                    StartTime = new TimeOnly(16, 0),
                    EndTime = new TimeOnly(18, 0),
                    DisplayOrder = 4,
                    IsActive = true
                },
                new FlashSaleTimeSlot
                {
                    Id = 5,
                    Name = "Khung giờ vàng",
                    StartTime = new TimeOnly(20, 0),
                    EndTime = new TimeOnly(22, 0),
                    DisplayOrder = 5,
                    IsActive = true
                }
            };

            db.FlashSaleTimeSlots.AddRange(flashSaleTimeSlots);

            await db.SaveChangesAsync();
        }
    }
}
