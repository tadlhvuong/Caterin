
(function (window) {
    'use strict';

    window.Caterin = window.Caterin || {};

    const STORAGE_KEY = 'caterin_wishlist';
    const EVENT_NAME = 'caterin:wishlist-updated';

    const Wishlist = {
        getItems: function () {
            try {
                const raw = localStorage.getItem(STORAGE_KEY);

                if (!raw) return [];

                const items = JSON.parse(raw);

                if (!Array.isArray(items)) return [];

                // Chuẩn hóa và loại bỏ ProductId không hợp lệ/trùng lặp.
                const uniqueItems = new Map();

                items.forEach(item => {
                    const id = Number(item?.id);

                    if (
                        !Number.isSafeInteger(id) ||
                        id <= 0 ||
                        uniqueItems.has(id)
                    ) {
                        return;
                    }

                    uniqueItems.set(id, {
                        id,
                        name: String(item.name || ''),
                        price: Number(item.price) || 0,
                        image: String(item.image || ''),
                        slug: String(item.slug || '')
                    });
                });

                return Array.from(uniqueItems.values());
            } catch (error) {
                console.error('Cannot read wishlist:', error);
                return [];
            }
        },

        save: function (items) {
            try {
                const normalized = [];
                const seen = new Set();

                items.forEach(item => {
                    const id = Number(item?.id);

                    if (
                        !Number.isSafeInteger(id) ||
                        id <= 0 ||
                        seen.has(id)
                    ) {
                        return;
                    }

                    seen.add(id);

                    normalized.push({
                        id,
                        name: String(item.name || ''),
                        price: Number(item.price) || 0,
                        image: String(item.image || ''),
                        slug: String(item.slug || '')
                    });
                });

                localStorage.setItem(
                    STORAGE_KEY,
                    JSON.stringify(normalized)
                );

                this.refresh();

                return true;
            } catch (error) {
                console.error('Cannot save wishlist:', error);
                return false;
            }
        },

        add: function (product) {
            if (!product) return false;

            const id = Number(product.id);

            if (!Number.isSafeInteger(id) || id <= 0) {
                return false;
            }

            const items = this.getItems();

            if (items.some(item => item.id === id)) {
                return false;
            }

            items.push({
                id,
                name: product.name || '',
                price: Number(product.price) || 0,
                image: product.image || '',
                slug: product.slug || ''
            });

            return this.save(items);
        },

        remove: function (productId) {
            const id = Number(productId);

            if (!Number.isSafeInteger(id) || id <= 0) {
                return false;
            }

            const items = this.getItems();
            const filtered = items.filter(item => item.id !== id);

            if (filtered.length === items.length) {
                return false;
            }

            return this.save(filtered);
        },

        toggle: async function (product) {
            if (!product) return null;

            const id = Number(product.id);

            if (!Number.isSafeInteger(id) || id <= 0) {
                return null;
            }

            // Guest: chỉ thao tác LocalStorage.
            if (!window.Caterin.Auth?.isAuthenticated) {
                const exists = this.getItems().some(item => item.id === id);

                if (exists) {
                    return this.remove(id) ? false : null;
                }

                return this.add(product) ? true : null;
            }

            // Member: kiểm tra trạng thái từ Server.
            try {
                const isWishlisted = await this.contains(id);

                const response = await fetch(
                    isWishlisted
                        ? `/wishlist/remove/${id}`
                        : `/wishlist/add/${id}`,
                    {
                        method: isWishlisted ? 'DELETE' : 'POST',
                        headers: {
                            'Accept': 'application/json'
                        },
                        cache: 'no-store'
                    }
                );

                const result = await response.json().catch(() => null);

                if (!response.ok) {
                    throw new Error(
                        result?.message ||
                        `Không thể cập nhật Wishlist. HTTP ${response.status}.`
                    );
                }

                const newState = !isWishlisted;
                const totalItems = Number(result?.totalItems);

                this.setProductState(
                    id,
                    newState,
                    Number.isSafeInteger(totalItems) && totalItems >= 0
                        ? totalItems
                        : undefined
                );

                // Nếu API không trả tổng số lượng thì đồng bộ lại từ Server.
                if (!Number.isSafeInteger(totalItems) || totalItems < 0) {
                    await this.syncMemberUI();
                }

                window.dispatchEvent(
                    new CustomEvent('caterin:wishlist-member-updated', {
                        detail: {
                            productId: id,
                            isWishlisted: newState,
                            totalItems: Number.isSafeInteger(totalItems)
                                ? totalItems
                                : undefined
                        }
                    })
                );

                return newState;

            } catch (error) {
                console.error('Wishlist toggle error:', error);
                throw error;
            }
        },

        contains: async function (productId) {
            const id = Number(productId);

            if (!Number.isSafeInteger(id) || id <= 0) {
                return false;
            }

            const isAuthenticated = document.body.dataset.isAuthenticated === 'true';

            if (!isAuthenticated) {
                return this.getItems().some(item => item.id === id);
            }

            const response = await fetch(
                `/wishlist/contains/${id}`,
                {
                    method: 'GET',
                    headers: {
                        'Accept': 'application/json'
                    },
                    cache: 'no-store'
                }
            );

            const result = await response.json().catch(() => null);

            if (!response.ok) {
                throw new Error(
                    result?.message ||
                    `Không thể kiểm tra Wishlist. HTTP ${response.status}.`
                );
            }

            return result?.isWishlisted === true;
        },

        clear: function () {
            try {
                localStorage.removeItem(STORAGE_KEY);
                this.refresh();
                return true;
            } catch (error) {
                console.error('Cannot clear wishlist:', error);
                return false;
            }
        },

        getCount: function () {
            return this.getItems().length;
        },

        updateCount: function (count) {
            document.querySelectorAll('[data-wishlist-count]')
                .forEach(element => {
                    element.textContent = count;
                    element.classList.toggle('hidden', count === 0);
                });
        },

        updateButtons: function (productIds) {
            const ids = new Set(
                productIds.map(id => String(id))
            );

            document.querySelectorAll('[data-wishlist-product-id]')
                .forEach(button => {
                    const id = String(button.dataset.wishlistProductId);
                    const active = ids.has(id);

                    button.setAttribute('aria-pressed', String(active));
                    button.classList.toggle('active', active);
                    button.classList.toggle('text-red-500', active);

                    const icon = button.querySelector('.ph-heart');

                    if (icon) {
                        icon.classList.toggle('ph-fill', active);
                        icon.classList.toggle('ph', !active);
                    }
                });
        },

        setProductState: function (productId, isWishlisted, totalItems) {
            document.querySelectorAll('[data-wishlist-product-id]')
                .forEach(button => {
                    if (Number(button.dataset.wishlistProductId) !== Number(productId)) {
                        return;
                    }

                    button.setAttribute('aria-pressed', String(isWishlisted));
                    button.classList.toggle('active', isWishlisted);
                    button.classList.toggle('text-red-500', isWishlisted);

                    const icon = button.querySelector('.ph-heart');

                    if (icon) {
                        icon.classList.toggle('ph-fill', isWishlisted);
                        icon.classList.toggle('ph', !isWishlisted);
                    }
                });

            if (Number.isSafeInteger(Number(totalItems))) {
                this.updateCount(Number(totalItems));
            }
        },

        updateUI: function (items) {
            this.updateButtons(items.map(item => item.id));
            this.updateCount(items.length);
        },
        syncMemberUI: async function () {
            try {
                const response = await fetch('/wishlist/items', {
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
                        `Không thể tải Wishlist. HTTP ${response.status}.`
                    );
                }

                const items = Array.isArray(result?.items)
                    ? result.items
                    : [];

                const productIds = items
                    .map(item => Number(item.productId))
                    .filter(id =>
                        Number.isSafeInteger(id) && id > 0
                    );

                this.updateButtons(productIds);
                this.updateCount(
                    Number.isSafeInteger(Number(result?.totalItems))
                        ? Number(result.totalItems)
                        : items.length
                );

                return true;
            } catch (error) {
                console.error('Wishlist member sync error:', error);
                return false;
            }
        },
        refresh: function () {
            const items = this.getItems();

            this.updateUI(items);

            window.dispatchEvent(
                new CustomEvent(EVENT_NAME, {
                    detail: {
                        count: items.length,
                        items
                    }
                })
            );

            return items;
        }
    };

    window.Caterin.Wishlist = Wishlist;

    // Đồng bộ thay đổi từ tab trình duyệt khác.
    window.addEventListener('storage', event => {
        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        if (!isAuthenticated && event.key === STORAGE_KEY) {
            Wishlist.refresh();
        }
    });

    // Khởi tạo trạng thái ban đầu.
    // Khởi tạo trạng thái ban đầu.
    async function initializeWishlist() {
        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        if (isAuthenticated) {
            await Wishlist.syncMemberUI();
        } else {
            Wishlist.refresh();
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener(
            'DOMContentLoaded',
            initializeWishlist,
            { once: true }
        );
    } else {
        initializeWishlist();
    }

})(window);
