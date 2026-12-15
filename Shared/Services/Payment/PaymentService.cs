using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.Data.Context;
using Shared.Data.Entities.Payment;
using Shared.DTOs.Payment;
using Shared.Enums;
using Shared.Interfaces.Payment;
using Shared.Responses;
using Shared.AppSetting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Services.Payment
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _dbContext;
        private readonly IVnPayService _vnPayService;
        private readonly AppSettings _appSettings;

        public PaymentService(AppDbContext dbContext, IVnPayService vnPayService, IOptions<AppSettings> appSettings)
        {
            _dbContext = dbContext;
            _vnPayService = vnPayService;
            _appSettings = appSettings.Value;
        }

        public async Task<PaymentResultViewModel?> GetResultAsync(
            string orderCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return null;

            orderCode = orderCode.Trim();

            var order = await _dbContext.Orders
                .AsNoTracking()
                .Include(x => x.Payments)
                    .ThenInclude(x => x.PaymentMethod)
                .Include(x => x.Payments)
                    .ThenInclude(x => x.Transactions)
                .FirstOrDefaultAsync(
                    x => x.OrderCode == orderCode && !x.IsDeleted,
                    cancellationToken);

            if (order == null)
                return null;

            var payment = order.Payments
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            if (payment == null)
                return null;

            var status = payment.Status.ToString();

            var model = new PaymentResultViewModel
            {
                OrderCode = order.OrderCode,
                TransactionCode = payment.TransactionCode,
                PaymentMethod = payment.PaymentMethod?.Name ?? string.Empty,
                Amount = payment.Amount,
                PaidAt = payment.PaidAt,
                ReturnUrl = $"/order/details/{order.OrderCode}"
            };

            switch (status)
            {
                case nameof(PaymentStatus.Paid):
                    model.Result = "Success";
                    model.Title = "Thanh toán thành công";
                    model.Message = "Đơn hàng của bạn đã được thanh toán thành công.";
                    break;

                case nameof(PaymentStatus.Failed):
                    model.Result = "Failed";
                    model.Title = "Thanh toán thất bại";
                    model.Message = "Giao dịch không thành công. Bạn có thể thử thanh toán lại.";
                    break;

                case nameof(PaymentStatus.Cancelled):
                    model.Result = "Failed";
                    model.Title = "Giao dịch đã bị hủy";
                    model.Message = "Giao dịch thanh toán đã bị hủy.";
                    break;

                default:
                    model.Result = "Pending";
                    model.Title = "Đang chờ thanh toán";
                    model.Message = "Hệ thống chưa nhận được xác nhận thanh toán.";
                    break;
            }

            return model;
        }

        public async Task<RetryPaymentViewModel?> GetRetryInfoAsync(
    string orderCode,
    string userId,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            orderCode = orderCode.Trim();

            var order = await _dbContext.Orders
                .AsNoTracking()
                .Include(x => x.Payments)
                    .ThenInclude(x => x.PaymentMethod)
                .FirstOrDefaultAsync(
                    x => x.OrderCode == orderCode &&
                         x.UserId == userId &&
                         !x.IsDeleted,
                    cancellationToken);

            if (order == null ||
                order.Status == OrderStatus.Cancelled ||
                order.Status == OrderStatus.Completed)
            {
                return null;
            }

            var payment = order.Payments
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            if (payment == null ||
                (payment.Status != PaymentStatus.Pending &&
                 payment.Status != PaymentStatus.Failed))
            {
                return null;
            }

            var paymentMethod = payment.PaymentMethod;

            if (paymentMethod == null)
                return null;

            var orderStatus = order.Status.ToString();
            var paymentStatus = payment.Status.ToString();

            var model = new RetryPaymentViewModel
            {
                OrderCode = order.OrderCode,
                OrderCreatedAt = order.CreatedAt,
                OrderStatus = orderStatus,
                OrderStatusLabel = GetOrderStatusLabel(orderStatus),

                TotalAmount = payment.Amount,

                PaymentStatus = paymentStatus,
                PaymentStatusLabel = GetPaymentStatusLabel(paymentStatus),

                PaymentMethod = paymentMethod.Code,
                PaymentMethodLabel = paymentMethod.Name,
                SelectedPaymentMethod = paymentMethod.Code,
                IsVnPay = string.Equals(
        paymentMethod.Code,
        _appSettings.Payment.VnPayCode,
        StringComparison.OrdinalIgnoreCase),

                IsBankTransfer = string.Equals(
        paymentMethod.Code,
        _appSettings.Payment.BankTransferCode,
        StringComparison.OrdinalIgnoreCase),
                PaymentMethods =
                [
                    new RetryPaymentMethodViewModel
            {
                Code = paymentMethod.Code,
                Name = paymentMethod.Name,
                Description = paymentMethod.Description ?? string.Empty,
                Icon = "ph ph-credit-card"
            }
                ]
            };

            if (model.IsBankTransfer)
            {
                model.TransferInfo = await GetTransferInfoAsync(
                    orderCode,
                    userId,
                    cancellationToken);
            }

            return model;
        }

        public async Task<ServiceResult<string>> RetryAsync(
     string orderCode,
     string userId,
     CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode) ||
                string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<string>.Fail(
                    "Thông tin đơn hàng không hợp lệ.");
            }

            orderCode = orderCode.Trim();

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var order = await _dbContext.Orders
                    .Include(x => x.Payments)
                        .ThenInclude(x => x.PaymentMethod)
                    .Include(x => x.Payments)
                        .ThenInclude(x => x.Transactions)
                    .FirstOrDefaultAsync(
                        x => x.OrderCode == orderCode &&
                             x.UserId == userId &&
                             !x.IsDeleted,
                        cancellationToken);

                if (order == null)
                {
                    return ServiceResult<string>.Fail(
                        "Không tìm thấy đơn hàng.");
                }

                if (order.Status == OrderStatus.Cancelled ||
                    order.Status == OrderStatus.Completed)
                {
                    return ServiceResult<string>.Fail(
                        "Đơn hàng không thể thanh toán lại.");
                }

                var payment = order.Payments
                    .OrderByDescending(x => x.CreatedAt)
                    .FirstOrDefault();

                if (payment == null)
                {
                    return ServiceResult<string>.Fail(
                        "Không tìm thấy thông tin thanh toán.");
                }

                var oldStatus = payment.Status;

                if (oldStatus == PaymentStatus.Paid)
                {
                    return ServiceResult<string>.Fail(
                        "Đơn hàng đã được thanh toán.");
                }

                if (oldStatus == PaymentStatus.Processing)
                {
                    return ServiceResult<string>.Fail(
                        "Giao dịch đang được xử lý. Vui lòng chờ kết quả.");
                }

                if (oldStatus != PaymentStatus.Pending &&
                    oldStatus != PaymentStatus.Failed)
                {
                    return ServiceResult<string>.Fail(
                        "Không thể thanh toán lại đơn hàng này.");
                }

                var paymentMethod = payment.PaymentMethod;

                if (paymentMethod == null)
                {
                    return ServiceResult<string>.Fail(
                        "Không tìm thấy phương thức thanh toán.");
                }

                if (!paymentMethod.IsActive)
                {
                    return ServiceResult<string>.Fail(
                        "Phương thức thanh toán đã ngừng hoạt động.");
                }

                if (!string.Equals(
                        paymentMethod.Code,
                        _appSettings.Payment.VnPayCode,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult<string>.Fail(
                        "Phương thức thanh toán này không hỗ trợ thanh toán trực tuyến tại đây.");
                }

                // Không tạo giao dịch mới nếu giao dịch trước vẫn đang chờ.
                var hasPendingTransaction = payment.Transactions.Any(x =>
     !x.IsSuccess &&
     string.Equals(
         x.Gateway,
         _appSettings.Payment.VnPayCode,
         StringComparison.OrdinalIgnoreCase));

                if (oldStatus == PaymentStatus.Pending &&
                    hasPendingTransaction)
                {
                    return ServiceResult<string>.Fail(
                        "Giao dịch trước đó vẫn đang chờ xử lý.");
                }

                var transactionCode = Guid.NewGuid().ToString("N");

                var paymentUrl = await _vnPayService.CreatePaymentUrlAsync(
                    order.OrderCode,
                    payment.Amount,
                    transactionCode,
                    cancellationToken);

                if (string.IsNullOrWhiteSpace(paymentUrl))
                {
                    return ServiceResult<string>.Fail(
                        "Không thể tạo đường dẫn thanh toán.");
                }

                var now = DateTime.UtcNow;

                payment.Status = PaymentStatus.Processing;
                payment.TransactionCode = transactionCode;

                payment.Transactions.Add(new PaymentTransaction
                {
                    TransactionId = transactionCode,
                    Gateway = _appSettings.Payment.VnPayCode,
                    IsSuccess = false,
                    CreatedAt = now
                });

                _dbContext.PaymentHistories.Add(new PaymentHistory
                {
                    OrderId = order.Id,
                    OldStatus = oldStatus,
                    NewStatus = PaymentStatus.Processing,
                    Note = "Khách hàng thực hiện thanh toán lại qua VNPay.",
                    CreatedBy = userId,
                    CreatedAt = now
                });

                await _dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return ServiceResult<string>.Success(paymentUrl);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<PaymentTransferViewModel?> GetTransferInfoAsync(
    string orderCode,
    string? userId,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return null;

            var payment = await _dbContext.Payments
                .AsNoTracking()
                .Include(x => x.Order)
                .Include(x => x.PaymentMethod)
                .FirstOrDefaultAsync(x =>
                    x.Order.OrderCode == orderCode.Trim() &&
                    !x.Order.IsDeleted &&
                    x.PaymentMethod.Code == _appSettings.Payment.BankTransferCode &&
                    (userId != null
                        ? x.Order.UserId == userId
                        : x.Order.UserId == null),
                    cancellationToken);

            if (payment == null)
                return null;

            var bank = _appSettings.Payment.BankTransfer;

            return new PaymentTransferViewModel
            {
                OrderCode = payment.Order.OrderCode,
                Amount = payment.Amount,
                PaymentStatus = payment.Status.ToString(),
                TransferContent = payment.Order.OrderCode,

                BankName = bank.BankName,
                BankCode = bank.BankCode,
                AccountNumber = bank.AccountNumber,
                AccountName = bank.AccountName
            };
        }

        private static string GetOrderStatusLabel(string status)
        {
            return status switch
            {
                nameof(OrderStatus.Pending) => "Chờ xác nhận",
                nameof(OrderStatus.Confirmed) => "Đã xác nhận",
                nameof(OrderStatus.Processing) => "Đang xử lý",
                nameof(OrderStatus.Shipping) => "Đang giao hàng",
                nameof(OrderStatus.Completed) => "Hoàn thành",
                nameof(OrderStatus.Cancelled) => "Đã hủy",
                _ => status
            };
        }

        private static string GetPaymentStatusLabel(string status)
        {
            return status switch
            {
                nameof(PaymentStatus.Pending) => "Chờ thanh toán",
                nameof(PaymentStatus.Processing) => "Đang xử lý",
                nameof(PaymentStatus.Paid) => "Đã thanh toán",
                nameof(PaymentStatus.Failed) => "Thanh toán thất bại",
                nameof(PaymentStatus.Cancelled) => "Đã hủy",
                nameof(PaymentStatus.Refunded) => "Đã hoàn tiền",
                nameof(PaymentStatus.PartiallyRefunded) => "Hoàn tiền một phần",
                _ => status
            };
        }
    }
}
