using Microsoft.EntityFrameworkCore;
using Shared.Data.Context;
using Shared.Data.Entities.Shipping;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Seeders
{
    public static class SeedShippinngFee
    {
        private sealed record ZoneSeed(
            string Code,
            string Name,
            string[] ProvinceCodes,
            decimal[] Fees);

        private static readonly (int From, int To)[] WeightRanges =
        [
            (0, 2000),
        (2001, 3000),
        (3001, 4000),
        (4001, 5000),
        (5001, 6000),
        (6001, 7000),
        (7001, 8000),
        (8001, 9000),
        (9001, 10000)
        ];

        private static readonly ZoneSeed[] Zones =
        [
            new(
            "HCM",
            "TP. Hồ Chí Minh",
            ["79"],
            [18000, 22000, 26000, 30000, 35000,
             40000, 45000, 50000, 55000]),

        new(
            "SOUTH",
            "Miền Nam",
            ["75", "80", "82", "86", "91", "92", "96"],
            [22000, 26000, 30000, 34000, 39000,
             44000, 49000, 54000, 59000]),

        new(
            "CENTRAL",
            "Miền Trung",
            ["38", "40", "42", "44", "46", "48",
             "51", "52", "56", "66", "68"],
            [32000, 36000, 40000, 44000, 49000,
             54000, 59000, 64000, 69000]),

        new(
            "NORTH",
            "Miền Bắc",
            ["01", "04", "08", "11", "12", "14", "15",
             "19", "20", "22", "24", "25", "31", "33", "37"],
            [40000, 44000, 48000, 52000, 57000,
             62000, 67000, 72000, 77000])
        ];

        public static async Task SeedAsync(
            AppDbContext dbContext,
            CancellationToken cancellationToken = default)
        {
            // 1. Seed Zones
            var zoneIds = new Dictionary<string, int>();

            foreach (var seed in Zones)
            {
                var zone = await dbContext.ShippingZones
                    .FirstOrDefaultAsync(
                        x => x.Code == seed.Code,
                        cancellationToken);

                if (zone == null)
                {
                    zone = new ShippingZone
                    {
                        Code = seed.Code,
                        Name = seed.Name,
                        IsActive = true
                    };

                    dbContext.ShippingZones.Add(zone);
                }
                else
                {
                    zone.Name = seed.Name;
                }

                zoneIds[seed.Code] = zone.Id;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Đọc lại Id sau khi insert
            foreach (var seed in Zones)
            {
                var zoneId = await dbContext.ShippingZones
                    .Where(x => x.Code == seed.Code)
                    .Select(x => x.Id)
                    .SingleAsync(cancellationToken);

                zoneIds[seed.Code] = zoneId;
            }

            // 2. Seed Province mapping
            foreach (var seed in Zones)
            {
                var zoneId = zoneIds[seed.Code];

                foreach (var provinceCode in seed.ProvinceCodes)
                {
                    var mapping = await dbContext.ShippingZoneProvinces
                        .FirstOrDefaultAsync(
                            x => x.ProvinceCode == provinceCode,
                            cancellationToken);

                    if (mapping == null)
                    {
                        dbContext.ShippingZoneProvinces.Add(
                            new ShippingZoneProvince
                            {
                                ShippingZoneId = zoneId,
                                ProvinceCode = provinceCode
                            });
                    }
                    else
                    {
                        mapping.ShippingZoneId = zoneId;
                    }
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            var shippingMethods = await dbContext.ShippingMethods
    .Where(x => x.IsActive)
    .ToDictionaryAsync(
        x => x.Code,
        x => x.Id,
        StringComparer.OrdinalIgnoreCase,
        cancellationToken);
            if (!shippingMethods.TryGetValue("STANDARD", out var standardMethodId))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình phương thức vận chuyển STANDARD.");
            }

            if (!shippingMethods.TryGetValue("EXPRESS", out var expressMethodId))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình phương thức vận chuyển EXPRESS.");
            }
            // 3. Seed STANDARD Shipping Rates
            foreach (var seed in Zones)
            {
                var zoneId = zoneIds[seed.Code];

                for (var i = 0; i < WeightRanges.Length; i++)
                {
                    var range = WeightRanges[i];

                    var exists = await dbContext.ShippingRates
                        .AnyAsync(
                            x => x.ShippingZoneId == zoneId
                                 && x.ShippingMethodId == standardMethodId
                                 && x.FromWeightGram == range.From
                                 && x.ToWeightGram == range.To,
                            cancellationToken);

                    if (exists)
                        continue;

                    dbContext.ShippingRates.Add(new ShippingRate
                    {
                        ShippingZoneId = zoneId,
                        ShippingMethodId = standardMethodId,
                        FromWeightGram = range.From,
                        ToWeightGram = range.To,
                        Fee = seed.Fees[i]
                    });
                }
            }

            // 4. Seed EXPRESS Shipping Rates - chỉ HCM
            var hcmZoneId = zoneIds["HCM"];

            var expressRates = new[]
            {
    (From: 0, To: 2000, Fee: 35000m),
    (From: 2001, To: 5000, Fee: 56000m),
    (From: 5001, To: 10000, Fee: 86000m)
};

            foreach (var rate in expressRates)
            {
                var exists = await dbContext.ShippingRates
                    .AnyAsync(
                        x => x.ShippingZoneId == hcmZoneId
                             && x.ShippingMethodId == expressMethodId
                             && x.FromWeightGram == rate.From
                             && x.ToWeightGram == rate.To,
                        cancellationToken);

                if (exists)
                    continue;

                dbContext.ShippingRates.Add(new ShippingRate
                {
                    ShippingZoneId = hcmZoneId,
                    ShippingMethodId = expressMethodId,
                    FromWeightGram = rate.From,
                    ToWeightGram = rate.To,
                    Fee = rate.Fee
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
