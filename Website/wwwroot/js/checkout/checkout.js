
'use strict';

(() => {
    const moneyFormatter = new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND'
    });
    const Checkout = {
        state: {
            isAuthenticated: false,
            cartItems: [],
            pricing: null,
            isLoading: false,
            isPlacingOrder: false,
            isOrderCreated: false,
            requestVersion: 0,
            isCalculatingPricing: false,
            isCartExpanded: false,
        },

        elements: {},

        urls: {
            cartItems: '/cart/items',
            guestCartItems: '/cart/items/guest',
            calculate: '/checkout/calculate',
            placeOrder: '/checkout/place-order'
        },

        init() {
            const form = document.getElementById('checkoutForm');

            if (!form) return;

            this.elements = {
                form,
                items: document.getElementById('checkoutItems'),
                pricing: document.getElementById('checkoutPricing'),
                pricingContent: document.getElementById('checkoutPricingContent'),
                pricingLoading: document.getElementById('checkoutPricingLoading'),

                priceSubtotal: document.getElementById('priceSubtotal'),
                priceFlashSale: document.getElementById('priceFlashSale'),
                pricePromotion: document.getElementById('pricePromotion'),
                priceCoupon: document.getElementById('priceCoupon'),
                priceShippingDiscount: document.getElementById('priceShippingDiscount'),
                priceShippingFee: document.getElementById('priceShippingFee'),
                priceFinal: document.getElementById('priceFinal'),

                giftSection: document.getElementById('checkoutGiftSection'),
                giftItems: document.getElementById('checkoutGiftItems'),
                pricingWarnings: document.getElementById('checkoutPricingWarnings'),

                loading: document.getElementById('checkoutLoading'),
                empty: document.getElementById('checkoutEmpty'),
                error: document.getElementById('checkoutError'),
                coupon: document.getElementById('checkoutCouponCode'),
                applyCoupon: document.getElementById('applyCheckoutCoupon'),
                placeOrder: document.getElementById('placeOrderButton'),

                toggleItems: document.getElementById('toggleCartItems'),
            };

            this.state.isAuthenticated =
                form.dataset.isAuthenticated === 'true';

            this.bindEvents();
            document.addEventListener('checkout:address-changed', (event) => {
                console.log('[Checkout] Address changed:', event.detail);
                this.calculatePricing();
            });
            this.watchShippingAddress();
            // Tải giỏ hàng độc lập với CheckoutAddress.
            this.loadCart();
        },

        bindEvents() {
            document.querySelectorAll('.checkout-shipping-method')
                .forEach(input => {
                    input.addEventListener('change', () => {
                        this.calculatePricing();
                    });
                });
            const provinceInput = this.elements.form.querySelector(
                '[name="ShippingAddress.ProvinceCode"]'
            );

            provinceInput?.addEventListener('change', () => {
                this.calculatePricing();
            });
            this.elements.applyCoupon?.addEventListener('click', () => {
                this.applyCoupon();
            });

            this.elements.coupon?.addEventListener('keydown', event => {
                if (event.key === 'Enter') {
                    event.preventDefault();
                    this.applyCoupon();
                }
            });

            this.elements.toggleItems?.addEventListener('click', () => {
                this.state.isCartExpanded = !this.state.isCartExpanded;

                this.updateCartItemsVisibility();
            });

            this.elements.form.addEventListener('submit', async event => {
                event.preventDefault();

                if (
                    this.state.isPlacingOrder ||
                    this.state.isOrderCreated
                ) {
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

            const text = await response.text();

            if (!text) {
                throw new Error('Máy chủ không trả về dữ liệu.');
            }

            try {
                return JSON.parse(text);
            } catch {
                throw new Error('Dữ liệu trả về từ máy chủ không hợp lệ.');
            }
        },

        async loadCart() {
            this.setLoading(true);
            this.clearError();

            try {
                let result;

                if (this.state.isAuthenticated) {
                    // Giỏ hàng thành viên.
                    result = await this.request(this.urls.cartItems);
                } else {
                    // Giỏ hàng khách.
                    const cart = window.Caterin?.Cart;

                    if (!cart || typeof cart.getItems !== 'function') {
                        throw new Error(
                            'Không tìm thấy dữ liệu giỏ hàng. Vui lòng tải lại trang.'
                        );
                    }

                    const guestItems = cart.getItems();

                    if (!Array.isArray(guestItems) || !guestItems.length) {
                        this.renderEmpty();
                        return;
                    }

                    const items = guestItems.map(item => ({
                        variantId: Number(item.variantId),
                        quantity: Number(item.quantity)
                    }));

                    const invalidItem = items.some(item =>
                        !Number.isInteger(item.variantId) ||
                        item.variantId <= 0 ||
                        !Number.isInteger(item.quantity) ||
                        item.quantity <= 0
                    );

                    if (invalidItem) {
                        throw new Error(
                            'Dữ liệu giỏ hàng không hợp lệ. Vui lòng kiểm tra lại giỏ hàng.'
                        );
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
                            body: JSON.stringify(items)
                        }
                    );
                }

                if (!result || !Array.isArray(result.items)) {
                    throw new Error(
                        result?.message ||
                        'Không nhận được dữ liệu giỏ hàng từ máy chủ.'
                    );
                }

                this.state.cartItems = result.items;

                if (!this.state.cartItems.length) {
                    this.renderEmpty();
                    return;
                }

                this.elements.empty?.classList.add('hidden');

                this.renderItems();

                await this.calculatePricing();

            } catch (error) {
                console.error('Load checkout cart error:', error);
                this.showError(
                    error.message ||
                    'Không thể tải giỏ hàng. Vui lòng thử lại.'
                );
            } finally {
                this.setLoading(false);
            }
        },

        async calculatePricing() {
            if (!this.state.cartItems.length) return;

            const version = ++this.state.requestVersion;

            this.setPricingLoading(true);
            this.clearError();

            const couponCode = this.elements.coupon?.value?.trim() ?? '';

            const provinceCode = this.elements.form.querySelector(
                '[name="ShippingAddress.ProvinceCode"]'
            )?.value?.trim();

            // Đồng bộ phương thức vận chuyển theo địa chỉ trước.
            this.syncShippingMethodAvailability(provinceCode);

            if (!provinceCode) {
                this.resetPricing();
                this.updatePlaceOrderButton();
                this.setPricingLoading(false);
                return;
            }

            // Phải lấy ID sau khi đồng bộ radio.
            const shippingMethodId = this.elements.form.querySelector(
                '.checkout-shipping-method:checked'
            )?.value;

            const requestData = {
                provinceCode,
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

                if (version !== this.state.requestVersion) return;

                if (!result.succeeded) {
                    const errors = (result.errors ?? [])
                        .map(x =>
                            typeof x === 'string' ? x : x?.message
                        )
                        .filter(Boolean);

                    throw new Error(
                        errors.join('\n') ||
                        result.message ||
                        'Không thể tính giá đơn hàng.'
                    );
                }

                const pricing = result.data;

                if (!pricing) {
                    throw new Error('Không nhận được dữ liệu tính giá.');
                }
                if (!pricing.canCheckout) {
                    this.state.pricing = null;
                    this.resetPricing();
                    this.updatePlaceOrderButton();

                    const warnings = pricing.warnings ?? [];

                    this.showError(
                        warnings.length
                            ? warnings.join('\n')
                            : 'Đơn hàng chưa đủ điều kiện thanh toán.'
                    );

                    return;
                }
                this.state.pricing = pricing;

                this.renderPricing();

            } catch (error) {
                if (version !== this.state.requestVersion) return;

                console.error('[Checkout] calculatePricing:', error);

                this.state.pricing = null;
                this.resetPricing();
                // Không xóa DOM và không làm card co lại.
                this.updatePlaceOrderButton();


                this.showError(
                    error.message || 'Không thể tính giá đơn hàng.'
                );

            } finally {
                if (version === this.state.requestVersion) {
                    this.setPricingLoading(false);
                }
            }
        },


        renderItems() {
            const items = this.state.cartItems;
            const initialVisibleCount = 4;

            // Mỗi lần render danh sách mới, mặc định thu gọn.
            this.state.isCartExpanded = false;

            this.elements.items.innerHTML = `
        <div class="space-y-4">
            ${items.map((item, index) => `
                <div
                    data-cart-item-index="${index}"
                    class="${index >= initialVisibleCount ? 'hidden' : ''} flex gap-4 rounded-xl border border-gray-200 p-4">

                    <img
                        src="${this.escape(item.imageUrl || '/images/no-image.png')}"
                        alt="${this.escape(item.productName)}"
                        loading="lazy"
                        decoding="async"
                        width="80"
                        height="80"
                        class="h-20 w-20 shrink-0 rounded-lg object-cover"
                        onerror="this.onerror=null;this.src='/images/no-image.png'">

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

            const hasMoreItems = items.length > initialVisibleCount;

            this.elements.toggleItems?.classList.toggle(
                'hidden',
                !hasMoreItems
            );

            this.updateCartItemsVisibility();
        },

        updateCartItemsVisibility() {
            const initialVisibleCount = 4;
            const expanded = this.state.isCartExpanded;

            this.elements.items
                ?.querySelectorAll('[data-cart-item-index]')
                .forEach(element => {
                    const index = Number(element.dataset.cartItemIndex);

                    element.classList.toggle(
                        'hidden',
                        !expanded && index >= initialVisibleCount
                    );
                });

            const button = this.elements.toggleItems;

            if (!button) return;

            const remaining = Math.max(
                0,
                this.state.cartItems.length - initialVisibleCount
            );

            button.textContent = expanded
                ? 'Thu gọn danh sách'
                : `Xem thêm ${remaining} sản phẩm`;

            button.setAttribute(
                'aria-expanded',
                String(expanded)
            );
        },


        renderPricing() {
            const p = this.state.pricing;
            if (!p) return;

            const e = this.elements;

            this.setPrice(e.priceSubtotal, p.subtotal);
            this.setPrice(e.priceShippingFee, p.finalShippingFee);
            this.setPrice(e.priceFinal, p.finalAmount);

            const rows = [
                ['flashSale', p.flashSaleDiscount],
                ['promotion', p.promotionDiscount],
                ['coupon', p.couponDiscount],
                ['shippingDiscount', p.shippingDiscount]
            ];

            rows.forEach(([name, amount]) => {
                const row = e.pricing.querySelector(
                    `[data-price-row="${name}"]`
                );

                if (!row) return;

                const discount = Number(amount) || 0;

                row.classList.toggle('hidden', discount <= 0);

                const value = row.querySelector('[data-price-value]');

                if (value) {
                    this.setPrice(value, discount);
                }
            });

            this.renderGifts(p.items);
            this.renderPricingWarnings(p.warnings);

            this.updatePlaceOrderButton();
        },

        renderEmpty() {
            this.state.cartItems = [];
            this.state.pricing = null;

            // Vô hiệu hóa các request tính giá đang chạy.
            this.state.requestVersion++;

            if (this.elements.items) {
                this.elements.items.innerHTML = '';
            }

            if (this.elements.pricing) {
                this.resetPricing();
            }

            this.elements.empty?.classList.remove('hidden');

            this.updatePlaceOrderButton();
        },
        resetPricing() {
            this.state.pricing = null;
            this.state.giftRenderKey = null;
            this.state.warningRenderKey = null;

            const e = this.elements;

            [
                e.priceSubtotal,
                e.priceFlashSale,
                e.pricePromotion,
                e.priceCoupon,
                e.priceShippingDiscount,
                e.priceShippingFee,
                e.priceFinal
            ].forEach(element => {
                this.setPrice(element, 0);
            });

            e.pricingContent
                ?.querySelectorAll('[data-price-row]')
                .forEach(row => {
                    row.style.visibility = 'hidden';
                });

            e.giftSection?.classList.add('hidden');
            e.giftItems?.replaceChildren();

            e.pricingWarnings?.classList.add('hidden');
            e.pricingWarnings?.replaceChildren();

            this.elements.pricing?.setAttribute('aria-busy', 'false');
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
                this.state.isCalculatingPricing ||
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

        renderGifts(items) {
            const gifts = (items || []).filter(x => x.isGift);
            const e = this.elements;

            const key = JSON.stringify(gifts);

            if (this.state.giftRenderKey === key) return;

            this.state.giftRenderKey = key;

            const hasGifts = gifts.length > 0;

            e.giftSection?.classList.toggle('hidden', !hasGifts);

            if (!e.giftItems) return;

            if (!hasGifts) {
                e.giftItems.replaceChildren();
                return;
            }

            const fragment = document.createDocumentFragment();

            gifts.forEach(item => {
                const row = document.createElement('div');
                row.className = 'flex items-center justify-between py-2';

                const name = document.createElement('span');
                name.textContent = item.productName ?? '';

                const quantity = document.createElement('span');
                quantity.className = 'text-sm text-gray-500';
                quantity.textContent = `x${Number(item.quantity) || 1}`;

                row.append(name, quantity);
                fragment.appendChild(row);
            });

            e.giftItems.replaceChildren(fragment);
        },

        renderPricingWarnings(warnings) {
            const container = this.elements.pricingWarnings;

            if (!container) return;

            const messages = (warnings ?? []).filter(Boolean);
            const key = JSON.stringify(messages);

            if (this.state.warningRenderKey === key) return;

            this.state.warningRenderKey = key;

            container.classList.toggle('hidden', !messages.length);

            if (!messages.length) {
                container.replaceChildren();
                return;
            }

            const fragment = document.createDocumentFragment();

            messages.forEach(message => {
                const paragraph = document.createElement('p');
                paragraph.textContent = message;
                fragment.appendChild(paragraph);
            });

            container.replaceChildren(fragment);
        },

        setPricingLoading(isLoading) {
            this.state.isCalculatingPricing = isLoading;

            this.elements.pricing?.setAttribute(
                'aria-busy',
                String(isLoading)
            );

            this.updatePlaceOrderButton();
        },

        setText(element, value) {
            if (!element) return;

            const text = String(value ?? '');

            if (element.textContent !== text) {
                element.textContent = text;
            }
        },

        setPrice(element, value) {
            this.setText(element, this.money(value));
        },

        canCheckout() {
            return Boolean(
                this.state.pricing?.canCheckout &&
                this.state.cartItems.length &&
                !this.state.isLoading &&
                !this.state.isCalculatingPricing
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
        async applyCoupon() {
            const couponCode = this.elements.coupon?.value?.trim() ?? '';
            console.log(couponCode);
            if (!couponCode) {
                this.showError('Vui lòng nhập mã giảm giá.');
                this.elements.coupon?.focus();
                return;
            }

            if (!this.state.cartItems.length) {
                this.showError('Giỏ hàng đang trống.');
                return;
            }

            await this.calculatePricing();
        },

        validateSubmitData() {
            const formData = new FormData(this.elements.form);

            // Đúng theo CheckoutAddressViewModel hiện tại.
            const requiredFields = [
                'ShippingAddress.RecipientName',
                'ShippingAddress.Phone',
                'ShippingAddress.AddressLine',
                'ShippingAddress.ProvinceCode',
                'ShippingAddress.WardCode',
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

            const email = String(
                formData.get('ShippingAddress.NotificationEmail') ?? ''
            ).trim();

            if (email) {
                const emailInput = this.elements.form.querySelector(
                    '[name="ShippingAddress.NotificationEmail"]'
                );

                if (emailInput && !emailInput.checkValidity()) {
                    emailInput.reportValidity();
                    return false;
                }
            }

            return true;
        },
        watchShippingAddress() {
            const addressInput = document.getElementById(
                'shippingProvinceSearch'
            );

            const provinceCodeInput = this.elements.form.querySelector(
                '[name="ShippingAddress.ProvinceCode"]'
            );

            const wardCodeInput = this.elements.form.querySelector(
                '[name="ShippingAddress.WardCode"]'
            );

            if (!addressInput || !provinceCodeInput || !wardCodeInput) {
                return;
            }

            let lastProvinceCode = provinceCodeInput.value;
            let lastWardCode = wardCodeInput.value;

            const checkAddressChanged = () => {
                const provinceCode = provinceCodeInput.value.trim();
                const wardCode = wardCodeInput.value.trim();

                if (
                    provinceCode === lastProvinceCode &&
                    wardCode === lastWardCode
                ) {
                    return;
                }

                lastProvinceCode = provinceCode;
                lastWardCode = wardCode;

                this.calculatePricing();
            };

            addressInput.addEventListener('blur', () => {
                // Chờ Address Picker hoàn tất thao tác chọn.
                requestAnimationFrame(checkAddressChanged);
            });
        },
        syncShippingMethodAvailability(provinceCode) {
            const expressProvinceCode =
                this.elements.form.dataset.expressProvinceCode?.trim();

            const expressInput = this.elements.form.querySelector(
                '.checkout-shipping-method[data-shipping-method-code="EXPRESS"]'
            );

            const standardInput = this.elements.form.querySelector(
                '.checkout-shipping-method[data-shipping-method-code="STANDARD"]'
            );

            if (!expressInput || !standardInput) return;

            const isExpressAvailable =
                !!provinceCode &&
                !!expressProvinceCode &&
                provinceCode.trim() === expressProvinceCode;

            const expressOption = expressInput.closest(
                '[data-shipping-method-option]'
            );

            if (!isExpressAvailable && !standardInput.checked) {
                standardInput.checked = true;
            }

            expressInput.disabled = !isExpressAvailable;

            //expressOption?.classList.toggle(
            //    'hidden',
            //    !isExpressAvailable
            //);
            expressOption?.classList.toggle(
                'opacity-50',
                !isExpressAvailable
            );

            expressOption?.classList.toggle(
                'cursor-not-allowed',
                !isExpressAvailable
            );
        },
        async placeOrder() {
            if (
                this.state.isPlacingOrder ||
                this.state.isOrderCreated
            ) {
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

                if (!response.ok || !result.succeeded) {
                    throw new Error(
                        this.getResponseMessage(result)
                    );
                }

                this.state.isOrderCreated = true;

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

                if (redirectUrl.origin !== window.location.origin) {
                    this.showError(
                        `Đơn hàng ${result.orderCode || ''} đã được tạo thành công nhưng đường dẫn điều hướng không hợp lệ. Vui lòng liên hệ bộ phận hỗ trợ.`
                    );
                    return;
                }

                try {
                    await this.clearCartAfterOrder();
                } catch (error) {
                    console.error('Clear cart error:', error);

                    if (!this.state.isAuthenticated) {
                        localStorage.removeItem('caterin_cart');
                    }
                }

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

            if (
                typeof result?.message === 'string' &&
                result.message.trim()
            ) {
                return result.message;
            }

            if (Array.isArray(result?.errors)) {
                const messages = result.errors
                    .map(x =>
                        typeof x === 'string' ? x : x?.message
                    )
                    .filter(Boolean);

                if (messages.length) {
                    return messages.join(' ');
                }
            }

            return 'Không thể tạo đơn hàng. Vui lòng thử lại.';
        },

        async clearCartAfterOrder() {
            // Giỏ thành viên được xử lý ở phía OrderService.
            if (this.state.isAuthenticated) return;

            const cart = window.Caterin?.Cart;

            if (typeof cart?.clear === 'function') {
                await cart.clear();
                return;
            }

            localStorage.removeItem('caterin_cart');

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
            return moneyFormatter.format(Number(value) || 0);
        },

        escape(value) {
            return String(value ?? '').replace(/[&<>"']/g, char => ({
                '&': '&amp;',
                '<': '&lt;',
                '>': '&gt;',
                '"': '&quot;',
                "'": '&#39;'
            })[char]);
        }
    };

    document.addEventListener('DOMContentLoaded', () => {
        Checkout.init();
    });
})();
