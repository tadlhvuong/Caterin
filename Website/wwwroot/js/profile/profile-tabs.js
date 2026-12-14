'use strict';

(() => {
    const content = document.getElementById('profile-content');

    if (!content) return;

    const Profile = {
        state: {
            currentRequest: null,
            isRedirectingToLogin: false
        },

        init() {
            this.bindEvents();
            this.loadInitialTab();
        },

        // =====================================================
        // COMMON
        // =====================================================

        getTabButton(tab) {
            return document.querySelector(
                `.account-menu[data-tab="${tab}"]`
            );
        },

        getTabFromUrl() {
            return new URL(window.location.href)
                .searchParams.get('tab') || 'personal';
        },

        showMessage(icon, title, text) {
            if (window.Swal) {
                return Swal.fire({
                    icon,
                    title,
                    text,
                    confirmButtonText: 'Đóng',
                    confirmButtonColor: '#1F9345'
                });
            }

            alert(text);

            return Promise.resolve();
        },

        async redirectToLogin() {
            if (this.state.isRedirectingToLogin) return;

            this.state.isRedirectingToLogin = true;

            await this.showMessage(
                'warning',
                'Phiên đăng nhập đã hết hạn',
                'Vui lòng đăng nhập lại để tiếp tục sử dụng.'
            );

            window.location.href = '/account/login';
        },

        async handleResponse(response) {
            const authStatus = response.headers.get('X-Auth-Status');

            if (
                response.status === 401 ||
                authStatus === 'Expired' ||
                (
                    response.redirected &&
                    response.url.includes('/account/login')
                )
            ) {
                await this.redirectToLogin();
                return false;
            }

            if (response.status === 403) {
                await this.showMessage(
                    'error',
                    'Không có quyền truy cập',
                    'Bạn không có quyền thực hiện thao tác này.'
                );

                return false;
            }

            if (response.status === 404) {
                await this.showMessage(
                    'error',
                    'Không tìm thấy nội dung',
                    'Nội dung bạn yêu cầu không tồn tại hoặc đã bị thay đổi.'
                );

                return false;
            }

            if (!response.ok) {
                await this.showMessage(
                    'error',
                    'Có lỗi xảy ra',
                    'Không thể xử lý yêu cầu. Vui lòng thử lại sau.'
                );

                return false;
            }

            return true;
        },

        async readHtmlResponse(response) {
            const valid = await this.handleResponse(response);

            if (!valid) return null;

            const html = await response.text();

            if (!html.trim()) {
                throw new Error(
                    'Máy chủ không trả về nội dung hợp lệ.'
                );
            }

            return html;
        },

        createController() {
            this.state.currentRequest?.abort();

            const controller = new AbortController();

            this.state.currentRequest = controller;

            content.setAttribute('aria-busy', 'true');

            return controller;
        },

        finishRequest(controller) {
            if (this.state.currentRequest !== controller) return;

            this.state.currentRequest = null;

            content.removeAttribute('aria-busy');
        },

        setActiveTab(tab) {
            document
                .querySelectorAll('.account-menu[data-tab]')
                .forEach(button => {
                    const isActive = button.dataset.tab === tab;

                    button.classList.toggle('active', isActive);
                    button.classList.toggle(
                        'bg-[#F1F8EF]',
                        isActive
                    );
                    button.classList.toggle(
                        'text-[#1F9345]',
                        isActive
                    );
                    button.classList.toggle(
                        'font-semibold',
                        isActive
                    );
                    button.classList.toggle(
                        'text-gray-600',
                        !isActive
                    );

                    if (isActive) {
                        button.setAttribute('aria-current', 'page');
                    } else {
                        button.removeAttribute('aria-current');
                    }
                });
        },

        updateUrl(tab, pushState = true) {
            const url = new URL(window.location.href);

            url.searchParams.set('tab', tab);

            if (pushState) {
                window.history.pushState(
                    { tab, detail: false },
                    '',
                    url
                );
            } else {
                window.history.replaceState(
                    { tab, detail: false },
                    '',
                    url
                );
            }
        },

        // =====================================================
        // PROFILE CONTENT
        // =====================================================

        async loadProfileTab(tab, options = {}) {
            const {
                pushState = true,
                url: customUrl = null
            } = options;

            const button = this.getTabButton(tab);
            const url = customUrl || button?.dataset.url;

            if (!url) {
                await this.showMessage(
                    'error',
                    'Không thể tải nội dung',
                    'Không tìm thấy đường dẫn của tab này.'
                );

                return;
            }

            // Chỉ dùng cache khi nội dung hiện tại thực sự là tab.
            if (
                !customUrl &&
                content.dataset.currentView === 'tab' &&
                content.dataset.currentTab === tab &&
                content.innerHTML.trim() !== ''
            ) {
                this.setActiveTab(tab);

                if (pushState) {
                    this.updateUrl(tab);
                }

                return;
            }

            const controller = this.createController();

            try {
                const response = await fetch(url, {
                    method: 'GET',
                    credentials: 'same-origin',
                    signal: controller.signal,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const html = await this.readHtmlResponse(response);

                if (html === null) return;

                if (controller.signal.aborted) return;

                content.innerHTML = html;

                content.dataset.currentView = 'tab';
                content.dataset.currentTab = tab;

                this.setActiveTab(tab);

                if (pushState) {
                    this.updateUrl(tab);
                }

                this.initializeProfileForm(content);

            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Profile tab error:', error);

                await this.showMessage(
                    'error',
                    'Không thể tải nội dung',
                    error.message || 'Vui lòng kiểm tra kết nối và thử lại.'
                );
            } finally {
                this.finishRequest(controller);
            }
        },

        async loadProfileDetail(url, pushState = true) {
            const controller = this.createController();

            try {
                const response = await fetch(url, {
                    method: 'GET',
                    credentials: 'same-origin',
                    signal: controller.signal,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const html = await this.readHtmlResponse(response);

                if (html === null) return;

                if (controller.signal.aborted) return;

                content.innerHTML = html;

                content.dataset.currentView = 'detail';
                delete content.dataset.currentTab;

                this.setActiveTab('orders');

                if (pushState) {
                    window.history.pushState(
                        {
                            tab: 'orders',
                            detail: true
                        },
                        '',
                        url
                    );
                }

                this.initializeProfileForm(content);

            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Order detail error:', error);

                await this.showMessage(
                    'error',
                    'Không thể tải chi tiết đơn hàng',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                this.finishRequest(controller);
            }
        },

        // =====================================================
        // FORM INITIALIZATION
        // =====================================================

        initializeProfileForm(container) {
            // Khởi tạo lại jQuery Unobtrusive Validation.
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

            this.initializePaymentForm(container);
        },

        initializePaymentForm(container) {
            const form = container.querySelector(
                '#changePaymentMethodForm'
            );

            if (!form) return;

            const select = form.querySelector(
                '[name="paymentMethodId"]'
            );

            const button = form.querySelector(
                'button[type="submit"]'
            );

            if (!select || !button) return;

            // Lưu giá trị phương thức hiện tại.
            select.dataset.currentPaymentMethodId = select.value;

            const updateButtonState = () => {
                button.disabled =
                    select.value === select.dataset.currentPaymentMethodId;
            };

            select.addEventListener('change', updateButtonState);

            updateButtonState();
        },

        // =====================================================
        // PAYMENT METHOD
        // =====================================================

        async submitPaymentMethodForm(form) {
            const button = form.querySelector(
                'button[type="submit"]'
            );

            const select = form.querySelector(
                '[name="paymentMethodId"]'
            );

            if (!button || !select || button.disabled) return;

            const formData = new FormData(form);
            const oldButtonHtml = button.innerHTML;

            button.disabled = true;

            button.innerHTML = `
    < i class="ph ph-spinner-gap animate-spin text-lg" ></i >
        Đang cập nhật...
`;

            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    credentials: 'same-origin',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    },
                    body: formData
                });

                const valid = await this.handleResponse(response);

                if (!valid) return;

                const result = await response.json();

                if (!result.success || !result.paymentMethod) {
                    throw new Error(
                        result.message ||
                        'Không thể đổi phương thức thanh toán.'
                    );
                }

                const paymentMethod = result.paymentMethod;

                // Cập nhật tên phương thức hiện tại.
                const methodName = content.querySelector(
                    '#currentPaymentMethod'
                );

                if (methodName) {
                    methodName.textContent = paymentMethod.name;
                }

                // Cập nhật nút thanh toán.
                this.updatePaymentAction(form, paymentMethod);

                // Cập nhật giá trị gốc để nút đổi phương thức disabled.
                select.dataset.currentPaymentMethodId = select.value;

                await this.showMessage(
                    'success',
                    'Thành công',
                    result.message || 'Đã cập nhật phương thức thanh toán.'
                );

            } catch (error) {
                console.error('Change payment method error:', error);

                await this.showMessage(
                    'error',
                    'Không thể cập nhật',
                    error.message || 'Đã xảy ra lỗi.'
                );
            } finally {
                if (form.isConnected) {
                    button.innerHTML = oldButtonHtml;

                    button.disabled =
                        select.value ===
                        select.dataset.currentPaymentMethodId;
                }
            }
        },

        updatePaymentAction(form, paymentMethod) {
            const actionContainer = content.querySelector(
                '#paymentActionContainer'
            );

            if (!actionContainer) return;

            const paymentCode = (paymentMethod.code || '')
                .trim()
                .toUpperCase();

            const canPay = [
                'VNPAY',
                'BANK_TRANSFER'
            ].includes(paymentCode);

            const retryUrl = form.dataset.retryUrl;

            if (!canPay || !retryUrl) {
                actionContainer.innerHTML = '';
                return;
            }

            const wrapper = document.createElement('div');

            wrapper.className =
                'mt-4 rounded-xl border border-blue-100 bg-blue-50/60 p-4 sm:p-5';

            const row = document.createElement('div');

            row.className =
                'flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between';

            row.innerHTML = `
    < div class="flex items-start gap-3" >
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
                </div >
    `;

            const link = document.createElement('a');

            link.href = retryUrl;
            link.className =
                'inline-flex h-11 shrink-0 items-center justify-center gap-2 rounded-xl bg-blue-600 px-5 text-sm font-bold text-white transition hover:bg-blue-700';

            link.innerHTML = `
    < i class="ph ph-lock-key text-lg" ></i >
        Thanh toán ngay
            `;

            row.appendChild(link);
            wrapper.appendChild(row);

            actionContainer.replaceChildren(wrapper);
        },

        // =====================================================
        // SHIPPING ADDRESS
        // =====================================================

        getAddressToken() {
            return content.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;
        },

        async submitAddressAction(button) {
            if (button.disabled) return;

            const url = button.dataset.url;
            const token = this.getAddressToken();

            if (!url) {
                await this.showMessage(
                    'error',
                    'Không thể thực hiện',
                    'Không tìm thấy đường dẫn xử lý.'
                );

                return;
            }

            if (!token) {
                await this.showMessage(
                    'error',
                    'Không thể thực hiện',
                    'Không tìm thấy mã xác thực. Vui lòng tải lại trang.'
                );

                return;
            }

            const formData = new FormData();

            formData.append(
                '__RequestVerificationToken',
                token
            );

            const originalHtml = button.innerHTML;

            button.disabled = true;
            button.innerHTML = 'Đang xử lý...';

            try {
                const response = await fetch(url, {
                    method: 'POST',
                    credentials: 'same-origin',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    },
                    body: formData
                });

                const html = await this.readHtmlResponse(response);

                if (html === null) return;

                content.innerHTML = html;

                content.dataset.currentView = 'tab';
                delete content.dataset.currentTab;

                this.initializeProfileForm(content);

            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Shipping address error:', error);

                await this.showMessage(
                    'error',
                    'Không thể thực hiện thao tác',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                if (button.isConnected) {
                    button.disabled = false;
                    button.innerHTML = originalHtml;
                }
            }
        },

        // =====================================================
        // ADDRESS MODAL
        // =====================================================

        openAddressModal(title) {
            const modal = document.getElementById(
                'shippingAddressModal'
            );

            const titleElement = document.getElementById(
                'shippingAddressModalTitle'
            );

            if (!modal) return;

            if (titleElement) {
                titleElement.textContent = title;
            }

            modal.classList.remove('hidden');
            modal.classList.add('flex');

            document.body.classList.add('overflow-hidden');
        },

        closeAddressModal() {
            const modal = document.getElementById(
                'shippingAddressModal'
            );

            if (!modal) return;

            modal.classList.add('hidden');
            modal.classList.remove('flex');

            document.body.classList.remove('overflow-hidden');
        },

        async loadAddressForm(url, title, button) {
            const modalContent = document.getElementById(
                'shippingAddressModalContent'
            );

            if (!modalContent || button?.disabled) return;

            const originalHtml = button?.innerHTML;

            if (button) {
                button.disabled = true;
            }

            try {
                const response = await fetch(url, {
                    method: 'GET',
                    credentials: 'same-origin',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const html = await this.readHtmlResponse(response);

                if (html === null) return;

                modalContent.innerHTML = html;

                this.initializeProfileForm(modalContent);

                if (typeof window.initAddressPicker === 'function') {
                    window.initAddressPicker(modalContent);
                }

                this.openAddressModal(title);

            } catch (error) {
                console.error('Load address form error:', error);

                await this.showMessage(
                    'error',
                    'Không thể tải biểu mẫu',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                if (button?.isConnected) {
                    button.disabled = false;
                    button.innerHTML = originalHtml;
                }
            }
        },

        // =====================================================
        // GENERAL PROFILE FORM
        // =====================================================

        async submitProfileForm(form) {
            if (form.dataset.submitting === 'true') return;

            form.dataset.submitting = 'true';

            const submitButton = form.querySelector(
                '[type="submit"]'
            );

            const originalButtonHtml = submitButton?.innerHTML;

            if (submitButton) {
                submitButton.disabled = true;
                submitButton.innerHTML = 'Đang xử lý...';
            }

            try {
                const response = await fetch(
                    form.action || window.location.href,
                    {
                        method: (form.method || 'POST').toUpperCase(),
                        credentials: 'same-origin',
                        headers: {
                            'X-Requested-With': 'XMLHttpRequest'
                        },
                        body: new FormData(form)
                    }
                );

                const valid = await this.handleResponse(response);

                if (!valid) return;

                // Đổi mật khẩu thành công.
                const redirectUrl = response.headers.get(
                    'X-Redirect-Url'
                );

                if (redirectUrl) {
                    window.location.href = redirectUrl;
                    return;
                }

                const html = await response.text();

                if (!html.trim()) {
                    throw new Error(
                        'Máy chủ không trả về nội dung hợp lệ.'
                    );
                }

                content.innerHTML = html;

                content.dataset.currentView = 'tab';
                delete content.dataset.currentTab;

                this.initializeProfileForm(content);

            } catch (error) {
                if (error.name === 'AbortError') return;

                console.error('Profile form error:', error);

                await this.showMessage(
                    'error',
                    'Không thể xử lý yêu cầu',
                    error.message || 'Vui lòng thử lại sau.'
                );
            } finally {
                if (form.isConnected) {
                    form.dataset.submitting = 'false';

                    if (submitButton?.isConnected) {
                        submitButton.disabled = false;
                        submitButton.innerHTML = originalButtonHtml;
                    }
                }
            }
        },

        // =====================================================
        // EVENT HANDLERS
        // =====================================================

        bindEvents() {
            // Xem chi tiết đơn hàng.
            document.addEventListener('click', e => {
                const link = e.target.closest(
                    '#profile-content a[data-profile-ajax]'
                );

                if (!link) return;

                e.preventDefault();

                this.loadProfileDetail(link.href);
            });

            // Quay lại danh sách đơn hàng.
            document.addEventListener('click', e => {
                const link = e.target.closest(
                    '#profile-content a[data-profile-back]'
                );

                if (!link) return;

                e.preventDefault();

                this.loadProfileTab('orders', {
                    url: link.href
                });
            });

            // Chuyển tab.
            document.addEventListener('click', e => {
                const button = e.target.closest(
                    '.account-menu[data-tab][data-url]'
                );

                if (!button) return;

                e.preventDefault();

                this.loadProfileTab(button.dataset.tab);
            });

            // Đổi phương thức thanh toán.
            document.addEventListener('submit', e => {
                const form = e.target.closest(
                    '#changePaymentMethodForm'
                );

                if (!form) return;

                e.preventDefault();
                e.stopPropagation();

                this.submitPaymentMethodForm(form);
            }, true);

            // Đặt địa chỉ mặc định.
            document.addEventListener('click', e => {
                const button = e.target.closest(
                    '#profile-content [data-address-default]'
                );

                if (!button) return;

                e.preventDefault();

                this.submitAddressAction(button);
            });

            // Thêm địa chỉ.
            document.addEventListener('click', e => {
                const button = e.target.closest(
                    '#profile-content [data-add-address]'
                );

                if (!button) return;

                e.preventDefault();

                this.loadAddressForm(
                    '/profile/addresses/create-form',
                    'Thêm địa chỉ mới',
                    button
                );
            });

            // Sửa địa chỉ.
            document.addEventListener('click', e => {
                const button = e.target.closest(
                    '#profile-content [data-edit-address]'
                );

                if (!button) return;

                e.preventDefault();

                const id = button.dataset.editAddress;

                if (!id) return;

                this.loadAddressForm(
                    `/ profile / addresses / ${ encodeURIComponent(id) } /edit-form`,
'Cập nhật địa chỉ',
    button
                );
            });

// Xóa địa chỉ.
document.addEventListener('click', async e => {
    const button = e.target.closest(
        '#profile-content [data-address-delete]'
    );

    if (!button) return;

    e.preventDefault();

    if (!window.Swal) {
        if (!confirm('Bạn có chắc chắn muốn xóa địa chỉ này?')) {
            return;
        }

        await this.submitAddressAction(button);
        return;
    }

    const result = await Swal.fire({
        icon: 'warning',
        title: 'Xóa địa chỉ?',
        text: 'Bạn có chắc chắn muốn xóa địa chỉ này?',
        showCancelButton: true,
        confirmButtonText: 'Xóa',
        cancelButtonText: 'Hủy',
        confirmButtonColor: '#DC2626'
    });

    if (!result.isConfirmed) return;

    await this.submitAddressAction(button);
});

// Chọn tên gợi ý địa chỉ.
content.addEventListener('click', e => {
    const button = e.target.closest(
        '[data-address-name-option]'
    );

    if (!button) return;

    const form = button.closest(
        'form[data-address-form]'
    );

    const input = form?.querySelector(
        '[name="AddressName"]'
    );

    if (!input) return;

    input.value = button.dataset.addressNameOption;

    input.dispatchEvent(
        new Event('input', { bubbles: true })
    );

    form.querySelectorAll(
        '[data-address-name-option]'
    ).forEach(item => {
        item.classList.remove(
            'border-[#1F9345]',
            'bg-green-50',
            'text-[#1F9345]'
        );
    });

    button.classList.add(
        'border-[#1F9345]',
        'bg-green-50',
        'text-[#1F9345]'
    );
});

// Đóng modal.
document.addEventListener('click', e => {
    if (e.target.closest('[data-close-address-modal]')) {
        this.closeAddressModal();
        return;
    }

    const modal = e.target.closest(
        '#shippingAddressModal'
    );

    if (modal && e.target === modal) {
        this.closeAddressModal();
    }
});

document.addEventListener('keydown', e => {
    if (e.key === 'Escape') {
        this.closeAddressModal();
    }
});

// Submit form trong profile-content.
document.addEventListener('submit', e => {
    const form = e.target.closest(
        '#profile-content form'
    );

    if (!form) return;

    // Các form có handler riêng.
    if (
        form.matches(
            '[data-address-standalone], #changePaymentMethodForm'
        )
    ) {
        return;
    }

    e.preventDefault();

    this.submitProfileForm(form);
});

// Back / Forward.
window.addEventListener('popstate', () => {
    const state = window.history.state;
    const tab = this.getTabFromUrl();

    if (state?.detail) {
        this.loadProfileDetail(
            window.location.href,
            false
        );

        return;
    }

    this.loadProfileTab(tab, {
        pushState: false
    });
});
        },

// =====================================================
// INITIAL LOAD
// =====================================================

loadInitialTab() {
    const initialTab =
        content.dataset.initialTab ||
        this.getTabFromUrl();

    const initialUrl = content.dataset.initialUrl;

    this.setActiveTab(initialTab);

    this.loadProfileTab(initialTab, {
        pushState: false,
        url: initialUrl || null
    });
}
    };

Profile.init();
}) ();