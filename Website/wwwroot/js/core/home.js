
'use strict';

(() => {
    //BANNER
    const initHomeBanner = () => {
        const banner = document.getElementById('homeBanner');

        if (!banner || typeof Swiper === 'undefined') return;

        const element = banner.querySelector('.home-banner-swiper');

        if (!element || element.swiper) return;

        const slides = element.querySelectorAll('.swiper-slide');
        const hasMultipleSlides = slides.length > 1;

        new Swiper(element, {
            slidesPerView: 1,
            spaceBetween: 0,
            speed: 700,

            loop: hasMultipleSlides,

            grabCursor: hasMultipleSlides,
            watchOverflow: true,

            threshold: 8,
            resistanceRatio: 0.85,

            allowTouchMove: hasMultipleSlides,
            simulateTouch: true,

            autoplay: hasMultipleSlides
                ? {
                    delay: 5500,
                    disableOnInteraction: false,
                    pauseOnMouseEnter: true
                }
                : false,

            navigation: hasMultipleSlides
                ? {
                    prevEl: banner.querySelector('.home-banner-prev'),
                    nextEl: banner.querySelector('.home-banner-next')
                }
                : false,

            pagination: hasMultipleSlides
                ? {
                    el: banner.querySelector('.home-banner-pagination'),
                    clickable: true,
                    bulletClass: 'home-banner-bullet',
                    bulletActiveClass: 'home-banner-bullet-active',
                    renderBullet: (index, className) => {
                        return `<button type="button"
                            class="${className}"
                            aria-label="Chuyển đến banner ${index + 1}">
                        </button>`;
                    }
                }
                : false,

            a11y: {
                enabled: true,
                prevSlideMessage: 'Banner trước',
                nextSlideMessage: 'Banner tiếp theo'
            },

            on: {
                init(swiper) {
                    updateBannerHeading(swiper);
                },

                slideChange(swiper) {
                    updateBannerHeading(swiper);
                }
            }
        });
    };

    const updateBannerHeading = (swiper) => {
        swiper.slides.forEach((slide, index) => {
            const heading = slide.querySelector('h1, h2');

            if (!heading) return;

            if (index === swiper.activeIndex) {
                heading.setAttribute('aria-current', 'true');
            } else {
                heading.removeAttribute('aria-current');
            }
        });
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initHomeBanner, {
            once: true
        });
    } else {
        initHomeBanner();
    }


    //VOURCHER
    //slider
    (() => {
        const initCouponSwiper = () => {
            const element = document.getElementById("couponSwiper");

            if (!element || typeof Swiper === "undefined") return;

            if (element.swiper) return;

            const slides = element.querySelectorAll(
                ".swiper-wrapper > .swiper-slide"
            );

            if (slides.length === 0) return;

            new Swiper(element, {
                slidesPerView: 1.08,
                spaceBetween: 16,
                speed: 600,

                // Touch / drag
                allowTouchMove: true,
                simulateTouch: true,
                touchEventsTarget: "container",
                threshold: 5,
                touchAngle: 45,
                grabCursor: true,

                watchOverflow: true,
                resistanceRatio: 0.85,

                // Không kéo khi nhấn nút sao chép
                noSwiping: true,
                noSwipingSelector: ".voucher-copy",

                pagination: {
                    el: "#couponPagination",
                    clickable: true
                },

                breakpoints: {
                    640: {
                        slidesPerView: 2,
                        spaceBetween: 20
                    },

                    1024: {
                        slidesPerView: 3,
                        spaceBetween: 24
                    }
                },

                a11y: {
                    enabled: true
                }
            });
        };

        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", initCouponSwiper, {
                once: true
            });
        } else {
            initCouponSwiper();
        }
    })();


    //COUPON BUTTON
    document.addEventListener('click', async (event) => {
        const button = event.target.closest('.voucher-copy');

        if (!button) return;

        const code = button.dataset.code;

        if (!code) return;

        try {
            await navigator.clipboard.writeText(code);

            const originalHtml = button.innerHTML;

            button.innerHTML = '<i class="ph ph-check text-sm"></i> Đã sao chép';
            button.classList.add('bg-gray-800');
            button.classList.remove('bg-[#1F9345]');

            setTimeout(() => {
                button.innerHTML = originalHtml;
                button.classList.remove('bg-gray-800');
                button.classList.add('bg-[#1F9345]');
            }, 1800);
        } catch {
            if (window.Swal) {
                Swal.fire({
                    icon: 'error',
                    title: 'Không thể sao chép',
                    text: 'Vui lòng sao chép mã ' + code + ' thủ công.'
                });
            } else {
                alert('Vui lòng sao chép mã: ' + code);
            }
        }
    });

    //PROMOTIONAL

    const initLifestyleSlider = () => {
        const element = document.getElementById("lifestyleSwiper");

        if (!element || typeof Swiper === "undefined") return;

        const desktopQuery = window.matchMedia("(min-width: 1024px)");
        let slider = null;

        const syncSlider = () => {
            if (desktopQuery.matches) {
                if (slider) {
                    slider.destroy(true, true);
                    slider = null;
                }

                return;
            }

            if (slider) return;

            slider = new Swiper(element, {
                slidesPerView: 1.08,
                spaceBetween: 12,
                speed: 650,

                grabCursor: true,
                watchOverflow: true,
                resistanceRatio: 0.85,
                threshold: 5,

                rewind: true,

                pagination: {
                    el: "#lifestylePagination",
                    clickable: true
                },

                a11y: {
                    enabled: true,
                    prevSlideMessage: "Banner trước",
                    nextSlideMessage: "Banner tiếp theo",
                    paginationBulletMessage: "Chuyển đến banner {{index}}"
                }
            });
        };

        syncSlider();

        if (desktopQuery.addEventListener) {
            desktopQuery.addEventListener("change", syncSlider);
        } else {
            desktopQuery.addListener(syncSlider);
        }
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initLifestyleSlider, {
            once: true
        });
    } else {
        initLifestyleSlider();
    }

    //FLASH-SALE

    (() => {
        const modalElement = document.getElementById('flashSaleVariantModal');
        const modalPanel = document.getElementById('flashSaleVariantPanel');

        if (!modalElement || !modalPanel) return;

        const productImageElement = document.getElementById('flashSaleVariantImage');
        const categoryElement = document.getElementById('flashSaleVariantCategory');
        const priceElement = document.getElementById('flashSaleVariantPrice');
        const comparePriceElement = document.getElementById('flashSaleVariantComparePrice');
        const stockElement = document.getElementById('flashSaleVariantStock');
        const productNameElement = document.getElementById('flashSaleVariantProductName');
        const variantListElement = document.getElementById('flashSaleVariantList');
        const quantityInput = document.getElementById('flashSaleVariantQuantity');
        const addButton = document.getElementById('flashSaleVariantAddButton');

        const requiredElements = [
            productImageElement,
            categoryElement,
            priceElement,
            comparePriceElement,
            stockElement,
            productNameElement,
            variantListElement,
            quantityInput,
            addButton
        ];

        if (requiredElements.some(element => !element)) {
            console.error('Flash Sale Quick View thiếu phần tử HTML.');
            return;
        }

        // State
        let selectedVariant = null;
        let variants = [];
        let lastFocusedElement = null;
        let scrollPosition = 0;
        let closeTimer = null;
        let isClosing = false;

        const ANIMATION_DURATION = 300;

        // Helpers
        function formatPrice(price) {
            return new Intl.NumberFormat('vi-VN', {
                style: 'currency',
                currency: 'VND'
            }).format(price);
        }

        function getVariantImage(variant) {
            return variant?.imageUrl || variant?.ImageUrl || '';
        }

        function isVariantAvailable(variant) {
            return Boolean(
                variant &&
                variant.inStock &&
                Number(variant.quantity) > 0
            );
        }

        function setBodyScrollLocked(locked) {
            if (locked) {
                scrollPosition = window.scrollY;

                document.body.style.position = 'fixed';
                document.body.style.top = `-${scrollPosition}px`;
                document.body.style.left = '0';
                document.body.style.right = '0';
                document.body.style.width = '100%';
            } else {
                document.body.style.position = '';
                document.body.style.top = '';
                document.body.style.left = '';
                document.body.style.right = '';
                document.body.style.width = '';

                window.scrollTo(0, scrollPosition);
            }
        }

        function setPanelVisible(visible) {
            if (visible) {
                modalPanel.classList.remove(
                    'translate-y-full',
                    'opacity-0',
                    'sm:scale-95'
                );

                modalPanel.classList.add(
                    'translate-y-0',
                    'opacity-100',
                    'sm:scale-100'
                );
            } else {
                modalPanel.classList.add(
                    'translate-y-full',
                    'opacity-0',
                    'sm:scale-95'
                );

                modalPanel.classList.remove(
                    'translate-y-0',
                    'opacity-100',
                    'sm:scale-100'
                );
            }
        }

        // Modal
        function showModal(triggerButton) {
            if (closeTimer) {
                clearTimeout(closeTimer);
                closeTimer = null;
            }

            isClosing = false;
            lastFocusedElement = triggerButton;

            setBodyScrollLocked(true);

            modalElement.classList.remove('hidden');
            modalElement.classList.add('flex');
            modalElement.setAttribute('aria-hidden', 'false');

            modalElement.removeAttribute('inert');

            requestAnimationFrame(() => {
                setPanelVisible(true);

                const closeButton = modalElement.querySelector(
                    '[data-modal-dismiss]'
                );

                closeButton?.focus({ preventScroll: true });
            });
        }

        function hideModal() {
            if (modalElement.classList.contains('hidden') || isClosing) {
                return;
            }

            isClosing = true;

            // Chuyển focus ra ngoài trước khi ẩn modal.
            if (modalElement.contains(document.activeElement)) {
                if (lastFocusedElement?.isConnected) {
                    lastFocusedElement.focus({ preventScroll: true });
                } else {
                    document.activeElement.blur();
                }
            }

            // Ngăn người dùng tiếp tục tương tác với modal đang đóng.
            modalElement.setAttribute('inert', '');
            modalElement.setAttribute('aria-hidden', 'true');

            setPanelVisible(false);

            setBodyScrollLocked(false);

            closeTimer = setTimeout(() => {
                modalElement.classList.add('hidden');
                modalElement.classList.remove('flex');

                closeTimer = null;
                isClosing = false;
            }, ANIMATION_DURATION);
        }

        // Variant rendering
        function renderVariants() {
            variantListElement.innerHTML = '';

            variants.forEach(variant => {
                const available = isVariantAvailable(variant);
                const selected = selectedVariant?.id === variant.id;

                const button = document.createElement('button');

                button.type = 'button';
                button.disabled = !available;

                button.className = `
                rounded-xl border p-3 text-left transition
                ${selected
                        ? 'border-green-600 bg-green-50 ring-1 ring-green-600'
                        : 'border-gray-200 bg-white hover:border-green-400'}
                ${!available ? 'cursor-not-allowed opacity-50' : ''}
            `;

                const name = document.createElement('div');
                name.className = 'text-sm font-semibold text-gray-800';
                name.textContent = variant.name;

                const price = document.createElement('div');
                price.className = 'mt-1 text-sm font-bold text-green-700';
                price.textContent = formatPrice(variant.price);

                const status = document.createElement('div');
                status.className = 'mt-1 text-xs text-gray-500';
                status.textContent = available
                    ? `Còn ${variant.quantity} sản phẩm`
                    : 'Tạm hết hàng';

                button.append(name, price, status);

                button.addEventListener('click', () => {
                    if (!available) return;

                    selectedVariant = variant;

                    const variantImage = getVariantImage(variant);
                    const fallbackImage =
                        productImageElement.dataset.fallback || '';

                    productImageElement.src =
                        variantImage || fallbackImage;

                    productImageElement.alt =
                        variant.name || productNameElement.textContent;

                    quantityInput.value = 1;
                    quantityInput.max = variant.quantity;

                    renderVariants();
                    updateAddButton();
                });

                variantListElement.appendChild(button);
            });
        }

        // Price, stock and quantity
        function updateAddButton() {
            const quantity = Number(quantityInput.value);

            const available = isVariantAvailable(selectedVariant);

            const validQuantity =
                Number.isInteger(quantity) &&
                quantity > 0 &&
                available &&
                quantity <= selectedVariant.quantity;

            addButton.disabled = !validQuantity;

            if (!selectedVariant) {
                priceElement.textContent = '';
                comparePriceElement.textContent = '';
                stockElement.textContent = 'Vui lòng chọn phân loại';
                return;
            }

            priceElement.textContent = formatPrice(selectedVariant.price);

            comparePriceElement.textContent =
                selectedVariant.compareAtPrice &&
                    selectedVariant.compareAtPrice > selectedVariant.price
                    ? formatPrice(selectedVariant.compareAtPrice)
                    : '';

            stockElement.textContent = available
                ? `Còn ${selectedVariant.quantity} sản phẩm`
                : 'Sản phẩm tạm hết hàng';
        }

        // Open modal
        document.addEventListener('click', event => {
            const target = event.target;

            if (!(target instanceof Element)) return;

            const triggerButton = target.closest(
                '.js-flash-sale-select-variant'
            );

            if (!triggerButton) return;

            event.preventDefault();

            if (isClosing) {
                if (closeTimer) {
                    clearTimeout(closeTimer);
                    closeTimer = null;
                }

                isClosing = false;
            }

            try {
                const parsedVariants = JSON.parse(
                    triggerButton.dataset.variants || '[]'
                );

                if (!Array.isArray(parsedVariants)) {
                    throw new Error('Variants phải là một mảng.');
                }

                variants = parsedVariants
                    .filter(variant =>
                        Number.isInteger(Number(variant.id)) &&
                        Number(variant.id) > 0
                    )
                    .sort((a, b) =>
                        Number(a.displayOrder || 0) -
                        Number(b.displayOrder || 0)
                    );

            } catch (error) {
                console.error(
                    'Không thể đọc dữ liệu Variant Flash Sale.',
                    error
                );
                return;
            }

            selectedVariant =
                variants.find(variant =>
                    variant.isDefault && isVariantAvailable(variant)
                ) ||
                variants.find(isVariantAvailable) ||
                null;

            const productImage =
                triggerButton.dataset.productImage || '';

            productImageElement.dataset.fallback = productImage;

            productImageElement.src =
                getVariantImage(selectedVariant) || productImage;

            productImageElement.alt =
                triggerButton.dataset.productName || '';

            categoryElement.textContent =
                triggerButton.dataset.productCategory || '';

            productNameElement.textContent =
                triggerButton.dataset.productName || '';

            quantityInput.value = 1;
            quantityInput.removeAttribute('max');

            if (selectedVariant) {
                quantityInput.max = selectedVariant.quantity;
            }

            renderVariants();
            updateAddButton();

            showModal(triggerButton);
        });

        // Quantity
        quantityInput.addEventListener('input', updateAddButton);

        // Add to cart
        addButton.addEventListener('click', async () => {
            if (!selectedVariant) return;

            if (!window.Caterin?.Cart?.add) {
                console.error('Cart module chưa được tải.');
                return;
            }

            const quantity = Number(quantityInput.value);

            if (
                !Number.isInteger(quantity) ||
                quantity <= 0 ||
                quantity > selectedVariant.quantity
            ) {
                updateAddButton();
                return;
            }

            try {
                await window.Caterin.addToCart(
                    selectedVariant.id,
                    quantity
                );

                hideModal();

                if (window.Swal) {
                    Swal.fire({
                        toast: true,
                        position: 'top-end',
                        icon: 'success',
                        title: 'Đã thêm sản phẩm vào giỏ hàng.',
                        showConfirmButton: false,
                        timer: 2500
                    });
                }
            } catch (error) {
                console.error('Flash Sale Add Cart error:', error);

                if (window.Swal) {
                    Swal.fire({
                        toast: true,
                        position: 'top-end',
                        icon: 'error',
                        title: error.message || 'Không thể thêm sản phẩm vào giỏ hàng.',
                        showConfirmButton: false,
                        timer: 2500
                    });
                }
            }

            if (!added) {
                if (window.Swal) {
                    Swal.fire({
                        toast: true,
                        position: 'top-end',
                        icon: 'error',
                        title: 'Không thể thêm sản phẩm vào giỏ hàng.',
                        showConfirmButton: false,
                        timer: 2500
                    });
                }

                return;
            }

            hideModal();

            if (window.Swal) {
                Swal.fire({
                    toast: true,
                    position: 'top-end',
                    icon: 'success',
                    title: 'Đã thêm sản phẩm vào giỏ hàng.',
                    showConfirmButton: false,
                    timer: 2500
                });
            }
        });

        // Close by backdrop or close button
        modalElement.addEventListener('click', event => {
            const target = event.target;

            if (
                target === modalElement ||
                (target instanceof Element &&
                    target.closest('[data-modal-dismiss]'))
            ) {
                hideModal();
            }
        });

        // Keyboard: Escape and focus trap
        document.addEventListener('keydown', event => {
            if (
                modalElement.classList.contains('hidden') ||
                modalElement.hasAttribute('inert')
            ) {
                return;
            }

            if (event.key === 'Escape') {
                event.preventDefault();
                hideModal();
                return;
            }

            if (event.key !== 'Tab') return;

            const focusableElements = [
                ...modalElement.querySelectorAll(
                    'button:not(:disabled), input:not(:disabled), ' +
                    'select:not(:disabled), textarea:not(:disabled), ' +
                    'a[href], [tabindex]:not([tabindex="-1"])'
                )
            ].filter(element =>
                !element.hasAttribute('hidden') &&
                element.getAttribute('aria-hidden') !== 'true'
            );

            if (focusableElements.length === 0) {
                event.preventDefault();
                return;
            }

            const firstElement = focusableElements[0];
            const lastElement =
                focusableElements[focusableElements.length - 1];

            if (
                event.shiftKey &&
                document.activeElement === firstElement
            ) {
                event.preventDefault();
                lastElement.focus();
            } else if (
                !event.shiftKey &&
                document.activeElement === lastElement
            ) {
                event.preventDefault();
                firstElement.focus();
            }
        });

    })();




    //RECOMMEND
    const section = document.getElementById('recommended');
    if (!section) return;

    const grid = section.querySelector('#recommendedGrid');
    const items = [...grid.querySelectorAll('.recommended-item')];
    const loadMoreButton = section.querySelector('#recommendedLoadMore');
    const loadMoreWrapper = section.querySelector('#recommendedLoadMoreWrapper');
    const filters = [...section.querySelectorAll('.recommended-filter')];

    const mobileQuery = window.matchMedia('(max-width: 639px)');

    let currentFilter = 'all';
    let visibleCount = mobileQuery.matches ? 4 : 8;
    let isLoadingMore = false;

    const getBatchSize = () => mobileQuery.matches ? 4 : 8;

    const getFilteredItems = () => {
        return items.filter(item => {
            return currentFilter === 'all' ||
                item.dataset.category === currentFilter;
        });
    };

    const renderItems = () => {
        const filteredItems = getFilteredItems();

        items.forEach(item => {
            item.hidden = true;
        });

        filteredItems.forEach((item, index) => {
            item.hidden = index >= visibleCount;
        });

        loadMoreWrapper.hidden = filteredItems.length <= visibleCount;
    };

    // Load more
    loadMoreButton.addEventListener('click', async () => {
        if (isLoadingMore) return;

        isLoadingMore = true;
        loadMoreButton.disabled = true;

        const text = loadMoreButton.querySelector('.recommended-load-text');
        const icon = loadMoreButton.querySelector('i');

        text.textContent = 'Đang tải...';
        icon.className = 'ph ph-spinner-gap animate-spin text-base';

        // Giả lập độ trễ AJAX trong giai đoạn mock data.
        await new Promise(resolve => setTimeout(resolve, 450));

        visibleCount += getBatchSize();
        renderItems();

        isLoadingMore = false;
        loadMoreButton.disabled = false;

        text.textContent = 'Xem thêm';
        icon.className = 'ph ph-arrow-down text-base';
    });

    // Filter category
    filters.forEach(button => {
        button.addEventListener('click', () => {
            currentFilter = button.dataset.filter;
            visibleCount = getBatchSize();

            filters.forEach(filter => {
                const active = filter === button;

                filter.classList.toggle('bg-[#1F9345]', active);
                filter.classList.toggle('text-white', active);
                filter.classList.toggle('border-[#1F9345]', active);

                filter.classList.toggle('bg-white', !active);
                filter.classList.toggle('text-gray-600', !active);
                filter.classList.toggle('border-gray-200', !active);
            });

            renderItems();
        });
    });

    // Responsive: cập nhật số sản phẩm ban đầu khi đổi breakpoint.
    const handleBreakpointChange = () => {
        visibleCount = getBatchSize();
        renderItems();
    };

    if (mobileQuery.addEventListener) {
        mobileQuery.addEventListener('change', handleBreakpointChange);
    } else {
        mobileQuery.addListener(handleBreakpointChange);
    }

    // Add to cart AJAX
    grid.addEventListener('click', async event => {
        const button = event.target.closest('.recommended-add-cart');
        if (!button) return;

        const productId = Number(button.dataset.productId);
        if (!productId || button.disabled) return;

        const originalHtml = button.innerHTML;

        button.disabled = true;
        button.innerHTML = `
            <i class="ph ph-spinner-gap animate-spin text-base"></i>
            <span>Đang thêm...</span>
        `;

        try {
            const token = section.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            const response = await fetch(section.dataset.cartUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': token || '',
                    'X-Requested-With': 'XMLHttpRequest'
                },
                body: JSON.stringify({
                    productId: productId,
                    quantity: 1
                })
            });

            const result = await response.json();

            if (!response.ok || result.success === false) {
                throw new Error(result.message || 'Không thể thêm sản phẩm vào giỏ hàng.');
            }

            if (window.Swal) {
                await Swal.fire({
                    icon: 'success',
                    title: 'Đã thêm vào giỏ hàng',
                    text: result.message || 'Sản phẩm đã được thêm vào giỏ hàng.',
                    timer: 1500,
                    showConfirmButton: false
                });
            }

            document.dispatchEvent(new CustomEvent('caterin:cart-updated', {
                detail: result
            }));

        } catch (error) {
            if (window.Swal) {
                Swal.fire({
                    icon: 'error',
                    title: 'Không thành công',
                    text: error.message || 'Vui lòng thử lại.'
                });
            } else {
                alert(error.message || 'Vui lòng thử lại.');
            }
        } finally {
            button.disabled = false;
            button.innerHTML = originalHtml;
        }
    });

    // Initial render
    renderItems();

    //BLOG

    (() => {
        'use strict';

        const slider = document.querySelector('[data-blog-slider]');
        if (!slider) return;

        const track = slider.querySelector('[data-blog-track]');
        const prevButton = document.querySelector('.home-blog-prev');
        const nextButton = document.querySelector('.home-blog-next');

        if (!track || !prevButton || !nextButton) return;

        const originalSlides = [...track.querySelectorAll('[data-blog-slide]')];
        const total = originalSlides.length;

        if (total <= 1) {
            prevButton.hidden = true;
            nextButton.hidden = true;
            return;
        }

        let currentIndex = 0;
        let visibleCount = getVisibleCount();
        let slideWidth = 0;
        let isAnimating = false;
        let startX = 0;
        let currentX = 0;
        let isDragging = false;

        function getVisibleCount() {
            if (window.innerWidth < 640) return 1;
            if (window.innerWidth < 1024) return 2;
            return 3;
        }

        function createClones() {
            track.querySelectorAll('[data-blog-clone]').forEach(el => el.remove());

            const firstClones = originalSlides.slice(0, visibleCount);
            const lastClones = originalSlides.slice(-visibleCount);

            lastClones.forEach(slide => {
                const clone = slide.cloneNode(true);
                clone.dataset.blogClone = 'true';
                clone.setAttribute('aria-hidden', 'true');
                track.prepend(clone);
            });

            firstClones.forEach(slide => {
                const clone = slide.cloneNode(true);
                clone.dataset.blogClone = 'true';
                clone.setAttribute('aria-hidden', 'true');
                track.append(clone);
            });
        }

        function updatePosition(animate = true) {
            const slides = [...track.children];

            if (!slides.length) return;

            slideWidth = slider.clientWidth / visibleCount;

            slides.forEach(slide => {
                slide.style.width = `${slideWidth}px`;
            });

            track.style.transition = animate
                ? 'transform 500ms cubic-bezier(0.22, 1, 0.36, 1)'
                : 'none';

            track.style.transform =
                `translate3d(-${(currentIndex + visibleCount) * slideWidth}px, 0, 0)`;
        }

        function moveNext() {
            if (isAnimating) return;

            isAnimating = true;
            currentIndex++;
            updatePosition();
        }

        function movePrev() {
            if (isAnimating) return;

            isAnimating = true;
            currentIndex--;
            updatePosition();
        }

        function handleTransitionEnd() {
            if (currentIndex >= total) {
                currentIndex = 0;
                updatePosition(false);
            } else if (currentIndex < 0) {
                currentIndex = total - 1;
                updatePosition(false);
            }

            isAnimating = false;
        }

        nextButton.addEventListener('click', moveNext);
        prevButton.addEventListener('click', movePrev);

        track.addEventListener('transitionend', handleTransitionEnd);

        // Touch / mouse swipe
        slider.addEventListener('pointerdown', event => {
            if (event.pointerType === 'mouse' && event.button !== 0) return;

            startX = event.clientX;
            currentX = startX;
            isDragging = true;
        });

        slider.addEventListener('pointermove', event => {
            if (!isDragging) return;

            currentX = event.clientX;
        });

        function finishDrag() {
            if (!isDragging) return;

            const distance = currentX - startX;
            const threshold = 45;

            isDragging = false;

            if (Math.abs(distance) < threshold) return;

            if (distance < 0) {
                moveNext();
            } else {
                movePrev();
            }
        }

        slider.addEventListener('pointerup', finishDrag);
        slider.addEventListener('pointercancel', finishDrag);
        slider.addEventListener('pointerleave', finishDrag);

        // Responsive
        let resizeTimer;

        window.addEventListener('resize', () => {
            clearTimeout(resizeTimer);

            resizeTimer = setTimeout(() => {
                const nextVisibleCount = getVisibleCount();

                if (nextVisibleCount === visibleCount) {
                    updatePosition(false);
                    return;
                }

                visibleCount = nextVisibleCount;
                currentIndex = 0;

                createClones();
                updatePosition(false);
            }, 150);
        });

        // Init
        createClones();
        updatePosition(false);
    })();


    //BRAND

    (() => {
        'use strict';

        const slider = document.getElementById('brand-slider');
        const track = document.getElementById('brand-track');
        const prevButton = document.getElementById('brand-prev');
        const nextButton = document.getElementById('brand-next');

        if (!slider || !track || !prevButton || !nextButton) return;

        const originalSlides = Array.from(track.children);
        const total = originalSlides.length;

        if (total <= 1) return;

        let currentIndex = 0;
        let visibleCount = 5;
        let slideWidth = 0;
        let isTransitioning = false;
        let resizeTimer;

        const getVisibleCount = () => {
            if (window.innerWidth < 640) return 2;
            if (window.innerWidth < 1024) return 3;
            if (window.innerWidth < 1280) return 4;
            return 5;
        };

        const setTransition = enabled => {
            track.style.transition = enabled
                ? 'transform 450ms cubic-bezier(0.22, 1, 0.36, 1)'
                : 'none';
        };

        const updatePosition = () => {
            track.style.transform =
                `translate3d(-${(currentIndex + visibleCount) * slideWidth}px, 0, 0)`;
        };

        const setupSlider = () => {
            visibleCount = getVisibleCount();

            track.innerHTML = '';

            const lastClones = originalSlides.slice(-visibleCount)
                .map(slide => slide.cloneNode(true));

            const firstClones = originalSlides.slice(0, visibleCount)
                .map(slide => slide.cloneNode(true));

            lastClones.forEach(slide => track.appendChild(slide));
            originalSlides.forEach(slide => track.appendChild(slide));
            firstClones.forEach(slide => track.appendChild(slide));

            const slides = Array.from(track.children);

            slideWidth = slider.clientWidth / visibleCount;

            slides.forEach(slide => {
                slide.style.width = `${slideWidth}px`;
                slide.style.flex = `0 0 ${slideWidth}px`;
            });

            currentIndex = 0;
            isTransitioning = false;

            setTransition(false);
            updatePosition();

            requestAnimationFrame(() => setTransition(true));
        };

        const move = direction => {
            if (isTransitioning) return;

            isTransitioning = true;
            currentIndex += direction;
            updatePosition();
        };

        prevButton.addEventListener('click', () => move(-1));
        nextButton.addEventListener('click', () => move(1));

        track.addEventListener('transitionend', event => {
            if (event.target !== track) return;

            if (currentIndex >= total) {
                currentIndex = 0;
                setTransition(false);
                updatePosition();
            } else if (currentIndex < 0) {
                currentIndex = total - 1;
                setTransition(false);
                updatePosition();
            }

            isTransitioning = false;
        });

        window.addEventListener('resize', () => {
            clearTimeout(resizeTimer);
            resizeTimer = setTimeout(setupSlider, 150);
        });

        setupSlider();
    })();

})();
