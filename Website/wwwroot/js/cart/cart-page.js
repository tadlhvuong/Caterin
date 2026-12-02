
'use strict';

(() => {
    const CartPage = {
        elements: {},
        products: [],
        cartResult: null,
        loadVersion: 0,
        isAuthenticated: false,
        isUpdating: false,

        init() {
            this.cacheElements();
            this.isAuthenticated = this.elements.cartPage?.dataset.isAuthenticated === 'true';
            this.bindEvents();
            this.loadItems();
        },

        cacheElements() {
            this.elements = {
                cartPage: document.getElementById('cartPage'),

                loading: document.getElementById('cartLoading'),
                items: document.getElementById('cartItems'),
                empty: document.getElementById('cartEmpty'),
                error: document.getElementById('cartError'),
                itemCount: document.getElementById('cartItemCount'),
                summaryQuantity: document.getElementById('summaryQuantity'),
                subtotal: document.getElementById('cartSubtotal'),
                total: document.getElementById('cartTotal'),
                clearButton: document.getElementById('clearCartButton'),
                retryButton: document.getElementById('retryCartButton'),
                checkoutButton: document.getElementById('checkoutButton')
            };
        },

        bindEvents() {
            window.addEventListener('caterin:cart-updated', () => {
                if (!this.isAuthenticated && !this.isUpdating) {
                    this.loadItems({ silent: true });
                }
            });

            this.elements.items?.addEventListener('click', async event => {
                const button = event.target.closest('[data-cart-action]');

                if (!button || this.isUpdating) return;

                const action = button.dataset.cartAction;
                const variantId = Number(button.dataset.variantId);

                if (
                    !Number.isSafeInteger(variantId) ||
                    variantId <= 0 ||
                    !['increase', 'decrease', 'remove'].includes(action)
                ) {
                    return;
                }

                this.isUpdating = true;

                button.disabled = true;

                try {
                    if (action === 'increase' || action === 'decrease') {
                        await this.changeQuantity(variantId, action);
                    } else {
                        await this.removeItem(variantId);
                    }
                } catch (error) {
                    console.error('Cart action error:', error);

                    this.showToast(
                        error.message || 'Không thể cập nhật giỏ hàng.',
                        'error'
                    );
                } finally {
                    this.isUpdating = false;

                    // Mở khóa nút cũ nếu nó vẫn còn trong DOM.
                    if (button.isConnected) {
                        button.disabled = false;
                    }
                }
            });

            this.elements.clearButton?.addEventListener('click', () => {
                this.clearCart();
            });

            this.elements.retryButton?.addEventListener('click', () => {
                this.loadItems();
            });
        },

        async loadItems(options = {}) {
            const version = ++this.loadVersion;
            const silent = options.silent === true;

            if (!silent) {
                this.showLoading();
            }

            try {
                let response;

                if (this.isAuthenticated) {
                    // Member Cart
                    response = await fetch('/cart/items', {
                        method: 'GET',
                        headers: {
                            'Accept': 'application/json'
                        },
                        cache: 'no-store'
                    });
                } else {
                    // Guest Cart
                    const cart = window.Caterin?.Cart;

                    if (!cart) {
                        throw new Error('Không thể khởi tạo giỏ hàng.');
                    }

                    const cartItems = cart.getItems();

                    if (cartItems.length === 0) {
                        if (version !== this.loadVersion) return;

                        this.cartResult = null;
                        this.products = [];
                        this.render();
                        return;
                    }

                    const items = cartItems
                        .map(item => ({
                            variantId: Number(item.variantId),
                            quantity: Number(item.quantity)
                        }))
                        .filter(item =>
                            Number.isSafeInteger(item.variantId) &&
                            item.variantId > 0 &&
                            Number.isSafeInteger(item.quantity) &&
                            item.quantity > 0
                        );

                    if (items.length === 0) {
                        if (version !== this.loadVersion) return;

                        this.cartResult = null;
                        this.products = [];
                        this.render();
                        return;
                    }

                    response = await fetch('/cart/items/guest', {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json',
                            'Accept': 'application/json'
                        },
                        body: JSON.stringify(items),
                        cache: 'no-store'
                    });
                }

                // Đọc response
                const responseText = await response.text();

                let result = null;

                try {
                    result = responseText
                        ? JSON.parse(responseText)
                        : null;
                } catch {
                    console.error(
                        'Cart API returned non-JSON response:',
                        responseText
                    );
                }

                if (!response.ok) {
                    throw new Error(
                        result?.message ||
                        `Không thể tải giỏ hàng. HTTP ${response.status}.`
                    );
                }

                if (!result || !Array.isArray(result.items)) {
                    throw new Error('Dữ liệu giỏ hàng trả về không hợp lệ.');
                }

                if (version !== this.loadVersion) return;

                // Lưu kết quả từ server
                this.cartResult = result;
                this.products = result.items;

                this.render();

                // Đồng bộ số lượng trên Header.
                this.syncHeaderCount(result);
            } catch (error) {
                console.error('Cart loading error:', error);

                if (version === this.loadVersion) {
                    this.showError();
                }
            }
        },

        render() {
            const items = this.products || [];

            this.elements.items.innerHTML = '';

            if (items.length === 0) {
                this.showEmpty();
                this.updateSummary([]);
                return;
            }

            const fragment = document.createDocumentFragment();

            items.forEach(product => {
                fragment.appendChild(
                    this.createProductElement(product)
                );
            });

            this.elements.items.appendChild(fragment);

            this.elements.items.classList.remove('hidden');
            this.elements.empty.classList.add('hidden');
            this.elements.error.classList.add('hidden');
            this.elements.loading.classList.add('hidden');

            this.elements.clearButton?.classList.remove('hidden');

            this.updateSummary(items);
        },

        createProductElement(product) {
            const id = Number(product.variantId);
            const quantity = Number(product.quantity);
            const stock = Number(product.stockQuantity || 0);
            const isAvailable = product.isAvailable && stock > 0;

            const row = document.createElement('article');

            row.className =
                'flex flex-col gap-4 p-5 sm:flex-row sm:items-center sm:px-6';

            row.dataset.cartProductId = id;

            // Product image.
            const imageLink = document.createElement('a');
            imageLink.href = `/product/${encodeURIComponent(product.productSlug)}`;
            imageLink.className =
                'h-24 w-24 shrink-0 overflow-hidden rounded-xl bg-gray-50';

            const image = document.createElement('img');
            image.src = product.imageUrl || '/images/no-image.png';
            image.alt = product.productName;
            image.loading = 'lazy';
            image.className = 'h-full w-full object-contain p-2';

            imageLink.appendChild(image);

            // Product information.
            const information = document.createElement('div');
            information.className = 'min-w-0 flex-1';

            const category = document.createElement('p');
            category.className =
                'text-xs font-medium text-[#1F9345]';
            category.textContent = product.categoryName || 'Caterin';

            const name = document.createElement('a');
            name.href = `/product/${encodeURIComponent(product.productSlug)}`;
            name.className =
                'mt-1 block line-clamp-2 text-sm font-bold text-gray-900 transition hover:text-[#1F9345]';
            name.textContent = product.productName;

            const volume = document.createElement('p');
            volume.className = 'mt-1 text-xs text-gray-500';
            volume.textContent = product.variantName || '';

            const stockLabel = document.createElement('p');
            stockLabel.className = isAvailable
                ? 'mt-2 text-xs font-medium text-green-600'
                : 'mt-2 text-xs font-medium text-red-500';

            stockLabel.textContent = isAvailable
                ? `Còn ${stock} sản phẩm`
                : 'Tạm hết hàng';

            information.append(category, name, volume, stockLabel);

            // Quantity controls.
            const quantityWrapper = document.createElement('div');
            quantityWrapper.className =
                'flex items-center justify-between gap-4 sm:flex-col sm:items-end sm:justify-center';

            const priceWrapper = document.createElement('div');
            priceWrapper.className = 'text-right';

            const unitPrice = document.createElement('p');
            unitPrice.className =
                'text-sm font-bold text-gray-900';
            unitPrice.textContent = this.formatPrice(product.price);

            priceWrapper.appendChild(unitPrice);

            if (product.compareAtPrice > product.price) {
                const originalPrice = document.createElement('p');

                originalPrice.className =
                    'mt-1 text-xs text-gray-400 line-through';

                originalPrice.textContent =
                    this.formatPrice(product.compareAtPrice);

                priceWrapper.appendChild(originalPrice);
            }

            const controls = document.createElement('div');
            controls.className = 'flex items-center gap-2';

            const quantityControl = document.createElement('div');
            quantityControl.className =
                'flex h-9 items-center overflow-hidden rounded-lg border border-gray-200';

            const decreaseButton = this.createActionButton(
                'decrease',
                id,
                'Giảm số lượng',
                'ph ph-minus'
            );

            const quantityText = document.createElement('span');
            quantityText.className =
                'min-w-9 px-2 text-center text-sm font-semibold text-gray-900';
            quantityText.textContent = quantity;

            const increaseButton = this.createActionButton(
                'increase',
                id,
                'Tăng số lượng',
                'ph ph-plus'
            );

            if (!isAvailable || quantity >= stock) {
                increaseButton.disabled = true;
                increaseButton.classList.add('cursor-not-allowed', 'opacity-40');
            }

            quantityControl.append(
                decreaseButton,
                quantityText,
                increaseButton
            );

            const removeButton = this.createActionButton(
                'remove',
                id,
                'Xóa sản phẩm',
                'ph ph-trash'
            );

            removeButton.className =
                'flex h-9 w-9 items-center justify-center rounded-lg text-gray-400 transition hover:bg-red-50 hover:text-red-500';

            controls.append(quantityControl, removeButton);

            const lineTotal = document.createElement('p');
            lineTotal.className =
                'mt-2 text-sm font-bold text-[#1F9345]';
            lineTotal.textContent =
                this.formatPrice(product.price * quantity);

            quantityWrapper.append(priceWrapper, controls, lineTotal);

            row.append(imageLink, information, quantityWrapper);

            if (!isAvailable) {
                row.classList.add('bg-red-50/30');
            }

            return row;
        },

        createActionButton(action, id, label, iconClass) {
            const button = document.createElement('button');

            button.type = 'button';
            button.dataset.cartAction = action;
            button.dataset.variantId = id;
            button.setAttribute('aria-label', label);

            button.className =
                'flex h-8 w-8 items-center justify-center text-gray-500 transition hover:text-[#1F9345]';

            const icon = document.createElement('i');
            icon.className = `${iconClass} text-sm`;

            button.appendChild(icon);

            return button;
        },

        updateSummary(items) {
            const result = this.cartResult || {};

            const quantity = Number(result.totalQuantity) || 0;
            const subtotal = Number(result.subtotal) || 0;
            const total = Number(result.total) || 0;

            this.elements.itemCount.textContent = quantity;
            this.elements.summaryQuantity.textContent = quantity;

            this.elements.subtotal.textContent =
                this.formatPrice(subtotal);

            this.elements.total.textContent =
                this.formatPrice(total);

            const hasUnavailableItem = items.some(
                item => !item.isAvailable
            );

            const checkoutDisabled =
                items.length === 0 || hasUnavailableItem;

            this.elements.checkoutButton?.classList.toggle(
                'pointer-events-none',
                checkoutDisabled
            );

            this.elements.checkoutButton?.classList.toggle(
                'opacity-50',
                checkoutDisabled
            );

            this.elements.checkoutButton?.setAttribute(
                'aria-disabled',
                String(checkoutDisabled)
            );

            this.elements.checkoutButton?.setAttribute(
                'tabindex',
                checkoutDisabled ? '-1' : '0'
            );
        },
        syncHeaderCount(result = this.cartResult) {
            const cart = window.Caterin?.Cart;

            if (!cart) return;

            if (
                Number.isSafeInteger(Number(result?.totalQuantity)) &&
                result?.totalQuantity !== null
            ) {
                cart.updateCount(result.totalQuantity);
                return;
            }

            if (this.isAuthenticated) {
                cart.syncMemberUI();
            } else {
                cart.refresh();
            }
        },
        async request(url, method = 'GET', body = null) {
            const options = {
                method,
                headers: {
                    'Accept': 'application/json'
                },
                cache: 'no-store'
            };

            if (body !== null) {
                options.headers['Content-Type'] = 'application/json';
                options.body = JSON.stringify(body);
            }

            const response = await fetch(url, options);

            const responseText = await response.text();

            let result = null;

            try {
                result = responseText
                    ? JSON.parse(responseText)
                    : null;
            } catch {
                console.error('Cart API returned non-JSON response:', responseText);
            }

            if (!response.ok) {
                throw new Error(
                    result?.message ||
                    `Thao tác thất bại. HTTP ${response.status}.`
                );
            }

            return result;
        },

        async updateItemQuantity(variantId, quantity) {
            if (!this.isAuthenticated) {
                const success = window.Caterin.Cart.updateQuantity(
                    variantId,
                    quantity
                );

                if (!success) {
                    throw new Error('Không thể cập nhật giỏ hàng.');
                }

                const items = window.Caterin.Cart.getItems()
                    .map(item => ({
                        variantId: Number(item.variantId),
                        quantity: Number(item.quantity)
                    }));

                return await this.request(
                    '/cart/items/guest',
                    'POST',
                    items
                );
            }

            return await this.request(
                `/cart/update/${variantId}`,
                'PUT',
                { quantity }
            );
        },
        updateCartItemElement(result, variantId) {
            if (!result || !Array.isArray(result.items)) {
                throw new Error('Dữ liệu giỏ hàng không hợp lệ.');
            }

            const item = result.items.find(
                x => Number(x.variantId) === Number(variantId)
            );

            if (!item) {
                throw new Error('Không tìm thấy sản phẩm trong giỏ hàng.');
            }

            const row = this.elements.items.querySelector(
                `[data-cart-product-id="${Number(variantId)}"]`
            );

            if (!row) {
                this.loadItems({ silent: true });
                return;
            }

            // Tạo DOM mới cho riêng sản phẩm được cập nhật.
            const newRow = this.createProductElement(item);

            // Thay thế duy nhất dòng sản phẩm đó.
            row.replaceWith(newRow);

            // Cập nhật dữ liệu trong bộ nhớ.
            const index = this.products.findIndex(
                x => Number(x.variantId) === Number(variantId)
            );

            if (index !== -1) {
                this.products[index] = item;
            }

            // Lưu kết quả mới nhất.
            this.cartResult = result;

            // Cập nhật tổng kết và badge Header.
            this.updateSummary(result.items);
            this.syncHeaderCount(result);
        },
        async removeCartItem(variantId) {
            if (!this.isAuthenticated) {
                const success = window.Caterin.Cart.remove(variantId);

                if (!success) {
                    throw new Error('Không thể xóa sản phẩm khỏi giỏ hàng.');
                }

                return;
            }

            await this.request(
                `/cart/remove/${variantId}`,
                'DELETE'
            );
        },

        async changeQuantity(variantId, action) {
            const product = this.products.find(
                item => Number(item.variantId) === Number(variantId)
            );

            if (!product) return;

            const currentQuantity = Number(product.quantity);
            const stock = Number(product.stockQuantity);

            if (action === 'increase') {
                if (!product.isAvailable || stock <= 0) {
                    this.showToast('Sản phẩm hiện không thể mua.', 'warning');
                    return;
                }

                if (currentQuantity >= stock) {
                    this.showToast(
                        'Bạn đã chọn số lượng tối đa còn hàng.',
                        'warning'
                    );
                    return;
                }

                const result = await this.updateItemQuantity(
                    variantId,
                    currentQuantity + 1
                );

                this.updateCartItemElement(result, variantId);
                return;
            }

            if (action === 'decrease') {
                if (currentQuantity <= 1) {
                    await this.removeItem(variantId);
                    return;
                }

                const result = await this.updateItemQuantity(
                    variantId,
                    currentQuantity - 1
                );

                this.updateCartItemElement(result, variantId);
            }
        },

        async removeItem(variantId) {
            const confirmed = await this.confirm(
                'Xóa sản phẩm?',
                'Bạn có chắc chắn muốn xóa sản phẩm này khỏi giỏ hàng?'
            );

            if (!confirmed) return;

            await this.removeCartItem(variantId);

            if (this.isAuthenticated) {
                await this.loadItems({ silent: true });
            }

            this.showToast('Đã xóa sản phẩm khỏi giỏ hàng.');
        },

        async clearCart() {
            if (!this.products.length || this.isUpdating) return;

            this.isUpdating = true;

            try {
                const confirmed = await this.confirm(
                    'Xóa giỏ hàng?',
                    'Bạn có chắc chắn muốn xóa tất cả sản phẩm khỏi giỏ hàng?'
                );

                if (!confirmed) return;

                if (this.isAuthenticated) {
                    await this.request(
                        '/cart/clear',
                        'DELETE'
                    );

                    await this.loadItems();
                } else {
                    const success = window.Caterin.Cart.clear();

                    if (!success) {
                        throw new Error('Không thể xóa giỏ hàng.');
                    }
                }

                this.showToast('Đã xóa toàn bộ giỏ hàng.');
            } catch (error) {
                console.error('Clear cart error:', error);

                this.showToast(
                    error.message || 'Không thể xóa giỏ hàng.',
                    'error'
                );
            } finally {
                this.isUpdating = false;
            }
        },

        confirm(title, text) {
            if (window.Swal) {
                return window.Swal.fire({
                    title,
                    text,
                    icon: 'warning',
                    showCancelButton: true,
                    confirmButtonText: 'Đồng ý',
                    cancelButtonText: 'Hủy',
                    confirmButtonColor: '#1F9345',
                    cancelButtonColor: '#9CA3AF',
                    reverseButtons: true
                }).then(result => result.isConfirmed);
            }

            return Promise.resolve(window.confirm(`${title}\n${text}`));
        },

        showToast(message, icon = 'success') {
            if (!window.Swal) return;

            window.Swal.fire({
                toast: true,
                position: 'top-end',
                icon,
                title: message,
                showConfirmButton: false,
                timer: 2500,
                timerProgressBar: true
            });
        },

        showLoading() {
            this.elements.loading.classList.remove('hidden');
            this.elements.items.classList.add('hidden');
            this.elements.empty.classList.add('hidden');
            this.elements.error.classList.add('hidden');
        },

        showEmpty() {
            this.elements.loading.classList.add('hidden');
            this.elements.items.classList.add('hidden');
            this.elements.empty.classList.remove('hidden');
            this.elements.error.classList.add('hidden');
            this.elements.clearButton?.classList.add('hidden');
        },

        showError() {
            this.elements.loading.classList.add('hidden');
            this.elements.items.classList.add('hidden');
            this.elements.empty.classList.add('hidden');
            this.elements.error.classList.remove('hidden');
            this.elements.clearButton?.classList.add('hidden');
        },

        formatPrice(value) {
            return new Intl.NumberFormat('vi-VN', {
                style: 'currency',
                currency: 'VND',
                maximumFractionDigits: 0
            }).format(Number(value) || 0);
        }
    };

    document.addEventListener('DOMContentLoaded', () => {
        CartPage.init();
    });
})();
