
'use strict';

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('retryPaymentForm');

    if (!form) return;

    const submitButton = form.querySelector('button[type="submit"]');

    if (!submitButton) return;

    let isSubmitting = false;

    async function showMessage(options) {
        if (window.Swal) {
            return Swal.fire({
                confirmButtonColor: '#1F9345',
                ...options
            });
        }

        alert(options.text || options.title);
    }

    form.addEventListener('submit', async event => {
        event.preventDefault();

        if (isSubmitting || !form.reportValidity()) return;

        const originalHtml = submitButton.innerHTML;

        isSubmitting = true;
        submitButton.disabled = true;
        submitButton.innerHTML = `
            <i class="ph ph-spinner-gap animate-spin text-lg"></i>
            Đang xử lý...
        `;

        let redirected = false;

        try {
            const response = await fetch(form.action, {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                },
                body: new FormData(form)
            });

            const authStatus = response.headers.get('X-Auth-Status');

            if (response.status === 401 || authStatus === 'Expired') {
                await showMessage({
                    icon: 'warning',
                    title: 'Phiên đăng nhập đã hết hạn',
                    text: 'Vui lòng đăng nhập lại để tiếp tục.'
                });

                redirected = true;
                window.location.href = '/account/login';
                return;
            }

            const contentType = response.headers.get('content-type') || '';

            if (!contentType.includes('application/json')) {
                throw new Error('Phản hồi từ máy chủ không hợp lệ.');
            }

            const result = await response.json();

            if (!response.ok || !result.success) {
                await showMessage({
                    icon: 'error',
                    title: 'Không thể thanh toán',
                    text: result.message || 'Đã xảy ra lỗi. Vui lòng thử lại.'
                });

                return;
            }

            if (result.redirectUrl) {
                redirected = true;
                window.location.href = result.redirectUrl;
                return;
            }

            await showMessage({
                icon: 'success',
                title: 'Đã tạo yêu cầu thanh toán',
                text: result.message || 'Yêu cầu thanh toán đã được xử lý.'
            });

        } catch (error) {
            console.error('Retry payment error:', error);

            await showMessage({
                icon: 'error',
                title: 'Lỗi kết nối',
                text: error.message || 'Không thể kết nối đến máy chủ. Vui lòng thử lại.'
            });

        } finally {
            if (!redirected) {
                isSubmitting = false;
                submitButton.disabled = false;
                submitButton.innerHTML = originalHtml;
            }
        }
    });
});
