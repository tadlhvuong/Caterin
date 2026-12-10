using Microsoft.EntityFrameworkCore;
using Shared.Constants.Core;
using Shared.Data.Context;
using Shared.Data.Entities.Identity.Core;
using Shared.Data.Entities.Inventory;
using Shared.Data.Entities.Shipping;

namespace Shared.Data.Seeders
{
    public static class SeedPaymentMethod
    {
        public static async Task SeedAsync(AppDbContext _dbContext)
        {
            if (await _dbContext.PaymentMethods.AnyAsync())
                return;

            await _dbContext.PaymentMethods.AddRangeAsync(
            [
                new()
                {
                    Name = "Thanh toán khi nhận hàng",
                    Code = "COD",
                    Description = "Khách hàng thanh toán khi nhận hàng.",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Name = "Chuyển khoản ngân hàng",
                    Code = "BANK_TRANSFER",
                    Description = "Khách hàng chuyển khoản theo thông tin ngân hàng.",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                 new()
                {
                    Name = "Thanh toán qua VNPay",
                    Code = "VNPAY",
                    Description = " ",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Name = "Thanh toán qua MoMo",
                    Code = "MOMO",
                    Description = "Thanh toán trực tuyến qua ví điện tử MoMo.",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            ]);

            await _dbContext.SaveChangesAsync();
        }
    }
}
