
'use strict';

(() => {
    console.log('PRODUCT-ACTION');

    /**
     * Lấy thông tin sản phẩm từ button hoặc product card.
     */
    function getProductData(button) {
        const card = button.closest('[data-product-card]');
        const source = card || button;

        return {
            id: button.dataset.productId ||
                button.dataset.wishlistProductId,

            variantId: button.dataset.variantId || '',

            name: source.dataset.productName ||
                button.dataset.productName || '',

            price: source.dataset.productPrice ||
                button.dataset.productPrice || 0,

            image: source.dataset.productImage ||
                button.dataset.productImage || '',

            slug: source.dataset.productSlug ||
                button.dataset.productSlug || ''
        };
    }

    /**
     * Hiển thị thông báo.
     */
    function notify(message, icon = 'success') {
        if (window.Swal) {
            window.Swal.fire({
                toast: true,
                position: 'top-end',
                icon,
                title: message,
                showConfirmButton: false,
                timer: 2200,
                timerProgressBar: true
            });

            return;
        }

        console.info(message);
    }

    /**
     * Xử lý thêm giỏ hàng và Wishlist.
     */
    window.Caterin = window.Caterin || {};

    window.Caterin.addToCart = async function (variantId, quantity = 1) {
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

        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        if (isAuthenticated) {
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
            const cart = window.Caterin?.Cart;

            if (!cart) {
                console.error('Cart module chưa được tải.');
                return result;
            }

            if (Number.isSafeInteger(Number(result?.totalQuantity))) {
                cart.updateCount(result.totalQuantity);
            } else {
                await cart.syncMemberUI();
            }

            return result;
        }

        const cart = window.Caterin.Cart;

        if (!cart) {
            throw new Error('Cart module chưa được tải.');
        }

        const added = cart.add(variantId, quantity);

        if (!added) {
            throw new Error('Không thể thêm sản phẩm vào giỏ hàng.');
        }

        return true;
    };

    async function toggleWishlist(product) {
        const productId = Number(product.id);

        if (!Number.isSafeInteger(productId) || productId <= 0) {
            throw new Error('Sản phẩm không hợp lệ.');
        }

        const isAuthenticated =
            document.body.dataset.isAuthenticated === 'true';

        const wishlist = window.Caterin?.Wishlist;

        if (!wishlist) {
            throw new Error('Wishlist module chưa được tải.');
        }

        // Guest: thao tác LocalStorage.
        if (!isAuthenticated) {
            const result = await wishlist.toggle(product);

            if (result === null) {
                throw new Error('Không thể cập nhật danh sách yêu thích.');
            }

            return result;
        }

        // Member: xác định trạng thái hiện tại từ Server.
        const isWishlisted = await wishlist.contains(productId);

        const url = isWishlisted
            ? `/wishlist/remove/${productId}`
            : `/wishlist/add/${productId}`;

        const response = await fetch(url, {
            method: isWishlisted ? 'DELETE' : 'POST',
            headers: {
                'Accept': 'application/json'
            },
            cache: 'no-store'
        });

        const responseText = await response.text();

        let result = null;

        try {
            result = responseText ? JSON.parse(responseText) : null;
        } catch {
            console.error('Wishlist API returned non-JSON response:', responseText);
        }

        if (!response.ok) {
            throw new Error(
                result?.message ||
                `Không thể cập nhật Wishlist. HTTP ${response.status}.`
            );
        }

        const added = !isWishlisted;

        wishlistButtonState(productId, added);

        window.dispatchEvent(
            new CustomEvent('caterin:wishlist-member-updated', {
                detail: {
                    productId,
                    isWishlisted: added,
                    totalItems: result?.totalItems
                }
            })
        );

        return added;
    }
    function wishlistButtonState(productId, isWishlisted, totalItems) {
        window.Caterin?.Wishlist?.setProductState(
            productId,
            isWishlisted,
            totalItems
        );
    }

    document.addEventListener('click', async event => {
        const target = event.target;

        if (!(target instanceof Element)) return;

        // Thêm vào giỏ hàng.
        const cartButton = target.closest('[data-add-to-cart]');

        if (cartButton) {
            event.preventDefault();

            try {
                const product = getProductData(cartButton);

                const result = await window.Caterin.addToCart(
                    product.variantId,
                    1
                );

                notify('Đã thêm sản phẩm vào giỏ hàng.');

            } catch (error) {
                console.error('Add to cart error:', error);

                notify(
                    error.message || 'Không thể thêm sản phẩm vào giỏ hàng.',
                    'error'
                );
            }

            return;
        }

        // Thêm hoặc xóa Wishlist.
        const wishlistButton = target.closest(
            '[data-wishlist-product-id]'
        );

        if (!wishlistButton) return;

        event.preventDefault();

        if (!window.Caterin?.Wishlist) {
            console.error('Wishlist module chưa được tải.');
            return;
        }

        try {
            const product = getProductData(wishlistButton);

            if (!product.id) {
                console.error('Không tìm thấy ID sản phẩm.');
                return;
            }

            const added = await toggleWishlist(product);

            if (added === null) {
                notify(
                    'Không thể cập nhật danh sách yêu thích.',
                    'error'
                );
                return;
            }

            notify(
                added
                    ? 'Đã thêm vào danh sách yêu thích.'
                    : 'Đã xóa khỏi danh sách yêu thích.',
                added ? 'success' : 'info'
            );

        } catch (error) {
            console.error('Wishlist error:', error);

            notify(
                'Không thể cập nhật danh sách yêu thích.',
                'error'
            );
        }
    });

})();
