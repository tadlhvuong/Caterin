using Microsoft.EntityFrameworkCore;
using Shared.Data.Context;
using Shared.Data.Entities.Shipping;
using Shared.Interfaces.Shipping;
using Shared.Requests.Shipping;
using Shared.Responses;
using Shared.Responses.Shipping;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Shipping
{
    public sealed class ShippingAddressService : IShippingAddressService
    {
        private readonly AppDbContext _dbContext;

        public ShippingAddressService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // =========================================================
        // GET ALL
        // =========================================================

        public async Task<ServiceResult<List<ShippingAddressResponse>>> GetAllAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<List<ShippingAddressResponse>>
                    .Fail("Tài khoản không hợp lệ.");
            }

            var addresses = await _dbContext.ShippingAddresses
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.IsDefault)
                .ThenByDescending(x => x.CreatedAt)
                .Select(x => new ShippingAddressResponse
                {
                    Id = x.Id,
                    AddressName = x.AddressName,
                    RecipientName = x.RecipientName,
                    ProvinceCode = x.ProvinceCode,
                    WardCode = x.WardCode,
                    Phone = x.Phone,
                    Province = x.Province,
                    Ward = x.Ward,
                    AddressLine = x.AddressLine,
                    IsDefault = x.IsDefault,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<ShippingAddressResponse>>
                .Success(addresses);
        }

        // =========================================================
        // GET BY ID
        // =========================================================

        public async Task<ServiceResult<ShippingAddressResponse>> GetByIdAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<ShippingAddressResponse>
                    .Fail("Thông tin địa chỉ không hợp lệ.");
            }

            var address = await _dbContext.ShippingAddresses
                .AsNoTracking()
                .Where(x => x.Id == id && x.UserId == userId)
                .Select(x => new ShippingAddressResponse
                {
                    Id = x.Id,
                    AddressName = x.AddressName,
                    RecipientName = x.RecipientName,
                    Phone = x.Phone,
                    ProvinceCode = x.ProvinceCode,
                    WardCode = x.WardCode,
                    Province = x.Province,
                    Ward = x.Ward,
                    AddressLine = x.AddressLine,
                    IsDefault = x.IsDefault,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (address == null)
            {
                return ServiceResult<ShippingAddressResponse>
                    .Fail("Không tìm thấy địa chỉ giao hàng.");
            }

            return ServiceResult<ShippingAddressResponse>
                .Success(address);
        }

        // =========================================================
        // CREATE
        // =========================================================

        public async Task<ServiceResult<int>> CreateAsync(
            ShippingAddressCreateRequest request,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<int>.Fail(
                    "Tài khoản không hợp lệ.");
            }

            if (!IsValid(request.RecipientName, request.Phone,
                    request.Province, request.Ward, request.AddressLine))
            {
                return ServiceResult<int>.Fail(
                    "Vui lòng nhập đầy đủ thông tin địa chỉ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var hasAddress = await _dbContext.ShippingAddresses
                    .AnyAsync(x => x.UserId == userId, cancellationToken);

                var isDefault = request.IsDefault || !hasAddress;

                if (isDefault)
                {
                    await ClearDefaultAsync(
                        userId,
                        null,
                        cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                var now = DateTime.UtcNow;

                var address = new ShippingAddress
                {
                    UserId = userId,
                    AddressName = request.AddressName?.Trim(),
                    RecipientName = request.RecipientName.Trim(),
                    ProvinceCode = request.ProvinceCode,
                    WardCode = request.WardCode,
                    Phone = request.Phone.Trim(),
                    Province = request.Province.Trim(),
                    Ward = request.Ward.Trim(),
                    AddressLine = request.AddressLine.Trim(),
                    IsDefault = isDefault,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                _dbContext.ShippingAddresses.Add(address);

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<int>.Success(
                    address.Id,
                    "Thêm địa chỉ giao hàng thành công.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<int>.Fail(
                    "Không thể thêm địa chỉ giao hàng. Vui lòng thử lại.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =========================================================
        // UPDATE
        // =========================================================

        public async Task<ServiceResult> UpdateAsync(
            int id,
            ShippingAddressUpdateRequest request,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Fail(
                    "Thông tin địa chỉ không hợp lệ.");
            }

            if (!IsValid(request.RecipientName, request.Phone,
                    request.Province, request.Ward, request.AddressLine))
            {
                return ServiceResult.Fail(
                    "Vui lòng nhập đầy đủ thông tin địa chỉ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var address = await _dbContext.ShippingAddresses
                    .FirstOrDefaultAsync(
                        x => x.Id == id && x.UserId == userId,
                        cancellationToken);

                if (address == null)
                {
                    return ServiceResult.Fail(
                        "Không tìm thấy địa chỉ giao hàng.");
                }

                if (request.IsDefault && !address.IsDefault)
                {
                    await ClearDefaultAsync(
                        userId,
                        id,
                        cancellationToken);

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                address.RecipientName = request.RecipientName.Trim();
                address.AddressName = request.AddressName?.Trim();
                address.Phone = request.Phone.Trim();
                address.ProvinceCode = request.ProvinceCode.Trim();
                address.WardCode = request.WardCode.Trim();
                address.Province = request.Province.Trim();
                address.Ward = request.Ward.Trim();
                address.AddressLine = request.AddressLine.Trim();

                // Không cho phép bỏ mặc định nếu địa chỉ hiện tại
                // đang là địa chỉ mặc định duy nhất.
                address.IsDefault = address.IsDefault || request.IsDefault;

                address.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.SuccessMessage(
                    "Cập nhật địa chỉ giao hàng thành công.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult.Fail(
                    "Không thể cập nhật địa chỉ giao hàng. Vui lòng thử lại.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =========================================================
        // DELETE
        // =========================================================

        public async Task<ServiceResult> DeleteAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Fail(
                    "Thông tin địa chỉ không hợp lệ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var address = await _dbContext.ShippingAddresses
                    .FirstOrDefaultAsync(
                        x => x.Id == id && x.UserId == userId,
                        cancellationToken);

                if (address == null)
                {
                    return ServiceResult.Fail(
                        "Không tìm thấy địa chỉ giao hàng.");
                }

                ShippingAddress? nextDefault = null;

                if (address.IsDefault)
                {
                    nextDefault = await _dbContext.ShippingAddresses
                        .Where(x => x.UserId == userId && x.Id != id)
                        .OrderByDescending(x => x.CreatedAt)
                        .ThenByDescending(x => x.Id)
                        .FirstOrDefaultAsync(cancellationToken);
                }

                _dbContext.ShippingAddresses.Remove(address);

                // Xóa địa chỉ mặc định trước để tránh vi phạm
                // unique partial index khi chuyển mặc định.
                await _dbContext.SaveChangesAsync(cancellationToken);

                if (nextDefault != null)
                {
                    nextDefault.IsDefault = true;
                    nextDefault.UpdatedAt = DateTime.UtcNow;

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.SuccessMessage(
                    "Xóa địa chỉ giao hàng thành công.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult.Fail(
                    "Không thể xóa địa chỉ giao hàng. Vui lòng thử lại.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =========================================================
        // SET DEFAULT
        // =========================================================

        public async Task<ServiceResult> SetDefaultAsync(
            int id,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Fail(
                    "Thông tin địa chỉ không hợp lệ.");
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var address = await _dbContext.ShippingAddresses
                    .FirstOrDefaultAsync(
                        x => x.Id == id && x.UserId == userId,
                        cancellationToken);

                if (address == null)
                {
                    return ServiceResult.Fail(
                        "Không tìm thấy địa chỉ giao hàng.");
                }

                if (address.IsDefault)
                {
                    await transaction.CommitAsync(cancellationToken);

                    return ServiceResult.SuccessMessage(
                        "Địa chỉ này đã là địa chỉ mặc định.");
                }

                await ClearDefaultAsync(
                    userId,
                    id,
                    cancellationToken);

                // Lưu trạng thái bỏ mặc định trước.
                await _dbContext.SaveChangesAsync(cancellationToken);

                address.IsDefault = true;
                address.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult.SuccessMessage(
                    "Đã đặt địa chỉ mặc định thành công.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult.Fail(
                    "Không thể đặt địa chỉ mặc định. Vui lòng thử lại.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =========================================================
        // PRIVATE HELPERS
        // =========================================================

        private async Task ClearDefaultAsync(
            string userId,
            int? exceptId,
            CancellationToken cancellationToken)
        {
            var defaults = await _dbContext.ShippingAddresses
                .Where(x =>
                    x.UserId == userId &&
                    x.IsDefault &&
                    (exceptId == null || x.Id != exceptId.Value))
                .ToListAsync(cancellationToken);

            foreach (var address in defaults)
            {
                address.IsDefault = false;
                address.UpdatedAt = DateTime.UtcNow;
            }
        }

        private static bool IsValid(
            string? recipientName,
            string? phone,
            string? province,
            string? ward,
            string? addressLine)
        {
            return
                !string.IsNullOrWhiteSpace(recipientName) &&
                !string.IsNullOrWhiteSpace(phone) &&
                !string.IsNullOrWhiteSpace(province) &&
                !string.IsNullOrWhiteSpace(ward) &&
                !string.IsNullOrWhiteSpace(addressLine);
        }
    }
}
