(function (window) {
    'use strict';

    window.Caterin = window.Caterin || {};
    window.Caterin.Auth = {
        isAuthenticated:
            document.body.dataset.isAuthenticated === 'true'
    };
    const STORAGE_KEY = 'caterin_cart';

    const Cart = {
        getItems: function () {
            try {
                const raw = localStorage.getItem(STORAGE_KEY);

                if (!raw) return [];

                const items = JSON.parse(raw);

                if (!Array.isArray(items)) return [];

                return items
                    .filter(x =>
                        Number.isSafeInteger(x.variantId) &&
                        x.variantId > 0 &&
                        Number.isSafeInteger(x.quantity) &&
                        x.quantity > 0
                    )
                    .map(x => ({
                        variantId: x.variantId,
                        quantity: x.quantity
                    }));
            } catch (error) {
                console.error('Cannot read cart:', error);
                return [];
            }
        },

        save: function (items) {
            try {
                const normalized = items
                    .filter(x =>
                        Number.isSafeInteger(x.variantId) &&
                        x.variantId > 0 &&
                        Number.isSafeInteger(x.quantity) &&
                        x.quantity > 0
                    )
                    .map(x => ({
                        variantId: x.variantId,
                        quantity: x.quantity
                    }));

                localStorage.setItem(
                    STORAGE_KEY,
                    JSON.stringify(normalized)
                );

                this.refresh();

                return true;
            } catch (error) {
                console.error('Cannot save cart:', error);
                return false;
            }
        },

        add: async function (variantId, quantity = 1) {
            variantId = Number(variantId);
            quantity = Number(quantity);

            if (
                !Number.isSafeInteger(variantId) ||
                variantId <= 0 ||
                !Number.isSafeInteger(quantity) ||
                quantity <= 0
            ) {
                throw new Error('Thông tin sản phẩm không hợp lệ.');
            }

            // Member: lưu vào database thông qua API.
            if (window.Caterin.Auth.isAuthenticated) {
                const response = await fetch('/cart/add', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'Accept': 'application/json'
                    },
                    body: JSON.stringify({
                        variantId,
                        quantity
                    })
                });

                const result = await response.json().catch(() => null);

                if (!response.ok) {
                    throw new Error(
                        result?.message ||
                        'Không thể thêm sản phẩm vào giỏ hàng.'
                    );
                }

                if (Number.isSafeInteger(Number(result?.totalQuantity))) {
                    this.updateCount(result.totalQuantity);
                } else {
                    await this.syncMemberUI();
                }

                return result;
            }

            // Guest: lưu vào LocalStorage.
            const items = this.getItems();

            const existing = items.find(
                x => x.variantId === variantId
            );

            if (existing) {
                existing.quantity += quantity;
            } else {
                items.push({
                    variantId,
                    quantity
                });
            }

            if (!this.save(items)) {
                throw new Error('Không thể lưu sản phẩm vào giỏ hàng.');
            }

            return true;
        },

        updateQuantity: function (variantId, quantity) {
            variantId = Number(variantId);
            quantity = Number(quantity);

            if (!Number.isSafeInteger(variantId) || variantId <= 0) {
                return false;
            }

            if (!Number.isSafeInteger(quantity) || quantity <= 0) {
                return this.remove(variantId);
            }

            const items = this.getItems();
            const existing = items.find(
                x => x.variantId === variantId
            );

            if (!existing) return false;

            existing.quantity = quantity;

            return this.save(items);
        },
        updateCount: function (count) {
            const total = Number(count);

            const safeTotal = Number.isSafeInteger(total) && total > 0
                ? total
                : 0;

            document.querySelectorAll('[data-cart-count]')
                .forEach(element => {
                    element.textContent = safeTotal;
                    element.classList.toggle('hidden', safeTotal === 0);
                });
        },

        syncMemberUI: async function () {
            try {
                const response = await fetch('/cart/items', {
                    method: 'GET',
                    headers: {
                        'Accept': 'application/json'
                    },
                    cache: 'no-store'
                });

                const result = await response.json().catch(() => null);

                if (!response.ok) {
                    throw new Error(
                        result?.message ||
                        `Không thể tải giỏ hàng. HTTP ${response.status}.`
                    );
                }

                this.updateCount(result?.totalQuantity ?? 0);

                return true;
            } catch (error) {
                console.error('Cart member sync error:', error);
                return false;
            }
        },
        remove: function (variantId) {
            variantId = Number(variantId);

            const items = this.getItems().filter(
                x => x.variantId !== variantId
            );

            return this.save(items);
        },

        clear: function () {
            try {
                localStorage.removeItem(STORAGE_KEY);
                this.refresh();
                return true;
            } catch (error) {
                console.error('Cannot clear cart:', error);
                return false;
            }
        },

        getCount: function () {
            return this.getItems().reduce(
                (total, item) => total + item.quantity,
                0
            );
        },

        refresh: function () {
            const items = this.getItems();
            const count = items.reduce(
                (total, item) => total + item.quantity,
                0
            );

            this.updateCount(count);

            window.dispatchEvent(
                new CustomEvent('caterin:cart-updated', {
                    detail: {
                        count,
                        items
                    }
                })
            );

            return items;
        }
    };

    window.Caterin.Cart = Cart;
    // Đồng bộ thay đổi từ tab trình duyệt khác.
    window.addEventListener('storage', event => {
        if (event.key !== STORAGE_KEY) return;

        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        if (!isAuthenticated) {
            Cart.refresh();
        }
    });

    // Khởi tạo trạng thái Cart.
    async function initializeCart() {
        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        if (isAuthenticated) {
            await Cart.syncMemberUI();
        } else {
            Cart.refresh();
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener(
            'DOMContentLoaded',
            initializeCart,
            { once: true }
        );
    } else {
        initializeCart();
    }
})(window);