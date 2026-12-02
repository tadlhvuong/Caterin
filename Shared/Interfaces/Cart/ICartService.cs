using Shared.DTOs.Cart;
using Shared.Requests.Cart;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Cart
{
    public interface ICartService
    {
        // Lấy thông tin Variant để hiển thị giỏ hàng Guest
        Task<CartResult> GetGuestCartAsync(
     IEnumerable<GuestCartItemRequest> items,
     CancellationToken cancellationToken = default);

        // Lấy giỏ hàng Member
        Task<CartResult> GetCartAsync(
            string userId,
            CancellationToken cancellationToken = default);

        // Thêm Variant vào giỏ hàng Member
        Task<CartResult> AddAsync(
            string userId,
            AddToCartRequest request,
            CancellationToken cancellationToken = default);

        // Cập nhật số lượng Variant
        Task<CartResult> UpdateAsync(
            string userId,
            int variantId,
            UpdateCartItemRequest request,
            CancellationToken cancellationToken = default);

        // Xóa một Variant
        Task<CartResult> RemoveAsync(
            string userId,
            int variantId,
            CancellationToken cancellationToken = default);

        // Xóa toàn bộ giỏ hàng
        Task ClearAsync(
            string userId,
            CancellationToken cancellationToken = default);

        // Đồng bộ giỏ hàng Guest vào Member
        Task<CartResult> MergeAsync(
            string userId,
            MergeCartRequest request,
            CancellationToken cancellationToken = default);
    }
}
