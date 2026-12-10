
'use strict';

(() => {
    const Checkout = {
        state: {
            isAuthenticated: false,
            cartItems: [],
            pricing: null,
            isLoading: false,
            isPlacingOrder: false,
            isOrderCreated: false,
            requestVersion: 0
        },

        elements: {},

        urls: {
            cartItems: '/cart/items',
            guestCartItems: '/cart/items/guest',
            calculate: '/checkout/calculate',
            placeOrder: '/checkout/place-order',
        },

        init() {
            const form = document.getElementById('checkoutForm');

            if (!form) return;

            this.elements = {
                form,
                items: document.getElementById('checkoutItems'),
                pricing: document.getElementById('checkoutPricing'),
                loading: document.getElementById('checkoutLoading'),
                empty: document.getElementById('checkoutEmpty'),
                error: document.getElementById('checkoutError'),
                coupon: document.getElementById('checkoutCouponCode'),
                applyCoupon: document.getElementById('applyCheckoutCoupon'),
                placeOrder: document.getElementById('placeOrderButton')
            };

            this.state.isAuthenticated =
                form.dataset.isAuthenticated === 'true';

            this.bindEvents();
            this.loadCart();
        },

        bindEvents() {
            document.querySelectorAll('.checkout-shipping-method')
                .forEach(input => {
                    input.addEventListener('change', () => {
                        this.calculatePricing();
                    });
                });

            this.elements.applyCoupon?.addEventListener('click', () => {
                this.calculatePricing();
            });

            this.elements.coupon?.addEventListener('keydown', event => {
                if (event.key === 'Enter') {
                    event.preventDefault();
                    this.calculatePricing();
                }
            });

            this.elements.form.addEventListener('submit', async event => {
                event.preventDefault();

                if (this.state.isPlacingOrder || this.state.isOrderCreated) {
                    return;
                }

                this.clearError();

                if (!this.canCheckout()) {
                    this.showError(
                        'Giỏ hàng không đủ điều kiện thanh toán. Vui lòng kiểm tra lại.'
                    );
                    return;
                }

                if (!this.elements.form.checkValidity()) {
                    this.elements.form.reportValidity();
                    return;
                }

                if (!this.validateSubmitData()) {
                    return;
                }

                if (!this.preparePlaceOrder()) {
                    return;
                }

                await this.placeOrder();
            });
        },

        getAntiForgeryToken() {
            return this.elements.form.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value ?? '';
        },

        async request(url, options = {}) {
            const response = await fetch(url, {
                credentials: 'same-origin',
                ...options,
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    ...options.headers
                }
            });

            if (!response.ok) {
                throw new Error(
                    `Không thể xử lý yêu cầu (${response.status}).`
                );
            }

            return await response.json();
        },

        async loadCart() {
            console.log('Is authenticated:', this.state.isAuthenticated);
            this.setLoading(true);
            this.clearError();

            try {
                let result;

                if (this.state.isAuthenticated) {
                    console.log('Loading member cart...');
                    result = await this.request(this.urls.cartItems);
                } else {
                    console.log('Loading guest cart...');
                    const cart = window.Caterin?.Cart;

                    if (!cart) {
                        throw new Error(
                            'Không thể tải giỏ hàng. Vui lòng thử lại.'
                        );
                    }

                    const guestItems = cart.getItems();

                    if (!guestItems?.length) {
                        this.renderEmpty();
                        return;
                    }

                    result = await this.request(
                        this.urls.guestCartItems,
                        {
                            method: 'POST',
                            headers: {
                                'Content-Type': 'application/json',
                                'RequestVerificationToken':
                                    this.getAntiForgeryToken()
                            },
                            body: JSON.stringify(
                                guestItems.map(item => ({
                                    variantId: Number(item.variantId),
                                    quantity: Number(item.quantity)
                                }))
                            )
                        }
                    );
                }

                this.state.cartItems = result.items ?? [];

                if (!this.state.cartItems.length) {
                    this.renderEmpty();
                    return;
                }

                this.elements.empty?.classList.add('hidden');

                this.renderItems();

                await this.calculatePricing();

            } catch (error) {
                this.showError(error.message);
            } finally {
                this.setLoading(false);
            }
        },

        async calculatePricing() {
            if (!this.state.cartItems.length) return;

            const version = ++this.state.requestVersion;

            this.setLoading(true);
            this.clearError();

            const shippingMethodId = document.querySelector(
                '.checkout-shipping-method:checked'
            )?.value;

            const couponCode =
                this.elements.coupon?.value?.trim() ?? '';

            const requestData = {
                shippingMethodId: shippingMethodId
                    ? Number(shippingMethodId)
                    : null,

                couponCode: couponCode || null,

                items: this.state.cartItems.map(item => ({
                    productVariantId: Number(item.variantId),
                    quantity: Number(item.quantity)
                }))
            };

            try {
                const result = await this.request(
                    this.urls.calculate,
                    {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json',
                            'RequestVerificationToken':
                                this.getAntiForgeryToken()
                        },
                        body: JSON.stringify(requestData)
                    }
                );

                // Bỏ qua kết quả của request cũ.
                if (version !== this.state.requestVersion) return;

                if (!result.succeeded) {
                    const errors = (result.errors ?? [])
                        .map(x => typeof x === 'string' ? x : x?.message)
                        .filter(Boolean);

                    throw new Error(
                        errors.join('\n') ||
                        result.message ||
                        'Không thể tính giá đơn hàng.'
                    );
                }

                const pricing = result.data;

                if (!pricing) {
                    throw new Error(
                        'Không nhận được dữ liệu tính giá.'
                    );
                }

                this.state.pricing = pricing;

                this.renderPricing();

            } catch (error) {
                if (version !== this.state.requestVersion) return;

                this.state.pricing = null;

                this.elements.pricing.innerHTML = '';

                this.updatePlaceOrderButton();

                this.showError(error.message);

            } finally {
                if (version === this.state.requestVersion) {
                    this.setLoading(false);
                }
            }
        },

        renderItems() {
            const items = this.state.cartItems;

            this.elements.items.innerHTML = `
                <div class="space-y-4">
                    ${items.map(item => `
                        <div class="flex gap-4 rounded-xl border border-gray-200 p-4">
                            <img
                                src="${this.escape(item.imageUrl || '/images/no-image.png')}"
                                alt="${this.escape(item.productName)}"
                                class="h-20 w-20 shrink-0 rounded-lg object-cover"
                                onerror="this.src='/images/no-image.png'">

                            <div class="min-w-0 flex-1">
                                <h3 class="font-semibold text-gray-900">
                                    ${this.escape(item.productName)}
                                </h3>

                                <p class="mt-1 text-sm text-gray-500">
                                    ${this.escape(item.variantName || '')}
                                </p>

                                <div class="mt-2 flex justify-between gap-3">
                                    <span class="text-sm text-gray-600">
                                        Số lượng: ${Number(item.quantity)}
                                    </span>

                                    <span class="font-semibold text-[#1F9345]">
                                        ${this.money(
                Number(item.price) *
                Number(item.quantity)
            )}
                                    </span>
                                </div>
                            </div>
                        </div>
                    `).join('')}
                </div>
            `;
        },

        renderPricing() {
            const p = this.state.pricing;

            if (!p) {
                this.elements.pricing.innerHTML = '';
                this.updatePlaceOrderButton();
                return;
            }

            const rows = [
                ['Tạm tính', p.subtotal],
                ['Giảm giá Flash Sale', p.flashSaleDiscount],
                ['Giảm giá khuyến mãi', p.promotionDiscount],
                ['Giảm giá Coupon', p.couponDiscount],
                ['Giảm phí vận chuyển', p.shippingDiscount],
                ['Phí vận chuyển', p.finalShippingFee]
            ];

            const gifts = (p.items ?? []).filter(item => item.isGift);

            this.elements.pricing.innerHTML = `
                <div class="rounded-xl border border-gray-200 p-5">
                    <h2 class="mb-5 text-lg font-semibold text-gray-900">
                        Tổng kết đơn hàng
                    </h2>

                    <div class="space-y-3">
                        ${rows.map(([label, value]) => `
                            <div class="flex justify-between gap-4 text-sm">
                                <span class="text-gray-600">
                                    ${label}
                                </span>

                                <span class="font-medium text-gray-900">
                                    ${this.money(value)}
                                </span>
                            </div>
                        `).join('')}

                        <div class="border-t border-gray-200 pt-4">
                            <div class="flex justify-between gap-4">
                                <span class="font-semibold text-gray-900">
                                    Tổng thanh toán
                                </span>

                                <span class="text-xl font-bold text-[#1F9345]">
                                    ${this.money(p.finalAmount)}
                                </span>
                            </div>
                        </div>
                    </div>

                    ${gifts.length ? `
                        <div class="mt-5 border-t border-gray-200 pt-4">
                            <h3 class="mb-3 font-semibold text-[#1F9345]">
                                Quà tặng khuyến mãi
                            </h3>

                            ${gifts.map(item => `
                                <div class="flex justify-between gap-3 py-2 text-sm">
                                    <span>
                                        ${this.escape(item.productName)}
                                        × ${Number(item.quantity)}
                                    </span>

                                    <span class="font-medium text-[#1F9345]">
                                        Miễn phí
                                    </span>
                                </div>
                            `).join('')}
                        </div>
                    ` : ''}

                    ${p.warnings?.length ? `
                        <div class="mt-4 rounded-lg bg-yellow-50 p-3 text-sm text-yellow-800">
                            ${p.warnings.map(w => `
                                <p>${this.escape(w)}</p>
                            `).join('')}
                        </div>
                    ` : ''}
                </div>
            `;

            this.updatePlaceOrderButton();
        },

        renderEmpty() {
            this.state.cartItems = [];
            this.state.pricing = null;

            // Vô hiệu hóa các request tính giá đang chạy.
            this.state.requestVersion++;

            this.elements.items.innerHTML = '';
            this.elements.pricing.innerHTML = '';

            this.elements.empty?.classList.remove('hidden');

            this.updatePlaceOrderButton();
        },

        setLoading(isLoading) {
            this.state.isLoading = isLoading;

            this.elements.loading?.classList.toggle(
                'hidden',
                !isLoading
            );

            this.updatePlaceOrderButton();
        },

        updatePlaceOrderButton() {
            if (!this.elements.placeOrder) return;

            const disabled =
                this.state.isLoading ||
                this.state.isPlacingOrder ||
                this.state.isOrderCreated ||
                !this.state.pricing?.canCheckout ||
                !this.state.cartItems.length;

            this.elements.placeOrder.disabled = disabled;

            this.elements.placeOrder.classList.toggle(
                'cursor-not-allowed',
                disabled
            );

            this.elements.placeOrder.classList.toggle(
                'opacity-50',
                disabled
            );
        },

        canCheckout() {
            return Boolean(
                this.state.pricing?.canCheckout &&
                this.state.cartItems.length &&
                !this.state.isLoading
            );
        },


        preparePlaceOrder() {
            const items = this.state.cartItems.map(item => ({
                productVariantId: Number(item.variantId),
                quantity: Number(item.quantity)
            }));

            if (!items.length || items.some(x =>
                !Number.isInteger(x.productVariantId) ||
                x.productVariantId <= 0 ||
                !Number.isInteger(x.quantity) ||
                x.quantity <= 0
            )) {
                this.showError('Thông tin giỏ hàng không hợp lệ.');
                return false;
            }

            const cartItemsInput = this.elements.form.querySelector(
                '[name="CartItemsJson"]'
            );

            if (!cartItemsInput) {
                this.showError('Không tìm thấy dữ liệu giỏ hàng.');
                return false;
            }

            cartItemsInput.value = JSON.stringify(items);

            return true;
        },



        async placeOrder() {
            if (this.state.isPlacingOrder || this.state.isOrderCreated) {
                return;
            }

            this.state.isPlacingOrder = true;
            this.updatePlaceOrderButton();
            this.clearError();

            try {
                const formData = new FormData(this.elements.form);

                const response = await fetch(
                    this.elements.form.action || this.urls.placeOrder,
                    {
                        method: 'POST',
                        credentials: 'same-origin',
                        headers: {
                            'X-Requested-With': 'XMLHttpRequest',
                            'RequestVerificationToken':
                                this.getAntiForgeryToken()
                        },
                        body: formData
                    }
                );

                const result = await this.readResponse(response);

                // Trường hợp server từ chối tạo đơn.
                if (!response.ok || !result.succeeded) {
                    throw new Error(
                        this.getResponseMessage(result)
                    );
                }

                // Server xác nhận đã tạo đơn thành công.
                this.state.isOrderCreated = true;

                // Kiểm tra redirect URL.
                if (!result.redirectUrl) {
                    this.showError(
                        `Đơn hàng ${result.orderCode || ''} đã được tạo thành công, nhưng không thể xác định trang thanh toán. Vui lòng liên hệ bộ phận hỗ trợ và không đặt lại đơn hàng.`
                    );

                    return;
                }

                let redirectUrl;

                try {
                    redirectUrl = new URL(
                        result.redirectUrl,
                        window.location.origin
                    );
                } catch {
                    this.showError(
                        `Đơn hàng ${result.orderCode || ''} đã được tạo thành công nhưng đường dẫn thanh toán không hợp lệ. Vui lòng liên hệ bộ phận hỗ trợ.`
                    );

                    return;
                }

                // Chỉ cho phép điều hướng trong cùng website.
                if (redirectUrl.origin !== window.location.origin) {
                    this.showError(
                        `Đơn hàng ${result.orderCode || ''} đã được tạo thành công nhưng đường dẫn điều hướng không hợp lệ. Vui lòng liên hệ bộ phận hỗ trợ.`
                    );

                    return;
                }

                // Xóa giỏ hàng khách sau khi server xác nhận tạo đơn.
                try {
                    await this.clearCartAfterOrder();
                } catch (error) {
                    console.error('Clear cart error:', error);

                    // Fallback xóa giỏ khách.
                    if (!this.state.isAuthenticated) {
                        localStorage.removeItem('caterin_cart');
                    }
                }

                // Chuyển đến trang tương ứng:
                // COD           -> /order/success?orderCode=...
                // BANK_TRANSFER -> /payment/transfer?orderCode=...
                // VNPAY/MOMO    -> trang khởi tạo thanh toán.
                window.location.assign(redirectUrl.toString());

            } catch (error) {
                console.error('Place order error:', error);

                this.showError(
                    error.message ||
                    'Đã xảy ra lỗi khi đặt hàng. Vui lòng thử lại.'
                );

            } finally {
                this.state.isPlacingOrder = false;
                this.updatePlaceOrderButton();
            }
        },

        async readResponse(response) {
            const text = await response.text();

            if (!text) {
                throw new Error(
                    'Máy chủ không trả về dữ liệu. Vui lòng thử lại.'
                );
            }

            try {
                return JSON.parse(text);
            } catch {
                throw new Error(
                    response.ok
                        ? 'Phản hồi từ máy chủ không hợp lệ.'
                        : `Không thể xử lý yêu cầu (${response.status}). Vui lòng thử lại.`
                );
            }
        },

        getResponseMessage(result) {
            if (Array.isArray(result?.message)) {
                return result.message.join(' ');
            }

            if (typeof result?.message === 'string' && result.message.trim()) {
                return result.message;
            }

            if (Array.isArray(result?.errors)) {
                const messages = result.errors
                    .map(x => typeof x === 'string' ? x : x?.message)
                    .filter(Boolean);

                if (messages.length) {
                    return messages.join(' ');
                }
            }

            return 'Không thể tạo đơn hàng. Vui lòng thử lại.';
        },

        async clearCartAfterOrder() {
            // Giỏ hàng thành viên cần được xóa trong transaction
            // của OrderService.CreateAsync.
            if (this.state.isAuthenticated) {
                return;
            }

            const cart = window.Caterin?.Cart;

            if (typeof cart?.clear === 'function') {
                await cart.clear();
                return;
            }

            localStorage.removeItem('caterin_cart');

            // Thông báo cho các thành phần khác cập nhật giỏ hàng.
            window.dispatchEvent(
                new CustomEvent('caterin:cart-updated')
            );
        },

        showError(message) {
            if (!this.elements.error) return;

            this.elements.error.textContent = message;

            this.elements.error.classList.remove('hidden');
        },

        clearError() {
            this.elements.error?.classList.add('hidden');

            if (this.elements.error) {
                this.elements.error.textContent = '';
            }
        },

        money(value) {
            return new Intl.NumberFormat('vi-VN', {
                style: 'currency',
                currency: 'VND'
            }).format(Number(value) || 0);
        },

        escape(value) {
            return String(value ?? '').replace(/[&<>"']/g, char => ({
                '&': '&amp;',
                '<': '&lt;',
                '>': '&gt;',
                '"': '&quot;',
                "'": '&#39;'
            })[char]);
        },
        validateSubmitData() {
            const formData = new FormData(this.elements.form);

            const requiredFields = [
                'ShippingAddress.FirstName',
                'ShippingAddress.LastName',
                'ShippingAddress.Phone',
                'ShippingAddress.Address',
                'ShippingAddress.Province',
                'ShippingAddress.Ward'
            ];

            const missingFields = requiredFields.filter(name =>
                !String(formData.get(name) ?? '').trim()
            );

            if (missingFields.length) {
                console.warn(
                    'Checkout missing fields:',
                    missingFields
                );

                this.showError(
                    'Vui lòng kiểm tra lại thông tin địa chỉ nhận hàng.'
                );

                return false;
            }

            // Kiểm tra Note có được gửi cùng form không.
            console.log(
                'Checkout Note:',
                formData.get('Note')
            );

            return true;
        },
    };

    document.addEventListener('DOMContentLoaded', () => {
        Checkout.init();
    });
})();
