using Shared.Requests.Checkout;
using Shared.Responses;
using Shared.Responses.Checkout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Interfaces.Checkout
{
    public interface ICheckoutPricingService
    {
        Task<ServiceResult<CheckoutPricingResponse>> CalculateAsync(string? userId, CheckoutPricingRequest request, CancellationToken cancellationToken = default);
    }
}
