
'use strict';

(() => {
    if (window.Caterin?.ProductActionInitialized) return;

    window.Caterin = window.Caterin || {};
    window.Caterin.ProductActionInitialized = true;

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
        } else {
            console.info(message);
        }
    }

    // Cart module là nơi duy nhất xử lý Cart API / LocalStorage.
    window.Caterin.addToCart = async function (variantId, quantity = 1) {
        const cart = window.Caterin.Cart;

        if (!cart) {
            throw new Error('Cart module chưa được tải.');
        }

        return await cart.add(variantId, quantity);
    };

    document.addEventListener('click', async event => {
        const target = event.target;

        if (!(target instanceof Element)) return;

        // Add to Cart.
        const cartButton = target.closest('[data-add-to-cart]');

        if (cartButton) {
            event.preventDefault();

            if (cartButton.disabled || cartButton.dataset.loading === 'true') {
                return;
            }

            const product = getProductData(cartButton);

            cartButton.dataset.loading = 'true';
            cartButton.disabled = true;

            try {
                await window.Caterin.addToCart(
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
            } finally {
                delete cartButton.dataset.loading;
                cartButton.disabled = false;
            }

            return;
        }

        // Wishlist.
        const wishlistButton = target.closest(
            '[data-wishlist-product-id]'
        );

        if (!wishlistButton) return;

        event.preventDefault();

        if (
            wishlistButton.disabled ||
            wishlistButton.dataset.loading === 'true'
        ) {
            return;
        }

        const wishlist = window.Caterin.Wishlist;

        if (!wishlist) {
            notify('Wishlist module chưa được tải.', 'error');
            return;
        }

        const product = getProductData(wishlistButton);

        if (!product.id) {
            notify('Không tìm thấy ID sản phẩm.', 'error');
            return;
        }

        wishlistButton.dataset.loading = 'true';
        wishlistButton.disabled = true;

        try {
            const added = await wishlist.toggle(product);

            if (added === null) {
                throw new Error('Không thể cập nhật danh sách yêu thích.');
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
                error.message || 'Không thể cập nhật danh sách yêu thích.',
                'error'
            );
        } finally {
            delete wishlistButton.dataset.loading;
            wishlistButton.disabled = false;
        }
    });
})();
