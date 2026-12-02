using Shared.DTOs.Wishlist;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Wishlist
{
    public interface IWishlistService
    {
        Task<WishlistResult> GetAsync(
            CancellationToken cancellationToken = default);

        Task<WishlistMutationResult> AddAsync(
            int productId,
            CancellationToken cancellationToken = default);

        Task<WishlistMutationResult> RemoveAsync(
            int productId,
            CancellationToken cancellationToken = default);

        Task<bool> ContainsAsync(
            int productId,
            CancellationToken cancellationToken = default);

        Task<WishlistResult> MergeAsync(
            IEnumerable<int> productIds,
            CancellationToken cancellationToken = default);

        Task<int> ClearAsync(
             CancellationToken cancellationToken = default);
    }
}
