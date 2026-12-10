
    'use strict';
    (() => {
        const content = document.getElementById('profile-content');

        if (!content) return;

        let currentRequest = null;
        let isRedirectingToLogin = false;

        const getTabButton = tab =>
            document.querySelector(`.account-menu[data-tab="${tab}"]`);

        const getTabFromUrl = () =>
            new URL(window.location.href).searchParams.get('tab') || 'personal';

        function setActiveTab(tab) {
            document.querySelectorAll('.account-menu[data-tab]').forEach(button => {
                const isActive = button.dataset.tab === tab;

                button.classList.toggle('active', isActive);

                button.classList.toggle('bg-[#F1F8EF]', isActive);
                button.classList.toggle('text-[#1F9345]', isActive);
                button.classList.toggle('font-semibold', isActive);

                button.classList.toggle('text-gray-600', !isActive);

                if (isActive) {
                    button.setAttribute('aria-current', 'page');
                } else {
                    button.removeAttribute('aria-current');
                }
            });
        }

        function showMessage(icon, title, text) {
            if (window.Swal) {
                return Swal.fire({
                    icon,
                    title,
                    text,
                    confirmButtonText: 'Đóng'
                });
            }

            alert(text);
        }

        function redirectToLogin() {
            if (isRedirectingToLogin) return;

            isRedirectingToLogin = true;

            showMessage(
                'warning',
                'Phiên đăng nhập đã hết hạn',
                'Vui lòng đăng nhập lại để tiếp tục sử dụng.'
            ).then(() => {
                window.location.href = '/account/login';
            });
        }

        async function handleResponse(response) {
            const authStatus = response.headers.get('X-Auth-Status');

            if (
                response.status === 401 ||
                authStatus === 'Expired' ||
                (response.redirected && response.url.includes('/account/login'))
            ) {
                redirectToLogin();
                return false;
            }

            if (response.status === 403) {
                await showMessage(
                    'error',
                    'Không có quyền truy cập',
                    'Bạn không có quyền thực hiện thao tác này.'
                );
                return false;
            }

            if (response.status === 404) {
                await showMessage(
                    'error',
                    'Không tìm thấy nội dung',
                    'Nội dung bạn yêu cầu không tồn tại hoặc đã bị thay đổi.'
                );
                return false;
            }

            if (!response.ok) {
                await showMessage(
                    'error',
                    'Có lỗi xảy ra',
                    'Không thể xử lý yêu cầu. Vui lòng thử lại sau.'
                );
                return false;
            }

            return true;
        }

        function updateUrl(tab, pushState = true) {
            const url = new URL(window.location.href);
            url.searchParams.set('tab', tab);

            if (pushState) {
                window.history.pushState({ tab }, '', url);
            } else {
                window.history.replaceState({ tab }, '', url);
            }
        }

        async function loadProfileTab(tab, options = {}) {
            const {
                pushState = true,
                url: customUrl = null
            } = options;

            const button = getTabButton(tab);
            const url = customUrl || button?.dataset.url;

            if (!url) {
                await showMessage(
                    'error',
                    'Không thể tải nội dung',
                    'Không tìm thấy đường dẫn của tab này.'
                );
                return;
            }

            // Không tải lại nếu tab hiện tại đã được tải thành công.
            if (
                !customUrl &&
                content.dataset.currentTab === tab &&
                content.innerHTML.trim() !== ''
            ) {
                setActiveTab(tab);

                if (pushState) {
                    updateUrl(tab);
                }

                return;
            }

            // Hủy request tải tab trước đó nếu người dùng chuyển tab liên tục.
            currentRequest?.abort();

            const controller = new AbortController();
            currentRequest = controller;

            content.setAttribute('aria-busy', 'true');

            try {
                const response = await fetch(url, {
                    method: 'GET',
                    credentials: 'same-origin',
                    signal: controller.signal,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const valid = await handleResponse(response);

                if (!valid) return;

                const html = await response.text();

                if (!html.trim()) {
                    throw new Error('Máy chủ không trả về nội dung hợp lệ.');
                }

                content.innerHTML = html;
                content.dataset.currentTab = tab;

                setActiveTab(tab);

                if (pushState) {
                    if (customUrl) {
                        window.history.pushState({
                            tab,
                            detail: false
                        }, '', url);
                    } else {
                        updateUrl(tab);
                    }
                }

                initializeProfileForm(content);
            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Profile tab error:', error);

                await showMessage(
                    'error',
                    'Không thể tải nội dung',
                    error.message || 'Vui lòng kiểm tra kết nối và thử lại.'
                );
            } finally {
                if (currentRequest === controller) {
                    currentRequest = null;
                    content.removeAttribute('aria-busy');
                }
            }
        }

        function initializeProfileForm(container) {
            // Khởi tạo lại jQuery Unobtrusive Validation sau khi thay partial.
            if (
                window.jQuery &&
                jQuery.validator &&
                jQuery.validator.unobtrusive
            ) {
                const forms = container.querySelectorAll('form');

                forms.forEach(form => {
                    const $form = $(form);

                    $form.removeData('validator');
                    $form.removeData('unobtrusiveValidation');

                    $.validator.unobtrusive.parse($form);
                });
            }

            const paymentForm = container.querySelector('#changePaymentMethodForm');

            if (paymentForm) {
                const select = paymentForm.querySelector('[name="paymentMethodId"]');
                const button = paymentForm.querySelector('button[type="submit"]');

                if (select && button) {
                    const currentPaymentMethodId = select.value;

                    const updateButtonState = () => {
                        button.disabled = select.value === currentPaymentMethodId;
                    };

                    select.addEventListener('change', updateButtonState);

                    updateButtonState();
                }
            }
        }

        async function loadProfileDetail(url, pushState = true) {
            currentRequest?.abort();

            const controller = new AbortController();
            currentRequest = controller;

            content.setAttribute('aria-busy', 'true');

            try {
                const response = await fetch(url, {
                    method: 'GET',
                    credentials: 'same-origin',
                    signal: controller.signal,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const valid = await handleResponse(response);

                if (!valid) return;

                const html = await response.text();

                if (!html.trim()) {
                    throw new Error('Máy chủ không trả về nội dung hợp lệ.');
                }

                content.innerHTML = html;

                // Giữ nguyên tab Orders.
                setActiveTab('orders');

                // Lưu URL chi tiết để hỗ trợ Back/Forward.
                if (pushState) {
                    window.history.pushState({
                        tab: 'orders',
                        detail: true
                    }, '', url);
                }

                initializeProfileForm(content);
            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Order detail error:', error);

                await showMessage(
                    'error',
                    'Không thể tải chi tiết đơn hàng',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                if (currentRequest === controller) {
                    currentRequest = null;
                    content.removeAttribute('aria-busy');
                }
            }
        }
        document.addEventListener('click', function (e) {
            const link = e.target.closest('#profile-content a[data-profile-ajax]');

            if (!link) return;

            e.preventDefault();

            loadProfileDetail(link.href);
        });
        document.addEventListener('click', function (e) {
            const link = e.target.closest('#profile-content a[data-profile-back]');

            if (!link) return;

            e.preventDefault();

            loadProfileTab('orders', {
                url: link.href
            });
        });
        document.addEventListener('submit', async function (e) {
            const form = e.target.closest('#changePaymentMethodForm');

            if (!form) return;

            e.preventDefault();
            e.stopPropagation();

            const button = form.querySelector('button[type="submit"]');
            const select = form.querySelector('[name="paymentMethodId"]');

            if (button.disabled) return;

            const formData = new FormData(form);
            const selectedOption = select.options[select.selectedIndex];

            button.disabled = true;

            const oldButtonHtml = button.innerHTML;

            button.innerHTML = `
        <i class="ph ph-spinner-gap animate-spin text-lg"></i>
        Đang cập nhật...
    `;

            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    },
                    credentials: 'same-origin',
                    body: formData
                });

                if (response.status === 401 ||
                    response.headers.get('X-Auth-Status') === 'Expired') {
                    redirectToLogin();
                    return;
                }

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(result.message || 'Không thể đổi phương thức thanh toán.');
                }

                // Cập nhật tên phương thức
                const methodName = document.getElementById('currentPaymentMethod');

                if (methodName) {
                    methodName.textContent = result.paymentMethod.name;
                }

                // Cập nhật nút thanh toán
                const actionContainer = content.querySelector('#paymentActionContainer');

                if (actionContainer) {
                    const paymentCode = (result.paymentMethod.code || '')
                        .trim()
                        .toUpperCase();

                    const canPay = ['VNPAY', 'BANK_TRANSFER'].includes(paymentCode);
                    const retryUrl = form.dataset.retryUrl;

                    if (canPay && retryUrl) {
                        actionContainer.innerHTML = `
            <div class="mt-4 rounded-xl border border-blue-100 bg-blue-50/60 p-4 sm:p-5">
                <div class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                    <div class="flex items-start gap-3">
                        <div class="flex size-10 shrink-0 items-center justify-center rounded-xl bg-white text-blue-600 shadow-sm">
                            <i class="ph ph-credit-card text-xl"></i>
                        </div>

                        <div>
                            <h4 class="text-sm font-bold text-gray-900">
                                Đơn hàng chưa được thanh toán
                            </h4>
                            <p class="mt-1 text-xs leading-5 text-gray-500">
                                Hoàn tất thanh toán để xác nhận giao dịch cho đơn hàng.
                            </p>
                        </div>
                    </div>

                    <a href="${retryUrl}"
                       class="inline-flex h-11 shrink-0 items-center justify-center gap-2 rounded-xl bg-blue-600 px-5 text-sm font-bold text-white transition hover:bg-blue-700">
                        <i class="ph ph-lock-key text-lg"></i>
                        Thanh toán ngay
                    </a>
                </div>
            </div>
        `;
                    } else {
                        actionContainer.innerHTML = '';
                    }
                }

                // Cập nhật tên phương thức hiện tại
                const currentOption = select.options[select.selectedIndex];

                if (currentOption) {
                    // Không cần thay đổi option vì select đã có giá trị mới.
                }

                await Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: result.message,
                    confirmButtonColor: '#1F9345'
                });

            } catch (error) {
                await Swal.fire({
                    icon: 'error',
                    title: 'Không thể cập nhật',
                    text: error.message || 'Đã xảy ra lỗi.',
                    confirmButtonColor: '#1F9345'
                });
            } finally {
                button.disabled = false;
                button.innerHTML = oldButtonHtml;
            }
        }, true);
        // Điều hướng giữa các tab.
        document.addEventListener('click', function (e) {
            const button = e.target.closest(
                '.account-menu[data-tab][data-url]'
            );

            if (!button) return;

            e.preventDefault();

            loadProfileTab(button.dataset.tab);
        });

        // Submit các form nằm trong profile-content bằng Fetch.
        document.addEventListener('submit', async function (e) {
            const form = e.target.closest('#profile-content form');

            if (!form) return;

            e.preventDefault();

            if (form.dataset.submitting === 'true') return;

            form.dataset.submitting = 'true';

            const submitButton = form.querySelector('[type="submit"]');
            const originalButtonHtml = submitButton?.innerHTML;

            if (submitButton) {
                submitButton.disabled = true;
                submitButton.innerHTML = 'Đang xử lý...';
            }

            try {
                const response = await fetch(form.action || window.location.href, {
                    method: (form.method || 'POST').toUpperCase(),
                    body: new FormData(form),
                    credentials: 'same-origin',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const valid = await handleResponse(response);

                if (!valid) return;

                // Đổi mật khẩu thành công: server trả URL đăng nhập trong header.
                const redirectUrl = response.headers.get('X-Redirect-Url');

                if (redirectUrl) {
                    window.location.href = redirectUrl;
                    return;
                }

                const html = await response.text();

                if (!html.trim()) {
                    throw new Error('Máy chủ không trả về nội dung hợp lệ.');
                }

                content.innerHTML = html;
                delete content.dataset.currentTab;
                initializeProfileForm(content);
            } catch (error) {
                console.error('Profile form error:', error);

                await showMessage(
                    'error',
                    'Không thể xử lý yêu cầu',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                // Không can thiệp nút nếu form đã bị thay thế bởi partial mới.
                if (form.isConnected) {
                    form.dataset.submitting = 'false';

                    if (submitButton?.isConnected) {
                        submitButton.disabled = false;
                        submitButton.innerHTML = originalButtonHtml;
                    }
                }
            }
        });

        // Quay lại / tiến tới bằng nút Back, Forward của trình duyệt.
        window.addEventListener('popstate', function () {
            const state = window.history.state;
            const tab = getTabFromUrl();

            if (state?.detail) {
                loadProfileDetail(window.location.href, false);
                return;
            }

            loadProfileTab(tab, {
                pushState: false,
                url: null
            });
        });

        // Tải tab ban đầu.
        document.addEventListener('DOMContentLoaded', function () {
            const initialTab = content.dataset.initialTab || getTabFromUrl();
            const initialUrl = content.dataset.initialUrl;

            setActiveTab(initialTab);

            loadProfileTab(initialTab, {
                pushState: false,
                url: initialUrl
            });
        });
    })();