
'use strict';

(() => {
    const modal = document.getElementById('productVariantModal');
    const panel = document.getElementById('productVariantPanel');

    if (!modal || !panel) return;

    const elements = {
        image: document.getElementById('productVariantImage'),
        badge: document.getElementById('productVariantBadge'),
        category: document.getElementById('productVariantCategory'),
        name: document.getElementById('productVariantProductName'),
        list: document.getElementById('productVariantList'),
        price: document.getElementById('productVariantPrice'),
        comparePrice: document.getElementById('productVariantComparePrice'),
        stock: document.getElementById('productVariantStock'),
        quantity: document.getElementById('productVariantQuantity'),
        addButton: document.getElementById('productVariantAddButton')
    };

    // Kiểm tra các thành phần bắt buộc.
    if (Object.values(elements).some(element => !element)) {
        console.warn('Product Variant Modal thiếu thành phần HTML.');
        return;
    }

    const ANIMATION_DURATION = 300;

    let variants = [];
    let selectedVariant = null;
    let currentOptions = {};

    let lastFocusedElement = null;
    let scrollPosition = 0;
    let closeTimer = null;

    let isClosing = false;
    let isAdding = false;

    const formatPrice = price => {
        return new Intl.NumberFormat('vi-VN', {
            style: 'currency',
            currency: 'VND'
        }).format(Number(price) || 0);
    };

    const getValue = (object, camel, pascal) => {
        return object?.[camel] ?? object?.[pascal];
    };

    const getVariantImage = variant => {
        return getValue(variant, 'imageUrl', 'ImageUrl') || '';
    };

    const normalizeVariant = variant => {
        const quantity = Math.max(
            0,
            Number(getValue(variant, 'quantity', 'Quantity')) || 0
        );

        const inStockValue = getValue(
            variant,
            'inStock',
            'InStock'
        );

        return {
            id: Number(getValue(variant, 'id', 'Id')),

            name: getValue(variant, 'name', 'Name') || '',

            sku: getValue(variant, 'sku', 'Sku') || '',

            price: Math.max(
                0,
                Number(getValue(variant, 'price', 'Price')) || 0
            ),

            compareAtPrice: Math.max(
                0,
                Number(
                    getValue(
                        variant,
                        'compareAtPrice',
                        'CompareAtPrice'
                    )
                ) || 0
            ),

            quantity,

            inStock: inStockValue == null
                ? quantity > 0
                : Boolean(inStockValue),

            isDefault: Boolean(
                getValue(variant, 'isDefault', 'IsDefault')
            ),

            displayOrder: Number(
                getValue(variant, 'displayOrder', 'DisplayOrder')
            ) || 0,

            imageUrl: getVariantImage(variant)
        };
    };

    const isAvailable = variant => {
        return Boolean(
            variant &&
            variant.inStock &&
            variant.quantity > 0
        );
    };

    const setBodyScrollLocked = locked => {
        if (locked) {
            scrollPosition = window.scrollY;

            document.body.style.position = 'fixed';
            document.body.style.top = `-${scrollPosition}px`;
            document.body.style.left = '0';
            document.body.style.right = '0';
            document.body.style.width = '100%';

            return;
        }

        document.body.style.position = '';
        document.body.style.top = '';
        document.body.style.left = '';
        document.body.style.right = '';
        document.body.style.width = '';

        window.scrollTo(0, scrollPosition);
    };

    const setPanelVisible = visible => {
        if (visible) {
            panel.classList.remove(
                'translate-y-full',
                'opacity-0',
                'sm:scale-95'
            );

            panel.classList.add(
                'translate-y-0',
                'opacity-100',
                'sm:scale-100'
            );

            return;
        }

        panel.classList.add(
            'translate-y-full',
            'opacity-0',
            'sm:scale-95'
        );

        panel.classList.remove(
            'translate-y-0',
            'opacity-100',
            'sm:scale-100'
        );
    };

    const showModal = trigger => {
        if (closeTimer) {
            clearTimeout(closeTimer);
            closeTimer = null;
        }

        isClosing = false;

        lastFocusedElement = trigger || document.activeElement;

        setBodyScrollLocked(true);

        document.querySelector('.mobile-bottom-tabbar')
            ?.classList.add('hidden');

        modal.classList.remove(
            'hidden',
            'invisible',
            'pointer-events-none'
        );

        modal.classList.add('flex');

        modal.setAttribute('aria-hidden', 'false');
        modal.removeAttribute('inert');

        setPanelVisible(false);

        requestAnimationFrame(() => {
            requestAnimationFrame(() => {
                if (isClosing) return;

                modal.classList.add('is-open');
                setPanelVisible(true);

                modal.querySelector('[data-modal-dismiss]')
                    ?.focus({ preventScroll: true });
            });
        });
    };

    const hideModal = () => {
        if (
            modal.classList.contains('hidden') ||
            isClosing
        ) {
            return;
        }

        isClosing = true;

        // 1. Chuyển focus ra ngoài popup trước.
        if (modal.contains(document.activeElement)) {
            if (lastFocusedElement?.isConnected) {
                lastFocusedElement.focus({
                    preventScroll: true
                });
            } else {
                document.activeElement.blur();
            }
        }

        // 2. Sau đó mới ẩn popup với Accessibility.
        modal.setAttribute('aria-hidden', 'true');
        modal.setAttribute('inert', '');

        // 3. Chạy animation đóng.
        modal.classList.remove('is-open');

        setPanelVisible(false);

        setBodyScrollLocked(false);

        document.querySelector('.mobile-bottom-tabbar')
            ?.classList.remove('hidden');

        // 4. Ẩn hoàn toàn sau animation.
        closeTimer = setTimeout(() => {
            modal.classList.add('hidden');

            modal.classList.remove(
                'flex',
                'invisible',
                'pointer-events-none'
            );

            closeTimer = null;
            isClosing = false;

            lastFocusedElement = null;
        }, ANIMATION_DURATION);
    };

    const updateImage = variant => {
        const variantImage = getVariantImage(variant);

        const fallbackImage =
            elements.image.dataset.fallback || '';

        elements.image.src =
            variantImage || fallbackImage;

        elements.image.alt =
            variant?.name ||
            currentOptions.product.name ||
            '';
    };

    const renderVariants = () => {
        elements.list.innerHTML = '';

        variants.forEach(variant => {
            const available = isAvailable(variant);

            const selected =
                selectedVariant?.id === variant.id;

            const button = document.createElement('button');

            button.type = 'button';
            button.disabled = !available;

            button.setAttribute(
                'aria-pressed',
                String(selected)
            );

            button.className = [
                'rounded-xl border p-3 text-left transition',
                selected
                    ? 'border-green-600 bg-green-50 ring-1 ring-green-600'
                    : 'border-gray-200 bg-white hover:border-green-400',
                !available
                    ? 'cursor-not-allowed opacity-50'
                    : ''
            ].join(' ');

            const name = document.createElement('div');

            name.className =
                'text-sm font-semibold text-gray-800';

            name.textContent = variant.name;

            const price = document.createElement('div');

            price.className =
                'mt-1 text-sm font-bold text-green-700';

            price.textContent = formatPrice(variant.price);

            const stock = document.createElement('div');

            stock.className =
                'mt-1 text-xs text-gray-500';

            stock.textContent = available
                ? `Còn ${variant.quantity} sản phẩm`
                : 'Tạm hết hàng';

            button.append(name, price, stock);

            button.addEventListener('click', () => {
                if (!available || isAdding) return;

                selectedVariant = variant;

                // Cập nhật ảnh theo variant đang chọn.
                updateImage(selectedVariant);

                // Reset số lượng.
                elements.quantity.value = '1';
                elements.quantity.min = '1';
                elements.quantity.max = String(variant.quantity);
                elements.quantity.disabled = false;

                // Cập nhật trạng thái phân loại, giá và tồn kho.
                renderVariants();
                updateAddButton();
            });

            elements.list.appendChild(button);
        });
    };

    const updateAddButton = () => {
        const quantity = Number(elements.quantity.value);

        const available = isAvailable(selectedVariant);

        const validQuantity =
            Number.isSafeInteger(quantity) &&
            quantity >= 1 &&
            available &&
            quantity <= (selectedVariant?.quantity || 0);

        elements.addButton.disabled =
            !validQuantity || isAdding;

        if (!selectedVariant) {
            elements.price.textContent = '';
            elements.comparePrice.textContent = '';
            elements.stock.textContent =
                'Vui lòng chọn phân loại';

            return;
        }

        elements.price.textContent =
            formatPrice(selectedVariant.price);

        const comparePrice = selectedVariant.compareAtPrice;

        elements.comparePrice.textContent =
            comparePrice > selectedVariant.price
                ? formatPrice(comparePrice)
                : '';

        elements.stock.textContent = available
            ? `Còn ${selectedVariant.quantity} sản phẩm`
            : 'Sản phẩm tạm hết hàng';
    };

    const open = (options = {}) => {
        if (isAdding) return;

        const product = options.product || {};
        console.log('Raw variants:', options.variants);

        console.table(
            (options.variants || []).map(variant => ({
                id: variant.id ?? variant.Id,
                name: variant.name ?? variant.Name,
                imageUrl: variant.imageUrl,
                ImageUrl: variant.ImageUrl,
                allFields: Object.keys(variant)
            }))
        );
        variants = (options.variants || [])
            .map(normalizeVariant)
            .filter(variant =>
                Number.isSafeInteger(variant.id) &&
                variant.id > 0
            )
            .sort((a, b) =>
                a.displayOrder - b.displayOrder
            );

        if (!variants.length) {
            console.warn(
                'Sản phẩm chưa có dữ liệu phân loại.'
            );

            return;
        }

        currentOptions = {
            ...options,

            product: {
                name: product.name || '',
                category: product.category || '',
                image: product.image || ''
            }
        };

        elements.image.dataset.fallback = currentOptions.product.image;

        selectedVariant =
            variants.find(variant =>
                variant.isDefault && isAvailable(variant)
            ) ||
            variants.find(isAvailable) ||
            null;

        elements.name.textContent =
            currentOptions.product.name;

        elements.category.textContent =
            currentOptions.product.category;

        elements.badge.textContent =
            options.badgeText || '';

        elements.badge.classList.toggle(
            'hidden',
            !options.badgeText
        );

        elements.quantity.value = '1';
        elements.quantity.min = '1';

        elements.quantity.removeAttribute('max');

        elements.quantity.disabled = !selectedVariant;

        if (selectedVariant) {
            elements.quantity.max =
                String(selectedVariant.quantity);
        }

        updateImage(selectedVariant);

        renderVariants();
        updateAddButton();

        showModal(options.trigger || document.activeElement);
    };

    const showToast = (type, message) => {
        if (window.Swal) {
            window.Swal.fire({
                toast: true,
                position: 'top-end',
                icon: type,
                title: message,
                showConfirmButton: false,
                timer: 2500
            });

            return;
        }

        if (type === 'error') {
            console.error(message);
        } else {
            console.info(message);
        }
    };

    // Public API
    window.Caterin = window.Caterin || {};

    window.Caterin.ProductVariant = {
        open,
        close: hideModal
    };

    // Quantity
    elements.quantity.addEventListener('input', () => {
        updateAddButton();
    });

    // Add to cart
    elements.addButton.addEventListener('click', async () => {
        if (
            !selectedVariant ||
            elements.addButton.disabled ||
            isAdding
        ) {
            return;
        }

        const quantity = Number(elements.quantity.value);

        if (
            !Number.isSafeInteger(quantity) ||
            quantity < 1 ||
            quantity > selectedVariant.quantity ||
            !isAvailable(selectedVariant)
        ) {
            updateAddButton();
            return;
        }

        if (
            typeof window.Caterin?.addToCart !== 'function'
        ) {
            console.error('Cart module chưa được tải.');

            showToast(
                'error',
                'Không thể kết nối với giỏ hàng.'
            );

            return;
        }

        isAdding = true;

        elements.addButton.disabled = true;

        try {
            await window.Caterin.addToCart(
                selectedVariant.id,
                quantity
            );

            hideModal();

            showToast(
                'success',
                'Đã thêm sản phẩm vào giỏ hàng.'
            );
        } catch (error) {
            console.error(
                'Product Variant Add Cart error:',
                error
            );

            showToast(
                'error',
                error.message ||
                'Không thể thêm sản phẩm vào giỏ hàng.'
            );
        } finally {
            isAdding = false;

            updateAddButton();
        }
    });

    // Close by backdrop or close button
    modal.addEventListener('click', event => {
        if (
            event.target === modal ||
            event.target.closest('[data-modal-dismiss]')
        ) {
            hideModal();
        }
    });

    // Keyboard: Escape and focus trap
    document.addEventListener('keydown', event => {
        if (
            modal.classList.contains('hidden') ||
            modal.hasAttribute('inert')
        ) {
            return;
        }

        if (event.key === 'Escape') {
            event.preventDefault();

            hideModal();

            return;
        }

        if (event.key !== 'Tab') return;

        const focusable = [
            ...modal.querySelectorAll(
                'button:not(:disabled), ' +
                'input:not(:disabled), ' +
                'select:not(:disabled), ' +
                'a[href], ' +
                '[tabindex]:not([tabindex="-1"])'
            )
        ].filter(element =>
            !element.hasAttribute('hidden') &&
            element.getAttribute('aria-hidden') !== 'true'
        );

        if (!focusable.length) {
            event.preventDefault();
            return;
        }

        const first = focusable[0];
        const last = focusable[focusable.length - 1];

        if (
            event.shiftKey &&
            (
                document.activeElement === first ||
                !modal.contains(document.activeElement)
            )
        ) {
            event.preventDefault();
            last.focus();

        } else if (
            !event.shiftKey &&
            (
                document.activeElement === last ||
                !modal.contains(document.activeElement)
            )
        ) {
            event.preventDefault();
            first.focus();
        }
    });

    // Open shared variant modal
    document.addEventListener('click', event => {
        const button = event.target.closest(
            '[data-select-product-variant]'
        );

        if (!button) return;

        event.preventDefault();

        let productVariants = [];

        try {
            productVariants = JSON.parse(
                button.dataset.variants || '[]'
            );
        } catch (error) {
            console.error(
                'Không đọc được danh sách phân loại.',
                error
            );

            return;
        }

        window.Caterin.ProductVariant.open({
            trigger: button,

            badgeText:
                button.dataset.badgeText || '',

            product: {
                name: button.dataset.productName || '',
                category: button.dataset.productCategory || '',
                image: button.dataset.productImage || ''
            },

            variants: productVariants
        });


        console.log('Selected variant:', selectedVariant);
        console.log('Variant image:', selectedVariant?.imageUrl);
        console.log('Product fallback:', elements.image.dataset.fallback);
    });

})();
