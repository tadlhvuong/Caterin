
'use strict';

(() => {
    const WishlistPage = {
        elements: {},
        items: [],
        isAuthenticated: false,
        loadVersion: 0,

        init() {
            this.cacheElements();

            this.isAuthenticated =
                document.body.dataset.isAuthenticated === 'true';

            if (
                !this.elements.grid ||
                !this.elements.template ||
                !window.Caterin?.Wishlist
            ) {
                console.error('Wishlist page chưa được khởi tạo đầy đủ.');
                return;
            }

            this.bindEvents();
            this.loadItems();
        },

        cacheElements() {
            this.elements = {
                grid: document.getElementById('wishlistGrid'),
                total: document.getElementById('wishlistTotal'),
                empty: document.getElementById('wishlistEmpty'),
                loading: document.getElementById('wishlistLoading'),
                error: document.getElementById('wishlistError'),
                errorMessage: document.getElementById('wishlistErrorMessage'),
                retry: document.getElementById('wishlistRetry'),
                template: document.getElementById('wishlistCardTemplate')
            };
        },

        bindEvents() {
            // Guest thay đổi Wishlist trong LocalStorage.
            window.addEventListener('caterin:wishlist-updated', () => {
                if (!this.isAuthenticated) {
                    this.loadItems();
                }
            });

            // Member thay đổi Wishlist trong Database.
            window.addEventListener('caterin:wishlist-member-updated', () => {
                if (this.isAuthenticated) {
                    this.loadItems();
                }
            });

            this.elements.retry?.addEventListener('click', () => {
                this.loadItems();
            });
        },

        async loadItems() {
            const version = ++this.loadVersion;

            this.showLoading();

            try {
                let items = [];

                if (this.isAuthenticated) {
                    items = await this.loadMemberItems();
                } else {
                    items = this.loadGuestItems();
                }

                // Bỏ qua response cũ nếu có request mới hơn.
                if (version !== this.loadVersion) return;

                this.items = items;
                this.render();

                this.hideLoading();
            } catch (error) {
                if (version !== this.loadVersion) return;

                console.error('Load Wishlist error:', error);

                this.showError(
                    error.message || 'Không thể tải danh sách yêu thích.'
                );
            }
        },

        async loadMemberItems() {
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

            if (!Array.isArray(result?.items)) {
                throw new Error('Dữ liệu Wishlist không hợp lệ.');
            }

            return result.items
                .map(item => this.normalizeItem(item, true))
                .filter(Boolean);
        },

        loadGuestItems() {
            const wishlist = window.Caterin?.Wishlist;

            if (!wishlist || typeof wishlist.getItems !== 'function') {
                throw new Error('Wishlist module chưa được tải.');
            }

            return wishlist.getItems()
                .map(item => this.normalizeItem(item, false))
                .filter(Boolean);
        },

        normalizeItem(item, isMember) {
            const id = Number(
                isMember ? item.productId : item.id
            );

            if (!Number.isSafeInteger(id) || id <= 0) {
                return null;
            }

            return {
                id,
                name: String(item.name || ''),
                slug: String(item.slug || ''),
                image: String(item.image || ''),
                price: item.price == null
                    ? null
                    : Number(item.price),
                status: item.status
            };
        },

        render() {
            const { grid, total, empty } = this.elements;

            const fragment = document.createDocumentFragment();

            this.items.forEach(item => {
                const card = this.createProductCard(item);

                if (card) {
                    fragment.appendChild(card);
                }
            });

            grid.replaceChildren(fragment);

            if (total) {
                total.textContent = String(this.items.length);
            }

            const isEmpty = this.items.length === 0;

            grid.classList.toggle('hidden', isEmpty);
            empty?.classList.toggle('hidden', !isEmpty);
        },

        createProductCard(item) {
            const template = this.elements.template;
            const card = template.content.firstElementChild.cloneNode(true);

            const productUrl = item.slug
                ? `/product/${encodeURIComponent(item.slug)}`
                : '/shop';

            card.dataset.productName = item.name;
            card.dataset.productPrice = item.price ?? '';
            card.dataset.productImage = item.image;
            card.dataset.productSlug = item.slug;
            card.dataset.wishlistCardId = String(item.id);

            const productLink = card.querySelector('[data-product-link]');
            const nameLink = card.querySelector('[data-product-name-link]');
            const detailLink = card.querySelector('[data-product-detail]');
            const image = card.querySelector('[data-product-image]');
            const removeButton = card.querySelector('[data-wishlist-product-id]');
            const price = card.querySelector('[data-product-price]');
            const status = card.querySelector('[data-product-status]');

            productLink.href = productUrl;
            nameLink.href = productUrl;
            nameLink.textContent = item.name || 'Sản phẩm Caterin';
            detailLink.href = productUrl;

            removeButton.dataset.wishlistProductId = String(item.id);
            removeButton.setAttribute(
                'aria-label',
                `Xóa ${item.name || 'sản phẩm'} khỏi yêu thích`
            );

            if (item.image) {
                image.src = item.image;
                image.alt = item.name || 'Sản phẩm Caterin';
            } else {
                image.remove();
            }

            if (item.price !== null && Number.isFinite(item.price)) {
                price.textContent =
                    `${new Intl.NumberFormat('vi-VN').format(item.price)}đ`;
            } else {
                price.textContent = 'Liên hệ';
            }

            // ProductStatus.Active = 1.
            if (
                item.status !== undefined &&
                item.status !== null &&
                Number(item.status) !== 1
            ) {
                status.textContent = 'Hiện không khả dụng';
                status.classList.remove('hidden');
            }

            return card;
        },

        showLoading() {
            this.elements.loading?.classList.remove('hidden');
            this.elements.error?.classList.add('hidden');
            this.elements.grid?.classList.add('hidden');
            this.elements.empty?.classList.add('hidden');
        },

        hideLoading() {
            this.elements.loading?.classList.add('hidden');
        },

        showError(message) {
            this.hideLoading();

            this.elements.grid?.classList.add('hidden');
            this.elements.empty?.classList.add('hidden');
            this.elements.error?.classList.remove('hidden');

            if (this.elements.errorMessage) {
                this.elements.errorMessage.textContent = message;
            }
        }
    };

    if (document.readyState === 'loading') {
        document.addEventListener(
            'DOMContentLoaded',
            () => WishlistPage.init(),
            { once: true }
        );
    } else {
        WishlistPage.init();
    }
})();
