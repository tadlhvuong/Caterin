
(function ($) {
    'use strict';

    /* =========================================================
   FLASH SALE - STICKY HEADER STATE
========================================================= */

    const $stickyToolbar = $('.flash-sale-sticky-toolbar');
    const $stickyColumns = $('.flash-sale-sticky-columns');

    const stickyColumns = $stickyColumns[0];

    function updateFlashSaleSticky() {
        if (!$stickyToolbar.length || !stickyColumns) return;

        const toolbarHeight = $stickyToolbar.is(':visible')
            ? $stickyToolbar.outerHeight()
            : 0;

        document.documentElement.style.setProperty(
            '--flash-sale-header-1-height',
            `${toolbarHeight}px`
        );

        const stickyTop = parseFloat(
            getComputedStyle(stickyColumns).top
        ) || 0;

        const currentTop = stickyColumns.getBoundingClientRect().top;

        $stickyColumns.toggleClass(
            'is-stuck',
            currentTop <= stickyTop + 1
        );
    }

    $(window).on('scroll resize', updateFlashSaleSticky);

    updateFlashSaleSticky();

    if (window.ResizeObserver && $stickyToolbar.length) {
        new ResizeObserver(updateFlashSaleSticky)
            .observe($stickyToolbar[0]);
    }

    function initFlashSaleScrollSync() {
        const header = document.querySelector(
            '.flash-sale-sticky-columns'
        );

        const product = document.querySelector(
            '.flash-sale-table-scroll'
        );

        if (!header || !product) return;

        // Tránh đăng ký sự kiện nhiều lần
        if (header.dataset.scrollSync === 'true') return;

        header.dataset.scrollSync = 'true';

        let isSyncing = false;

        function syncScroll(source, target) {
            if (isSyncing) return;

            isSyncing = true;

            target.scrollLeft = source.scrollLeft;

            requestAnimationFrame(() => {
                isSyncing = false;
            });
        }

        header.addEventListener('scroll', () => {
            syncScroll(header, product);
        }, { passive: true });

        product.addEventListener('scroll', () => {
            syncScroll(product, header);
        }, { passive: true });
    }

    if (document.readyState === 'loading') {
        document.addEventListener(
            'DOMContentLoaded',
            initFlashSaleScrollSync
        );
    } else {
        initFlashSaleScrollSync();
    }


    //updateStickyColumnsState();

    const urls = {
        detail: '/admin/flash-sale/detail/',
        create: '/admin/flash-sale/create',
        edit: '/admin/flash-sale/edit',
        getProducts: '/admin/product/get-products',
        getAvailableVariants: '/admin/flash-sale/get-available-variants',
        addItem: '/admin/flash-sale/add-item',
        editItem: '/admin/flash-sale/edit-item',
        removeItem: '/admin/flash-sale/remove-item',
        updateProductOrderLimit: '/admin/flash-sale/update-product-order-limit',
        availableTimeSlots: '/admin/flash-sale/available-time-slots'
    };

    const $form = $('#flashSaleForm');
    const $productList = $('#flashSaleProductList');
    const $productWorkspace = $('#flashSaleProductWorkspace');
    const $empty = $('#flashSaleProductEmpty');

    let flashSaleId = Number($('#flashSaleId').val()) || 0;
    let isCreating = false;
    const isDetail = window.flashSalePage?.isDetail === true;
    let isEdit = flashSaleId > 0;
    const deletedItemIds = new Set();
    const token = $('#flash-sale-antiforgery-form')
        .find('input[name="__RequestVerificationToken"]')
        .val();

    const productModalElement = document.getElementById('productPickerModal');
    const productModal = bootstrap.Modal.getOrCreateInstance(productModalElement);

    let productTable = null;

    // Các item đang được quản lý trên Form.
    // Mỗi item tương ứng với một ProductVariant.
    const items = new Map();
    if (productModalElement) {
        productModalElement.addEventListener('hidden.bs.modal', function () {
            const trigger = document.getElementById('btnOpenProductPicker');

            if (trigger && !trigger.disabled) {
                trigger.focus();
            }
        });
    }

    function applyDetailMode() {
        if (!isDetail) return;

        // Khóa thông tin chương trình.
        $('#flashSaleName, #flashSaleDescription, #flashSaleDate')
            .prop('readonly', true)
            .prop('disabled', true);

        $('#flashSaleTimeSlotId, #flashSaleIsPublished')
            .prop('disabled', true);

        // Ẩn các thao tác quản lý sản phẩm.
        $('#btnOpenProductPicker').hide();
        $('.flash-sale-sticky-toolbar').hide();

        // Ẩn Product Picker.
        $('#productPickerModal').remove();

        // Ẩn nút lưu.
        $('#btnSaveFlashSale').hide();

        // Ẩn các thao tác hàng loạt.
        $('#checkAllProducts').prop('disabled', true);
    }
    function showMessage(type, message) {
        if (window.Swal) {
            Swal.fire({
                icon: type,
                text: message,
                confirmButtonText: 'Đóng'
            });
            return;
        }

        alert(message);
    }

    function postJson(url, data) {
        return $.ajax({
            url: url,
            type: 'POST',
            contentType: 'application/json; charset=utf-8',
            data: JSON.stringify(data),
            headers: {
                RequestVerificationToken: token
            }
        });
    }

    function postForm(url, data) {
        return $.ajax({
            url: url,
            type: 'POST',
            data: {
                ...data,
                __RequestVerificationToken: token
            }
        });
    }

    function getErrorMessage(result, fallback) {
        return result?.message
            || result?.errors?.[0]?.message
            || fallback;
    }

    function formatCurrency(value) {
        return new Intl.NumberFormat('vi-VN', {
            style: 'currency',
            currency: 'VND'
        }).format(Number(value) || 0);
    }

    function getVietnamDateTimeParts(value) {
        if (!value) return null;

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) return null;

        const parts = new Intl.DateTimeFormat('en-GB', {
            timeZone: 'Asia/Ho_Chi_Minh',
            year: 'numeric',
            month: '2-digit',
            day: '2-digit',
            hour: '2-digit',
            minute: '2-digit',
            hourCycle: 'h23'
        }).formatToParts(date);

        const values = {};

        parts.forEach(part => {
            values[part.type] = part.value;
        });

        return {
            date: `${values.year}-${values.month}-${values.day}`,
            time: `${values.hour}:${values.minute}`
        };
    }

    async function loadAvailableTimeSlots(date, selectedStartTime = '') {
        const $select = $('#flashSaleTimeSlotId');
        const $help = $('#flashSaleTimeSlotHelp');

        $select
            .prop('disabled', true)
            .html('<option value="">Đang tải khung giờ...</option>');

        if (!date) {
            $select.html('<option value="">Vui lòng chọn ngày trước</option>');
            $help.text('Các khung giờ đã được sử dụng sẽ không hiển thị.');
            return false;
        }

        try {
            const params = {
                date: date
            };

            if (isEdit && flashSaleId > 0) {
                params.flashSaleId = flashSaleId;
            }

            const result = await $.ajax({
                url: urls.availableTimeSlots,
                type: 'GET',
                data: params
            });

            if (!result?.succeeded || !Array.isArray(result.data)) {
                throw new Error(
                    getErrorMessage(result, 'Không thể tải danh sách khung giờ.')
                );
            }

            const slots = result.data;

            $select.empty();

            if (slots.length === 0) {
                $select
                    .append('<option value="">Không còn khung giờ trống</option>')
                    .prop('disabled', true);

                $help.text('Ngày này không còn khung giờ phù hợp.');
                return false;
            }

            $select.append('<option value="">-- Chọn khung giờ --</option>');

            slots.forEach(slot => {
                const option = new Option(
                    slot.displayName,
                    slot.id
                );

                $select.append(option);
            });

            if (selectedStartTime) {
                const matchedSlot = slots.find(slot =>
                    slot.startTime === selectedStartTime
                );

                if (matchedSlot) {
                    $select.val(String(matchedSlot.id));
                }
            }

            $select.prop('disabled', isDetail);

            $help.text(
                `${slots.length} khung giờ còn trống trong ngày đã chọn.`
            );

            return true;
        } catch (error) {
            $select
                .html('<option value="">Không thể tải khung giờ</option>')
                .prop('disabled', true);

            $help.text(error.message || 'Có lỗi khi tải danh sách khung giờ.');

            showMessage(
                'error',
                error.message || 'Không thể tải danh sách khung giờ.'
            );

            return false;
        }
    }

    function updateEmptyState() {
        const hasItems = items.size > 0;

        $empty.toggleClass('d-none', hasItems);
        $productWorkspace.toggleClass('d-none', !hasItems);
    }

    function escapeHtml(value) {
        return $('<div>').text(value ?? '').html();
    }

    function calculateDiscountPercent(originalPrice, salePrice) {
        originalPrice = Number(originalPrice);
        salePrice = Number(salePrice);

        if (
            !Number.isFinite(originalPrice) ||
            !Number.isFinite(salePrice) ||
            originalPrice <= 0 ||
            salePrice <= 0
        ) {
            return '';
        }

        return ((originalPrice - salePrice) / originalPrice * 100)
            .toFixed(2);
    }

    function calculateSalePrice(originalPrice, discountPercent) {
        originalPrice = Number(originalPrice);
        discountPercent = Number(discountPercent);

        if (
            !Number.isFinite(originalPrice) ||
            !Number.isFinite(discountPercent) ||
            originalPrice <= 0 ||
            discountPercent <= 0 ||
            discountPercent >= 100
        ) {
            return '';
        }

        return (originalPrice * (1 - discountPercent / 100))
            .toFixed(2);
    }


    function renderProduct(product) {
        const disabledAttr = isDetail ? 'disabled' : '';
        const removeButton = isDetail
            ? ''
            : `
        <button type="button"
                class="btn btn-sm btn-label-danger mt-6 mx-2"
                data-action="remove-product">
            <i class="ti ti-trash me-1"></i>
            Xóa
        </button>
    `;
        const productId = Number(product.productId);
        const variants = product.variants || [];
        console.log(product);
        const rows = variants.map(variant => {
            const variantId = Number(variant.productVariantId);

            const discountPercent = calculateDiscountPercent(
                variant.originalPrice,
                variant.salePrice
            );

            return `
            <div class="flash-sale-variant-row"
                 data-variant-id="${variantId}">

                <div class="flash-sale-variant-grid">

                    <!-- Checkbox -->
                    <div class="d-flex justify-content-center">
                        <input type="checkbox"
                               class="form-check-input"
                               data-action="select-variant" ${disabledAttr}>
                    </div>

                    <!-- Variant name -->
                    <div class="flash-sale-variant-info">
                        <div class="fw-medium text-truncate"
                             title="${escapeHtml(variant.variantName)}">
                            ${escapeHtml(variant.variantName)}
                        </div>
                        <small class="text-muted text-truncate d-block"
                               title="${escapeHtml(variant.sku)}">
                            ${escapeHtml(variant.sku)}
                        </small>
                    </div>

                    <!-- Original price -->
                    <div class="fw-medium text-nowrap">
                        ${formatCurrency(variant.originalPrice)}
                    </div>

                    <!-- Discount percent -->
                    <div>
                        <div class="input-group input-group-sm">
                            <input type="number"
                                   class="form-control"
                                   data-field="discount-percent"
                                   min="0.01"
                                   max="99.99"
                                   step="0.01"
                                   value="${discountPercent}" ${disabledAttr}>
                            <span class="input-group-text">%</span>
                        </div>
                    </div>

                    <!-- Sale price -->
                    <div>
                        <input type="number"
                               class="form-control form-control-sm"
                               data-field="sale-price"
                               min="0.01"
                               step="0.01"
                               value="${variant.salePrice ?? ''}" ${disabledAttr}>
                    </div>

                    <!-- Quantity limit -->
                    <div>
                        <input type="number"
                               class="form-control form-control-sm"
                               data-field="quantity-limit"
                               min="${Number(variant.soldQuantity || 0) + Number(variant.reservedQuantity || 0)}"
                               step="1"
                               value="${variant.quantityLimit ?? ''}" ${disabledAttr}>
                    </div>

                    <!-- Stock -->
                    <div class="fw-medium text-nowrap text-center">
                        ${Number(variant.stockQuantity || 0)}
                    </div>

                    <!-- Action -->
                    <div class="d-flex justify-content-center">
                        <div class="form-check form-switch mb-0">
                            <input class="form-check-input"
                                   type="checkbox"
                                   data-field="is-active"
                                   ${variant.isActive === true ? 'checked' : ''} ${disabledAttr}>
                        </div>
                    </div>

                </div>
            </div>
        `;
        }).join('');

        const imageUrl = product.imageUrl
            ? product.imageUrl
            : '/admin/assets/img/placeholder.png';

        const html = `
        <div class="flash-sale-product-card"
             data-product-id="${productId}">

            <!-- Product header: same 8-column grid -->
            <div class="flash-sale-product-header">
                <div class="flash-sale-product-grid">

                    <!-- Checkbox -->
                    <div class="d-flex justify-content-center">
                        <input type="checkbox"
                               class="form-check-input"
                               data-action="select-product">
                    </div>

                    <!-- Product name -->
                    <div class="d-flex align-items-center gap-3 min-w-0">
                        <img src="${escapeHtml(imageUrl)}"
                             class="flash-sale-product-image"
                             alt="${escapeHtml(product.productName)}"
                             onerror="this.onerror=null;this.src='/admin/assets/img/placeholder.png';">

                        <div class="min-w-0">
                            <div class="fw-semibold text-truncate"
                                 title="${escapeHtml(product.productName)}">
                                ${escapeHtml(product.productName)}
                            </div>

                            <small class="text-muted" data-field="variant-count">
                                ${variants.length} biến thể
                            </small>
                        </div>
                    </div>

                    <!-- Empty columns to preserve alignment -->
                    <div></div>
                    <div></div>
                    <div></div>
                    <div></div>
                    <div></div>

                    <!-- Product actions -->
                    <div class="d-flex align-items-center justify-content-end gap-2">
                        <div class="flash-sale-product-limit">
                            <label class="form-label small mb-1">
                                Giới hạn đặt
                            </label>

                            <input type="number"
                                   class="form-control form-control-sm"
                                   data-field="order-limit"
                                   min="1"
                                   step="1"
                                   value="${product.orderLimit ?? ''}" ${disabledAttr}>
                        </div>

                        ${removeButton}
                    </div>

                </div>
            </div>

            ${rows}

        </div>
    `;

        $productList.append(html);
    }


    function addProduct(product, variants) {
        const productId = Number(product.id);

        if (!productId || items.has(productId)) {
            showMessage('warning', 'Sản phẩm đã có trong chương trình.');
            return;
        }

        if (!variants || variants.length === 0) {
            showMessage('warning', 'Sản phẩm không có biến thể hợp lệ.');
            return;
        }

        const productData = {
            productId,
            productName: product.name,
            sku: product.sku,
            imageUrl: product.imageUrl || null,
            orderLimit: '',
            originalOrderLimit: null,
            variants: variants.map(variant => ({
                id: 0,
                productVariantId: Number(variant.id),
                variantName: variant.variantName,
                sku: variant.sku,
                originalPrice: variant.originalPrice,
                imageUrl: variant.imageUrl,
                stockQuantity: variant.stockQuantity ?? 0,
                salePrice: '',
                quantityLimit: '',
                soldQuantity: 0,
                reservedQuantity: 0,
                isActive: false
            }))
        };

        items.set(productId, productData);
        renderProduct(productData);
        updateEmptyState();
        updateSelectAllCheckbox();
    }

    function removeProduct(productId) {
        const product = items.get(Number(productId));

        if (!product) return;

        // Kiểm tra tất cả Variant trước khi xóa.
        const hasTransaction = product.variants.some(variant =>
            Number(variant.soldQuantity) > 0 ||
            Number(variant.reservedQuantity) > 0
        );

        if (hasTransaction) {
            showMessage(
                'warning',
                'Sản phẩm có biến thể đã phát sinh giao dịch, không thể xóa toàn bộ.'
            );
            return;
        }

        product.variants.forEach(variant => {
            if (Number(variant.id) > 0) {
                deletedItemIds.add(Number(variant.id));
            }
        });

        items.delete(Number(productId));

        $productList
            .find(`.flash-sale-product-card[data-product-id="${productId}"]`)
            .remove();

        updateEmptyState();
        updateSelectAllCheckbox();

        if (productTable) {
            productTable.ajax.reload(null, false);
        }
    }

    function removeVariant(productId, variantId) {
        const product = items.get(Number(productId));

        if (!product) return;

        const variant = product.variants.find(
            x => Number(x.productVariantId) === Number(variantId)
        );

        if (!variant) return;

        if (
            Number(variant.soldQuantity) > 0 ||
            Number(variant.reservedQuantity) > 0
        ) {
            showMessage(
                'warning',
                'Không thể xóa biến thể đã phát sinh giao dịch.'
            );
            return;
        }

        if (Number(variant.id) > 0) {
            deletedItemIds.add(Number(variant.id));
        }

        product.variants = product.variants.filter(
            x => Number(x.productVariantId) !== Number(variantId)
        );

        if (product.variants.length === 0) {
            items.delete(Number(productId));

            $productList
                .find(`.flash-sale-product-card[data-product-id="${productId}"]`)
                .remove();
        } else {
            $productList
                .find(`.flash-sale-product-card[data-product-id="${productId}"]`)
                .find(`.flash-sale-variant-row[data-variant-id="${variantId}"]`)
                .remove();
            $productList
                .find(`.flash-sale-product-card[data-product-id="${productId}"]`)
                .find('[data-field="variant-count"]')
                .text(`${product.variants.length} biến thể`);
        }

        updateEmptyState();
        updateSelectAllCheckbox();
    }

    // --------------------------------------------------
    // Product picker
    // --------------------------------------------------

    function initProductTable() {
        if (productTable) return;

        productTable = $('#productPickerTable').DataTable({
            processing: true,
            serverSide: true,
            searching: true,
            ordering: true,
            autoWidth: false,
            pageLength: 2,
            lengthMenu: [5, 10, 20, 50, 70, 100],

            ajax: {
                url: urls.getProducts,
                type: 'POST',
                contentType: 'application/json; charset=utf-8',
                headers: {
                    RequestVerificationToken: token
                },
                data: function (d) {
                    return JSON.stringify({
                        draw: d.draw,
                        start: d.start,
                        length: d.length,
                        search: d.search.value,
                        sortColumn: d.columns[d.order[0]?.column]?.data || 'name',
                        sortDirection: d.order[0]?.dir || 'asc'
                    });
                }
            },

            columns: [
                {
                    responsivePriority: 1,
                    data: 'name',
                    render: function (data, type, row) {
                        if (type !== 'display') return data;

                        const imageUrl = row.imageUrl || '/admin/assets/img/placeholder.png';

                        return `
            <div class="d-flex align-items-center gap-2">
                <img src="${escapeHtml(imageUrl)}"
                     alt="${escapeHtml(data || '')}"
                     class="rounded"
                     style="width: 42px; height: 42px; object-fit: cover;"
                     onerror="this.onerror=null;this.src='/admin/assets/img/placeholder.png';">

                <span class="fw-medium text-truncate"
                      title="${escapeHtml(data || '')}">
                    ${escapeHtml(data || '')}
                </span>
            </div>
        `;
                    }
                },
                {
                    data: 'minPrice',
                    className: 'text-end text-nowrap',
                    render: function (data, type, row) {
                        const minPrice = Number(row.minPrice || 0);
                        const maxPrice = Number(row.maxPrice || 0);

                        if (type !== 'display') {
                            return minPrice === maxPrice
                                ? minPrice
                                : `${minPrice}-${maxPrice}`;
                        }

                        const formatPrice = value =>
                            value.toLocaleString('vi-VN') + 'đ';

                        if (minPrice === maxPrice) {
                            return `<span class="fw-medium">${formatPrice(minPrice)}</span>`;
                        }

                        return `
            <span class="fw-medium">
                ${formatPrice(minPrice)} - ${formatPrice(maxPrice)}
            </span>
        `;
                    }
                },
                {
                    responsivePriority: 2,
                    data: null,
                    orderable: false,
                    searchable: false,
                    render: function (data, type, row) {
                        const alreadyAdded = items.has(Number(row.id));

                        return `
                            <button type="button"
                                    class="btn btn-sm ${alreadyAdded
                                ? 'btn-label-secondary'
                                : 'btn-primary'}"
                                    data-action="select-product"
                                    ${alreadyAdded ? 'disabled' : ''}>
                                <i class="ti ti-plus me-1"></i>
                                ${alreadyAdded ? 'Đã thêm' : 'Chọn'}
                            </button>
                        `;
                    }
                }
            ],

            order: [[1, 'asc']],


            dom:
                'rt' +
                '<"row mx-0 px-3 py-3"' +
                '<"col-sm-12 col-md-12 d-flex justify-content-end"p>' +
                '>',
        });
    }

    $('#flashSaleDate').on('change', async function () {
        await loadAvailableTimeSlots(this.value);
    });

    $('#btnOpenProductPicker').on('click', function () {
        if (isDetail) return;
        initProductTable();
        productModal.show();
    });

    $('#productPickerSearch').on('input', function () {
        if (productTable) {
            productTable.search(this.value).draw();
        }
    });

    $('#productPickerTable').on(
        'click',
        '[data-action="select-product"]',
        async function () {
            const row = productTable.row($(this).closest('tr')).data();

            if (!row) return;

            const productId = Number(row.id);

            if (items.has(productId)) return;

            try {
                const result = await postJson(urls.getAvailableVariants, {
                    flashSaleId: flashSaleId,
                    productId: productId,
                    draw: 1,
                    start: 0,
                    length: 100,
                    search: '',
                    sortColumn: 'variantname',
                    sortDirection: 'asc'
                });

                if (!result || !Array.isArray(result.data)) {
                    showMessage(
                        'error',
                        result?.message || 'Không thể tải biến thể sản phẩm.'
                    );
                    return;
                }

                const variants = result.data;

                if (variants.length === 0) {
                    showMessage(
                        'warning',
                        'Sản phẩm không có biến thể hợp lệ để thêm vào Flash Sale.'
                    );
                    return;
                }

                addProduct(row, variants);

                productTable.ajax.reload(null, false);

            } catch (error) {
                showMessage('error', 'Có lỗi khi tải biến thể sản phẩm.');
            }
        }
    );

    // --------------------------------------------------
    // Product / Variant events
    // --------------------------------------------------

    $productList.on('click', '[data-action="remove-product"]', function () {
        const productId = $(this)
            .closest('[data-product-id]')
            .data('product-id');

        removeProduct(productId);
    });
    const priceCalculationTimers = new WeakMap();

    function schedulePriceCalculation($row, field) {
        const row = $row[0];

        const oldTimer = priceCalculationTimers.get(row);

        if (oldTimer) {
            clearTimeout(oldTimer);
        }

        const timer = setTimeout(function () {
            calculateRowPrice($row, field);
            priceCalculationTimers.delete(row);
        }, 400);

        priceCalculationTimers.set(row, timer);
    }

    function calculateRowPrice($row, field) {
        const $discount = $row.find('[data-field="discount-percent"]');
        const $salePrice = $row.find('[data-field="sale-price"]');

        const productId = Number(
            $row.closest('.flash-sale-product-card').data('product-id')
        );

        const variantId = Number($row.data('variant-id'));

        const product = items.get(productId);

        const variant = product?.variants.find(
            x => Number(x.productVariantId) === variantId
        );

        if (!variant) return;

        const originalPrice = Number(variant.originalPrice);

        if (field === 'discount-percent') {
            const discount = Number($discount.val());

            if (
                !Number.isFinite(discount) ||
                discount <= 0 ||
                discount >= 100
            ) {
                $salePrice.val('');
                return;
            }

            $salePrice.val(
                calculateSalePrice(originalPrice, discount)
            );
        }

        if (field === 'sale-price') {
            const salePrice = Number($salePrice.val());

            if (
                !Number.isFinite(salePrice) ||
                salePrice <= 0 ||
                salePrice >= originalPrice
            ) {
                $discount.val('');
                return;
            }

            $discount.val(
                calculateDiscountPercent(originalPrice, salePrice)
            );
        }
    }

    // Khi nhập phần trăm giảm giá.
    $productList.on(
        'input',
        '[data-field="discount-percent"]',
        function () {
            schedulePriceCalculation(
                $(this).closest('.flash-sale-variant-row'),
                'discount-percent'
            );
        }
    );

    // Khi nhập giá khuyến mãi.
    $productList.on(
        'input',
        '[data-field="sale-price"]',
        function () {
            schedulePriceCalculation(
                $(this).closest('.flash-sale-variant-row'),
                'sale-price'
            );
        }
    );

    // Khi rời khỏi ô nhập, tính ngay để tránh lưu dữ liệu cũ.
    $productList.on(
        'change',
        '[data-field="discount-percent"], [data-field="sale-price"]',
        function () {
            const $row = $(this).closest('.flash-sale-variant-row');
            const field = $(this).data('field');

            const timer = priceCalculationTimers.get($row[0]);

            if (timer) {
                clearTimeout(timer);
                priceCalculationTimers.delete($row[0]);
            }

            calculateRowPrice($row, field);
        }
    );
    // --------------------------------------------------
    // Load Edit
    // --------------------------------------------------

    async function loadDetail() {
        if (!isEdit) return;

        try {
            const result = await $.ajax({
                url: urls.detail + flashSaleId,
                type: 'GET'
            });

            if (!result?.succeeded || !result.data) {
                showMessage(
                    'error',
                    getErrorMessage(result, 'Không thể tải thông tin Flash Sale.')
                );
                return;
            }

            const data = result.data;
            if (!isDetail) {
                $('#btnOpenProductPicker').prop('disabled', false);
            }
            $('#flashSaleName').val(data.name);
            $('#flashSaleDescription').val(data.description || '');
            $('#flashSaleIsPublished').prop('checked', data.isPublished);
            const startParts = getVietnamDateTimeParts(data.startAt);

            if (startParts) {
                $('#flashSaleDate').val(startParts.date);

                await loadAvailableTimeSlots(
                    startParts.date,
                    startParts.time
                );
            }
            // Gom các item theo Product.
            // Detail response hiện có ProductName, VariantName, SKU...
            const grouped = new Map();

            (data.items || []).forEach(item => {
                const productId = Number(item.productId);

                if (!grouped.has(productId)) {
                    grouped.set(productId, {
                        productId,
                        productName: item.productName,
                        sku: item.sku || '',
                        imageUrl: item.imageUrl || null,
                        orderLimit: item.orderLimit ?? '',
                        originalOrderLimit: Number(item.orderLimit) || 0,
                        variants: []
                    });
                }

                grouped.get(productId).variants.push({
                    id: Number(item.id),
                    productVariantId: Number(item.productVariantId),
                    variantName: item.variantName,
                    sku: item.sku,
                    originalPrice: item.originalPrice,
                    imageUrl: item.imageUrl,
                    stockQuantity: item.stockQuantity ?? 0,
                    salePrice: item.salePrice,
                    quantityLimit: item.quantityLimit,
                    soldQuantity: item.soldQuantity,
                    reservedQuantity: item.reservedQuantity,
                    isActive: item.isActive === true
                });
            });

            grouped.forEach(product => {
                items.set(product.productId, product);
                renderProduct(product);
            });

            updateEmptyState();
            updateSelectAllCheckbox();

        } catch (error) {
            showMessage('error', 'Có lỗi khi tải thông tin Flash Sale.');
        }
    }

    // --------------------------------------------------
    // Collect / Validate
    // --------------------------------------------------

    function collectItems() {
        const result = [];

        $productList.find('[data-product-id]').each(function () {
            const $product = $(this);
            const productId = Number($product.data('product-id'));

            const product = items.get(productId);

            if (!product) return;

            const rawOrderLimit = String(
                $product.find('[data-field="order-limit"]').val() ?? ''
            ).trim();

            const orderLimit = rawOrderLimit === ''
                ? null
                : Number(rawOrderLimit);

            $product.find('[data-variant-id]').each(function () {
                const $row = $(this);
                const variantId = Number($row.data('variant-id'));

                const variant = product.variants.find(
                    x => Number(x.productVariantId) === variantId
                );

                if (!variant) return;

                result.push({
                    id: Number(variant.id) || 0,
                    productId,
                    productVariantId: variantId,
                    salePrice: Number(
                        $row.find('[data-field="sale-price"]').val()
                    ),
                    quantityLimit: Number(
                        $row.find('[data-field="quantity-limit"]').val()
                    ),
                    orderLimit,
                    isActive: $row.find('[data-field="is-active"]').is(':checked'),
                    originalPrice: Number(variant.originalPrice),
                    soldQuantity: Number(variant.soldQuantity) || 0,
                    reservedQuantity: Number(variant.reservedQuantity) || 0
                });
            });
        });

        return result;
    }
    function validateProgram() {
        const name = ($('#flashSaleName').val() || '').trim();
        const date = $('#flashSaleDate').val();
        const timeSlotId = Number($('#flashSaleTimeSlotId').val());

        if (!name) {
            showMessage('warning', 'Vui lòng nhập tên chương trình.');
            return false;
        }

        if (!date) {
            showMessage('warning', 'Vui lòng chọn ngày diễn ra.');
            return false;
        }

        if (!timeSlotId || timeSlotId <= 0) {
            showMessage('warning', 'Vui lòng chọn khung giờ.');
            return false;
        }

        return true;
    }

    function validateItems(requireAtLeastOne = false) {
        const selectedItems = collectItems();

        if (selectedItems.length === 0) {
            if (requireAtLeastOne) {
                showMessage(
                    'warning',
                    'Vui lòng thêm ít nhất một biến thể trước khi công bố.'
                );
                return false;
            }

            return true;
        }
        for (const [productId, product] of items) {
            const $input = $productList
                .find(`.flash-sale-product-card[data-product-id="${productId}"]`)
                .find('[data-field="order-limit"]');

            const rawOrderLimit = String($input.val() ?? '').trim();
            // Để trống = không giới hạn.
            if (rawOrderLimit === '') {
                continue;
            }

            const orderLimit = Number(rawOrderLimit);

            if (!Number.isInteger(orderLimit) || orderLimit <= 0) {
                showMessage(
                    'warning',
                    `Giới hạn đặt hàng của sản phẩm ${product.productName} phải là số nguyên lớn hơn 0 hoặc để trống.`
                );
                return false;
            }
        }
        for (const item of selectedItems) {
            if (!Number.isFinite(item.salePrice) || item.salePrice <= 0) {
                showMessage(
                    'warning',
                    'Vui lòng nhập giá Flash Sale hợp lệ.'
                );
                return false;
            }

            if (item.salePrice >= item.originalPrice) {
                showMessage(
                    'warning',
                    'Giá Flash Sale phải thấp hơn giá gốc.'
                );
                return false;
            }

            if (!Number.isInteger(item.quantityLimit) ||
                item.quantityLimit <= 0) {
                showMessage(
                    'warning',
                    'Số lượng giới hạn phải lớn hơn 0.'
                );
                return false;
            }

            if (item.quantityLimit <
                item.soldQuantity + item.reservedQuantity) {
                showMessage(
                    'warning',
                    'Số lượng giới hạn không được nhỏ hơn số lượng đã bán và đang giữ.'
                );
                return false;
            }
        }

        return true;
    }
    // --------------------------------------------------
    // Save
    // --------------------------------------------------

    async function saveProgram(isPublished) {
        const request = {
            name: $('#flashSaleName').val().trim(),
            description: $('#flashSaleDescription').val().trim() || null,
            date: $('#flashSaleDate').val(),
            timeSlotId: Number($('#flashSaleTimeSlotId').val()),
            isPublished: isPublished
        };

        if (isEdit) {
            request.id = flashSaleId;
            return await postJson(urls.edit, request);
        }

        return await postJson(urls.create, request);
    }

    $('#flashSaleIsPublished').on('change', async function () {
        if (isDetail) return;
        const $switch = $(this);
        const isPublished = this.checked;
        const wasNew = !isEdit;
        if (!isPublished) {
            if (!isEdit) return;

            try {
                $switch.prop('disabled', true);

                await synchronizeItems();

                // Lưu trạng thái chưa công bố.
                const result = await saveProgram(false);

                if (!result?.succeeded) {
                    throw new Error(
                        getErrorMessage(result, 'Không thể cập nhật trạng thái.')
                    );
                }

                showMessage(
                    'success',
                    'Đã chuyển Flash Sale về trạng thái chưa công bố.'
                );
            } catch (error) {
                $switch.prop('checked', true);

                showMessage(
                    'error',
                    error.message || 'Không thể cập nhật trạng thái.'
                );
            } finally {
                $switch.prop('disabled', false);
            }

            return;
        }

        if (!validateProgram() || !validateItems(false)) {
            $switch.prop('checked', false);
            return;
        }

        try {
            $switch.prop('disabled', true);

            if (isEdit) {
                await synchronizeItems();
            }

            // Tạo mới hoặc cập nhật và công bố.
            const result = await saveProgram(true);

            if (!result?.succeeded) {
                throw new Error(
                    getErrorMessage(result, 'Không thể công bố chương trình.')
                );
            }

            if (!isEdit && result.data) {
                flashSaleId = Number(result.data);
                isEdit = flashSaleId > 0;

                $('#flashSaleId').val(flashSaleId);

                // Mở chức năng thêm sản phẩm.
                $('#btnOpenProductPicker').prop('disabled', false);
            }

            showMessage(
                'success',
                isEdit
                    ? 'Công bố Flash Sale thành công. Bạn có thể thêm sản phẩm.'
                    : 'Tạo Flash Sale thành công.'
            );

        } catch (error) {
            $switch.prop('checked', false);

            showMessage('error', error.message || 'Không thể cập nhật Flash Sale.');
        } finally {
            $switch.prop('disabled', false);
        }
    });

    $form.on('submit', async function (event) {
        event.preventDefault();
        if (isDetail) return;
        if (!isEdit) {
            showMessage(
                'warning',
                'Vui lòng bật công bố để tạo chương trình trước khi thêm sản phẩm.'
            );
            return;
        }

        if (!validateProgram() || !validateItems(false)) return;

        const $button = $('#btnSaveFlashSale');
        $button.prop('disabled', true);

        try {
            const shouldPublish = $('#flashSaleIsPublished').is(':checked');

            // Bước 1: Lưu thông tin chương trình dưới dạng nháp.
            const draftResult = await saveProgram(false);

            if (!draftResult?.succeeded) {
                throw new Error(
                    getErrorMessage(
                        draftResult,
                        'Không thể cập nhật thông tin chương trình.'
                    )
                );
            }

            // Bước 2: Đồng bộ sản phẩm và biến thể.
            await synchronizeItems();

            // Bước 3: Công bố nếu switch đang bật.
            if (shouldPublish) {
                const publishResult = await saveProgram(true);

                if (!publishResult?.succeeded) {
                    throw new Error(
                        getErrorMessage(
                            publishResult,
                            'Không thể công bố chương trình.'
                        )
                    );
                }
            }

            await Swal.fire({
                icon: 'success',
                text: shouldPublish
                    ? 'Cập nhật và công bố Flash Sale thành công.'
                    : 'Lưu Flash Sale thành công.',
                confirmButtonText: 'Đóng'
            });

            window.location.href = '/admin/flash-sale';

        } catch (error) {
            showMessage(
                'error',
                error.message || 'Có lỗi xảy ra khi lưu Flash Sale.'
            );
        } finally {
            $button.prop('disabled', false);
        }
    });

    async function synchronizeItems() {
        // 1. Xóa các Item cũ đã bị loại khỏi Form.
        for (const itemId of deletedItemIds) {
            const result = await postForm(urls.removeItem, {
                id: itemId
            });

            if (!result?.succeeded) {
                throw new Error(
                    getErrorMessage(result, 'Không thể xóa biến thể.')
                );
            }
        }

        const selectedItems = collectItems();

        // 2. Cập nhật OrderLimit cho các Product đã tồn tại.
        const updatedProducts = new Set();

        for (const item of selectedItems) {
            if (item.id <= 0 || updatedProducts.has(item.productId)) {
                continue;
            }

            const product = items.get(item.productId);

            if (!product) continue;

            const orderLimit = item.orderLimit === '' || item.orderLimit == null
                ? null
                : Number(item.orderLimit);

            const originalOrderLimit = product.originalOrderLimit == null
                ? null
                : Number(product.originalOrderLimit);

            if (originalOrderLimit !== orderLimit) {
                const result = await postJson(
                    urls.updateProductOrderLimit,
                    {
                        eventId: flashSaleId,
                        productId: item.productId,
                        orderLimit: orderLimit
                    }
                );

                if (!result?.succeeded) {
                    throw new Error(
                        getErrorMessage(
                            result,
                            'Không thể cập nhật giới hạn đặt hàng.'
                        )
                    );
                }

                product.originalOrderLimit = orderLimit;
            }

            updatedProducts.add(item.productId);
        }

        console.log(updatedProducts);
        // 3. Thêm mới hoặc cập nhật các Variant.
        for (const item of selectedItems) {
            let result;

            if (item.id > 0) {
                result = await postJson(urls.editItem, {
                    id: item.id,
                    salePrice: item.salePrice,
                    quantityLimit: item.quantityLimit,
                    isActive: item.isActive
                });
            } else {
                result = await postJson(urls.addItem, {
                    eventId: flashSaleId,
                    productVariantId: item.productVariantId,
                    salePrice: item.salePrice,
                    quantityLimit: item.quantityLimit,
                    orderLimit: item.orderLimit,
                    isActive: item.isActive
                });
            }

            if (!result?.succeeded) {
                throw new Error(
                    getErrorMessage(result, 'Không thể lưu biến thể sản phẩm.')
                );
            }
        }
    }

    function getSelectedVariants() {
        const selected = [];

        $productList
            .find('[data-action="select-variant"]:checked')
            .each(function () {
                const $row = $(this).closest('.flash-sale-variant-row');
                const $product = $(this).closest('.flash-sale-product-card');

                selected.push({
                    productId: Number($product.data('product-id')),
                    variantId: Number($row.data('variant-id')),
                    $row
                });
            });

        return selected;
    }

    function updateSelectAllCheckbox() {
        const $allVariants = $productList.find(
            '[data-action="select-variant"]'
        );

        const $selectedVariants = $productList.find(
            '[data-action="select-variant"]:checked'
        );

        const total = $allVariants.length;
        const selected = $selectedVariants.length;

        const $checkAll = $('#checkAllProducts');

        $checkAll.prop('checked', total > 0 && selected === total);
        $checkAll.prop('indeterminate', selected > 0 && selected < total);

        $('#selectedProductCount').text(selected);

        // Cập nhật checkbox cấp Product.
        $productList.find('.flash-sale-product-card').each(function () {
            const $product = $(this);

            const $variants = $product.find(
                '[data-action="select-variant"]'
            );

            const $checked = $variants.filter(':checked');

            const $productCheckbox = $product.find(
                '[data-action="select-product"]'
            );

            $productCheckbox.prop(
                'checked',
                $variants.length > 0 && $checked.length === $variants.length
            );

            $productCheckbox.prop(
                'indeterminate',
                $checked.length > 0 && $checked.length < $variants.length
            );
        });
    }
    // Chọn tất cả Variant trong một Product.
    $productList.on(
        'change',
        '[data-action="select-product"]',
        function () {
            const checked = $(this).is(':checked');

            $(this)
                .closest('.flash-sale-product-card')
                .find('[data-action="select-variant"]')
                .prop('checked', checked);

            updateSelectAllCheckbox();
        }
    );

    // Chọn từng Variant.
    $productList.on(
        'change',
        '[data-action="select-variant"]',
        function () {
            updateSelectAllCheckbox();
        }
    );

    // Chọn tất cả Variant trên toàn bộ chương trình.
    $('#checkAllProducts').on('change', function () {
        const checked = $(this).is(':checked');

        $productList
            .find('[data-action="select-variant"]')
            .prop('checked', checked);

        updateSelectAllCheckbox();
    });

    // Bỏ chọn toàn bộ.
    $('#btnClearProductSelection').on('click', function () {
        $productList
            .find('[data-action="select-variant"], [data-action="select-product"]')
            .prop({
                checked: false,
                indeterminate: false
            });

        $('#checkAllProducts').prop({
            checked: false,
            indeterminate: false
        });

        updateSelectAllCheckbox();
    });
    $('#btnBulkUpdate').on('click', function () {
        const selected = getSelectedVariants();

        if (!selected.length) {
            showMessage('warning', 'Vui lòng chọn ít nhất một biến thể.');
            return;
        }

        const discountPercent = $('#bulkDiscountPercent').val();
        const quantityLimit = $('#bulkQuantity').val();
        const orderLimit = $('#bulkOrderLimit').val();

        const updateDiscount = discountPercent !== '';
        const updateQuantity = quantityLimit !== '';
        const updateOrderLimit = orderLimit !== '';

        if (!updateDiscount && !updateQuantity && !updateOrderLimit) {
            showMessage('warning', 'Vui lòng nhập ít nhất một thông tin cần cập nhật.');
            return;
        }

        if (updateDiscount &&
            (!Number.isFinite(Number(discountPercent)) ||
                Number(discountPercent) <= 0 ||
                Number(discountPercent) >= 100)) {
            showMessage('warning', 'Phần trăm giảm giá phải lớn hơn 0 và nhỏ hơn 100.');
            return;
        }

        if (updateQuantity &&
            (!Number.isInteger(Number(quantityLimit)) ||
                Number(quantityLimit) <= 0)) {
            showMessage('warning', 'Số lượng khuyến mãi phải là số nguyên lớn hơn 0.');
            return;
        }

        if (updateOrderLimit &&
            (!Number.isInteger(Number(orderLimit)) ||
                Number(orderLimit) <= 0)) {
            showMessage('warning', 'Giới hạn đặt hàng phải là số nguyên lớn hơn 0.');
            return;
        }

        const affectedProducts = new Set();

        for (const selectedItem of selected) {
            const product = items.get(selectedItem.productId);
            const variant = product?.variants.find(
                x => Number(x.productVariantId) === selectedItem.variantId
            );

            if (!variant) continue;

            if (updateDiscount) {
                const $discount = selectedItem.$row
                    .find('[data-field="discount-percent"]');

                const $salePrice = selectedItem.$row
                    .find('[data-field="sale-price"]');

                const timer = priceCalculationTimers.get(selectedItem.$row[0]);

                if (timer) {
                    clearTimeout(timer);
                    priceCalculationTimers.delete(selectedItem.$row[0]);
                }

                $discount.val(Number(discountPercent).toFixed(2));

                $salePrice.val(
                    calculateSalePrice(
                        variant.originalPrice,
                        discountPercent
                    )
                );
            }

            if (updateQuantity) {
                selectedItem.$row
                    .find('[data-field="quantity-limit"]')
                    .val(quantityLimit);
            }

            if (updateOrderLimit) {
                affectedProducts.add(selectedItem.productId);
            }
        }

        // OrderLimit thuộc Product, không thuộc Variant.
        affectedProducts.forEach(productId => {
            $productList
                .find(`[data-product-id="${productId}"]`)
                .find('[data-field="order-limit"]')
                .val(orderLimit);
        });

       // showMessage('success', 'Đã cập nhật thông tin các biến thể được chọn.');
    });

    $('#btnBulkEnable').on('click', function () {
        const selected = getSelectedVariants();

        if (!selected.length) {
            showMessage('warning', 'Vui lòng chọn ít nhất một biến thể.');
            return;
        }

        selected.forEach(item => {
            item.$row
                .find('[data-field="is-active"]')
                .prop('checked', true);
        });

        showMessage('success', 'Đã bật các biến thể được chọn.');
    });
    $('#btnBulkDisable').on('click', function () {
        const selected = getSelectedVariants();

        if (!selected.length) {
            showMessage('warning', 'Vui lòng chọn ít nhất một biến thể.');
            return;
        }

        selected.forEach(item => {
            item.$row
                .find('[data-field="is-active"]')
                .prop('checked', false);
        });

        showMessage('success', 'Đã tắt các biến thể được chọn.');
    });
    $('#btnBulkDelete').on('click', async function () {
        const selected = getSelectedVariants();

        if (!selected.length) {
            showMessage('warning', 'Vui lòng chọn ít nhất một biến thể.');
            return;
        }

        const confirmed = window.Swal
            ? await Swal.fire({
                icon: 'warning',
                text: `Xóa ${selected.length} biến thể đã chọn khỏi Flash Sale?`,
                showCancelButton: true,
                confirmButtonText: 'Xóa',
                cancelButtonText: 'Hủy'
            })
            : { isConfirmed: confirm('Xóa các biến thể đã chọn?') };

        if (!confirmed.isConfirmed) return;

        const grouped = new Map();

        selected.forEach(item => {
            if (!grouped.has(item.productId)) {
                grouped.set(item.productId, []);
            }

            grouped.get(item.productId).push(item.variantId);
        });

        // Kiểm tra toàn bộ trước khi xóa.
        for (const [productId, variantIds] of grouped) {
            const product = items.get(productId);

            for (const variantId of variantIds) {
                const variant = product?.variants.find(
                    x => Number(x.productVariantId) === variantId
                );

                if (!variant) continue;

                if (
                    Number(variant.soldQuantity) > 0 ||
                    Number(variant.reservedQuantity) > 0
                ) {
                    showMessage(
                        'warning',
                        'Có biến thể đã phát sinh giao dịch, không thể xóa.'
                    );
                    return;
                }
            }
        }

        // Tất cả đều hợp lệ mới tiến hành xóa.
        for (const [productId, variantIds] of grouped) {
            for (const variantId of variantIds) {
                removeVariant(productId, variantId);
            }
        }

        updateSelectAllCheckbox();
    });



    function initFlashSaleHeaderScroll() {
        const workspace = document.getElementById('flashSaleProductWorkspace');

        if (!workspace) return;

        const header = workspace.querySelector('.flash-sale-sticky-columns');
        const productScroll = workspace.querySelector('.flash-sale-table-scroll');

        if (!header || !productScroll) return;

        // Tránh đăng ký sự kiện nhiều lần
        if (productScroll.dataset.headerScrollInitialized === 'true') return;

        productScroll.dataset.headerScrollInitialized = 'true';

        let syncing = false;

        productScroll.addEventListener('scroll', function () {
            if (syncing) return;

            syncing = true;
            header.scrollLeft = productScroll.scrollLeft;
            syncing = false;
        }, { passive: true });

        header.addEventListener('scroll', function () {
            if (syncing) return;

            syncing = true;
            productScroll.scrollLeft = header.scrollLeft;
            syncing = false;
        }, { passive: true });
    }


    // --------------------------------------------------
    // Init
    // --------------------------------------------------
    applyDetailMode();
    loadDetail();
    initFlashSaleHeaderScroll();
})(jQuery);
