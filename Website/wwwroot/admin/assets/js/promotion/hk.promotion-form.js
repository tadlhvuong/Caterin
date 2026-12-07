
(function ($) {
    'use strict';

    const modalSelector = '#promotion-modal';
    const formSelector = '#promotion-form';
    const tokenSelector =
        '#promotion-antiforgery-form input[name="__RequestVerificationToken"]';

    const urls = {
        form: '/admin/promotion/form',
        create: '/admin/promotion/create',
        edit: '/admin/promotion/edit',
        detail: '/admin/promotion/detail/',
        products: '/admin/promotion/search-products',
        categories: '/admin/promotion/search-categories'
    };

    let promotionModal = null;
    let rewardIndex = 0;
    let isSaving = false;

    // =========================================================
    // Common helpers
    // =========================================================

    function getToken() {
        return $(tokenSelector).val();
    }

    function getFormValue(id) {
        return $(`#${id}`).val();
    }

    function getNullableNumber(value) {
        if (value === null || value === undefined || value === '') {
            return null;
        }

        const number = Number(value);
        return Number.isFinite(number) ? number : null;
    }

    function getSelectedKind(selector) {
        return $(`${selector} option:selected`).data('kind');
    }

    function getResponseData(response) {
        return response?.data ?? response;
    }

    function escapeHtml(value) {
        return $('<div>').text(value ?? '').html();
    }

    function showError(message) {
        Toast.error(message || 'Đã xảy ra lỗi. Vui lòng thử lại.');
    }

    function toggleGroup(selector, visible) {
        $(selector).toggle(visible);
    }

    function resetSaveButton() {
        const $button = $('#btn-save-promotion');

        if ($button.length) {
            $button.prop('disabled', false)
                .html('<i class="ti ti-device-floppy me-1"></i>Lưu chương trình');
        }

        isSaving = false;
    }

    // =========================================================
    // Form visibility
    // =========================================================

    function updatePromotionFormVisibility() {
        const type = getSelectedKind('#promotion-type');

        const isPercentage = type === 'Percentage';
        const isFixedAmount = type === 'FixedAmount';
        const isFreeShipping = type === 'FreeShipping';
        const isBuyXGetY = type === 'BuyXGetY';

        const $scope = $('#promotion-scope');

        // Xác định phạm vi bắt buộc theo loại Promotion.
        let requiredScope = null;

        if (isFreeShipping) {
            requiredScope = 'Order';
        } else if (isBuyXGetY) {
            requiredScope = 'Products';
        }

        // Ẩn các lựa chọn phạm vi không hợp lệ.
        $scope.find('option').each(function () {
            const kind = $(this).data('kind');

            const isRestrictedOption =
                requiredScope !== null &&
                kind !== requiredScope &&
                $(this).val() !== '';

            $(this).prop('hidden', isRestrictedOption);
        });

        // Tự động chọn phạm vi bắt buộc.
        if (requiredScope !== null) {
            const $requiredOption = $scope.find(
                `option[data-kind="${requiredScope}"]`
            );

            if ($requiredOption.length) {
                $scope.val($requiredOption.val());
            }
        }

        $scope.prop('disabled', requiredScope !== null);

        const scope = getSelectedKind('#promotion-scope');

        const isProducts = scope === 'Products';
        const isCategories = scope === 'Categories';

        // Discount.
        toggleGroup('#promotion-discount-section', !isBuyXGetY);

        toggleGroup(
            '#promotion-discount-value-group',
            !isFreeShipping && !isBuyXGetY
        );

        toggleGroup(
            '#promotion-max-discount-group',
            isPercentage || isFixedAmount
        );

        toggleGroup(
            '#promotion-max-shipping-group',
            isFreeShipping
        );

        // Scope.
        toggleGroup(
            '#promotion-products-section',
            !isFreeShipping && (isProducts || isCategories)
        );

        toggleGroup(
            '#promotion-product-group',
            !isFreeShipping && isProducts
        );

        toggleGroup(
            '#promotion-category-group',
            !isFreeShipping && isCategories
        );

        // Buy X Get Y.
        toggleGroup('#promotion-buyxgety-section', isBuyXGetY);

        // Validation.
        $('#promotion-discount-value')
            .prop('required', isPercentage || isFixedAmount);

        $('#promotion-product-ids')
            .prop('required', !isFreeShipping && isProducts && !isBuyXGetY);

        $('#promotion-category-ids')
            .prop('required', isCategories);

        $('#promotion-buy-quantity')
            .prop('required', isBuyXGetY);

        $('#promotion-get-quantity')
            .prop('required', isBuyXGetY);

        // Hint.
        let hint = '';

        if (isPercentage) {
            hint = 'Nhập tỷ lệ phần trăm, lớn hơn 0 và tối đa 100.';
        } else if (isFixedAmount) {
            hint = 'Nhập số tiền giảm cố định.';
        } else if (isFreeShipping) {
            hint = 'Chương trình miễn phí vận chuyển áp dụng cho toàn bộ đơn hàng.';
        } else if (isBuyXGetY) {
            hint = 'Chọn sản phẩm áp dụng, số lượng mua và danh sách sản phẩm được tặng.';
        }

        $('#promotion-discount-hint').text(hint);
    }

    // =========================================================
    // Select2
    // =========================================================

    function destroySelect2(selector) {
        const $select = $(selector);

        if ($select.hasClass('select2-hidden-accessible')) {
            $select.select2('destroy');
        }
    }

    function createAjaxSelect2(selector, options) {
        const $select = $(selector);

        if (!$select.length) {
            return;
        }

        destroySelect2($select);

        $select.select2({
            width: '100%',
            dropdownParent: $(modalSelector),
            placeholder: options.placeholder,
            allowClear: true,
            multiple: options.multiple ?? true,
            ajax: {
                url: options.url,
                dataType: 'json',
                delay: 300,

                data: function (params) {
                    return {
                        search: params.term || '',
                        page: params.page || 1
                    };
                },

                processResults: function (response) {
                    const data = getResponseData(response);

                    return {
                        results: data?.results || [],
                        pagination: data?.pagination || {
                            more: false
                        }
                    };
                },

                cache: true
            }
        });
    }

    function initializeProductSelect() {
        createAjaxSelect2('#promotion-product-ids', {
            url: urls.products,
            placeholder: 'Chọn sản phẩm áp dụng',
            multiple: true
        });
    }

    function initializeCategorySelect() {
        createAjaxSelect2('#promotion-category-ids', {
            url: urls.categories,
            placeholder: 'Chọn danh mục áp dụng',
            multiple: true
        });
    }

    function loadSelectedOptions(url, ids, selector) {
        const $select = $(selector);

        const selectedIds = [...new Set(
            (ids || [])
                .map(Number)
                .filter(id => Number.isInteger(id) && id > 0)
        )];

        $select.empty();

        if (!selectedIds.length) {
            $select.trigger('change');
            return $.Deferred().resolve().promise();
        }

        return $.ajax({
            url: url,
            type: 'GET',
            traditional: true,
            data: {
                ids: selectedIds
            }
        }).done(function (response) {
            const data = getResponseData(response);

            (data?.results || []).forEach(function (item) {
                const option = new Option(
                    item.text,
                    item.id,
                    true,
                    true
                );

                $select.append(option);
            });

            $select.trigger('change');
        });
    }

    // =========================================================
    // Buy X Get Y reward products
    // =========================================================

    function initializeRewardSelect($select, selectedProductId) {
        createAjaxSelect2($select, {
            url: urls.products,
            placeholder: 'Chọn sản phẩm tặng',
            multiple: false
        });

        if (selectedProductId) {
            loadSelectedOptions(
                urls.products,
                [selectedProductId],
                $select
            );
        }
    }

    function addRewardProduct(productId = null, quantity = 1) {
        const index = rewardIndex++;

        const html = `
        <div class="row g-2 align-items-start js-reward-row"
             data-index="${index}">
            <div class="col-8">
                <select class="form-select js-reward-product-select"
                        data-index="${index}">
                </select>
            </div>

            <div class="col-3">
                <input type="number"
                       class="form-control js-reward-quantity"
                       min="1"
                       step="1"
                       value="${quantity || 1}">
            </div>

            <div class="col-1 d-flex justify-content-end">
                <button type="button"
                        class="btn btn-icon btn-label-danger js-remove-reward"
                        title="Xóa sản phẩm tặng">
                    <i class="ti ti-trash"></i>
                </button>
            </div>
        </div>`;

        const $row = $(html);

        $('#promotion-reward-products').append($row);

        const $select = $row.find('.js-reward-product-select');

        createAjaxSelect2($select, {
            url: urls.products,
            placeholder: 'Chọn sản phẩm tặng',
            multiple: false
        });

        if (!productId) {
            return $.Deferred().resolve().promise();
        }

        return loadSelectedOptions(
            urls.products,
            [productId],
            $select
        );
    }

    // =========================================================
    // Reset and initialize
    // =========================================================

    function resetPromotionForm() {
        const form = $(formSelector)[0];

        if (!form) {
            return;
        }

        form.reset();

        $('#promotion-id').val(0);

        $('#promotion-product-ids')
            .empty()
            .trigger('change');

        $('#promotion-category-ids')
            .empty()
            .trigger('change');

        $('#promotion-reward-products').empty();

        rewardIndex = 0;
        isSaving = false;

        $('#promotion-discount-value').val(0);
        $('#promotion-sort-order').val(0);

        $('#promotion-is-published').prop('checked', false);

        resetSaveButton();
        updatePromotionFormVisibility();
    }

    function initializeFormControls() {
        if (!$(formSelector).length) {
            return;
        }

        initializeProductSelect();
        initializeCategorySelect();

        updatePromotionFormVisibility();
    }

    // =========================================================
    // Date handling
    // =========================================================

    function setDateTimeValue(selector, value) {
        if (!value) {
            $(selector).val('');
            return;
        }

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) {
            $(selector).val('');
            return;
        }

        const localDate = new Date(
            date.getTime() - date.getTimezoneOffset() * 60000
        );

        $(selector).val(
            localDate.toISOString().slice(0, 16)
        );
    }

    // =========================================================
    // Fill edit form
    // =========================================================

    function fillPromotionForm(data) {
        resetPromotionForm();

        $('#promotion-id').val(data.id || 0);
        $('#promotion-name').val(data.name || '');
        $('#promotion-description').val(data.description || '');

        $('#promotion-type').val(String(data.promotionType));
        $('#promotion-scope').val(String(data.promotionScope));

        $('#promotion-discount-value')
            .val(data.discountValue ?? 0);

        $('#promotion-max-discount')
            .val(data.maximumDiscountAmount ?? '');

        $('#promotion-min-order')
            .val(data.minimumOrderAmount ?? '');

        $('#promotion-max-shipping')
            .val(data.maximumShippingDiscount ?? '');

        $('#promotion-buy-quantity')
            .val(data.buyQuantity ?? '');

        $('#promotion-get-quantity')
            .val(data.getQuantity ?? '');

        setDateTimeValue('#promotion-start-at', data.startAt);
        setDateTimeValue('#promotion-end-at', data.endAt);

        $('#promotion-usage-limit')
            .val(data.usageLimit ?? '');

        $('#promotion-user-usage-limit')
            .val(data.usageLimitPerUser ?? '');

        $('#promotion-sort-order')
            .val(data.sortOrder ?? 0);

        $('#promotion-combine-coupons')
            .prop('checked', !!data.canCombineWithCoupons);

        $('#promotion-combine-promotions')
            .prop('checked', !!data.canCombineWithOtherPromotions);

        $('#promotion-is-published')
            .prop('checked', !!data.isPublished);

        updatePromotionFormVisibility();

        const requests = [
            loadSelectedOptions(
                urls.products,
                data.productIds || [],
                '#promotion-product-ids'
            ),

            loadSelectedOptions(
                urls.categories,
                data.categoryIds || [],
                '#promotion-category-ids'
            )
        ];

        (data.rewardProducts || []).forEach(function (item) {
            requests.push(
                addRewardProduct(item.productId, item.quantity)
            );
        });

        return $.when.apply($, requests);
    }

    // =========================================================
    // Build request
    // =========================================================

    function buildPromotionRequest() {
        const type = getSelectedKind('#promotion-type');
        const scope = getSelectedKind('#promotion-scope');

        const isPercentage = type === 'Percentage';
        const isFixedAmount = type === 'FixedAmount';
        const isFreeShipping = type === 'FreeShipping';
        const isBuyXGetY = type === 'BuyXGetY';

        const isProducts = scope === 'Products';
        const isCategories = scope === 'Categories';

        const productIds = isProducts
            ? ($('#promotion-product-ids').val() || []).map(Number)
            : [];

        const categoryIds = isCategories
            ? ($('#promotion-category-ids').val() || []).map(Number)
            : [];

        const rewardProducts = [];

        if (isBuyXGetY) {
            $('#promotion-reward-products .js-reward-row').each(function () {
                const productId = Number(
                    $(this).find('.js-reward-product-select').val()
                );

                const quantity = Number(
                    $(this).find('.js-reward-quantity').val()
                );

                if (productId > 0 && quantity > 0) {
                    rewardProducts.push({
                        productId,
                        quantity
                    });
                }
            });
        }

        return {
            name: getFormValue('promotion-name').trim(),

            description:
                getFormValue('promotion-description').trim() || null,

            promotionType: Number(getFormValue('promotion-type')),
            promotionScope: Number(getFormValue('promotion-scope')),

            discountValue: isPercentage || isFixedAmount
                ? Number(getFormValue('promotion-discount-value') || 0)
                : 0,

            maximumDiscountAmount: isPercentage
                ? getNullableNumber(getFormValue('promotion-max-discount'))
                : null,

            maximumShippingDiscount: isFreeShipping
                ? getNullableNumber(getFormValue('promotion-max-shipping'))
                : null,

            minimumOrderAmount: getNullableNumber(
                getFormValue('promotion-min-order')
            ),

            buyQuantity: isBuyXGetY
                ? getNullableNumber(getFormValue('promotion-buy-quantity'))
                : null,

            getQuantity: isBuyXGetY
                ? getNullableNumber(getFormValue('promotion-get-quantity'))
                : null,

            startAt: getFormValue('promotion-start-at'),
            endAt: getFormValue('promotion-end-at'),

            usageLimit: getNullableNumber(
                getFormValue('promotion-usage-limit')
            ),

            usageLimitPerUser: getNullableNumber(
                getFormValue('promotion-user-usage-limit')
            ),

            canCombineWithCoupons:
                $('#promotion-combine-coupons').is(':checked'),

            canCombineWithOtherPromotions:
                $('#promotion-combine-promotions').is(':checked'),

            isPublished:
                $('#promotion-is-published').is(':checked'),

            sortOrder: Number(
                getFormValue('promotion-sort-order') || 0
            ),

            productIds,
            categoryIds,
            rewardProducts
        };
    }
    // =========================================================
    // Save
    // =========================================================

    function savePromotion(event) {
        event.preventDefault();

        if (isSaving) {
            return;
        }

        const form = $(formSelector)[0];

        if (!form) {
            return;
        }

        if (!form.checkValidity()) {
            form.reportValidity();
            return;
        }

        const id = Number($('#promotion-id').val());
        const isEdit = id > 0;

        const payload = buildPromotionRequest();

        isSaving = true;

        const $button = $('#btn-save-promotion');
        const originalHtml = $button.html();

        $button.prop('disabled', true)
            .html(
                '<span class="spinner-border spinner-border-sm me-1"></span>Đang lưu...'
            );

        $.ajax({
            url: isEdit
                ? `${urls.edit}?id=${encodeURIComponent(id)}`
                : urls.create,

            type: 'POST',
            contentType: 'application/json',

            headers: {
                RequestVerificationToken: getToken()
            },

            data: JSON.stringify(payload)
        })
            .done(function (response) {
                if (response?.succeeded) {
                    Toast.success(
                        response.message ||
                        (isEdit
                            ? 'Cập nhật chương trình thành công.'
                            : 'Thêm chương trình thành công.')
                    );

                    promotionModal?.hide();

                    if ($.fn.DataTable.isDataTable('#promotion-table')) {
                        $('#promotion-table')
                            .DataTable()
                            .ajax.reload(null, false);
                    }
                } else {
                    showError(response?.message || 'Không thể lưu chương trình.');
                }
            })
            .fail(function (xhr) {
                const response = xhr.responseJSON;

                showError(
                    response?.message ||
                    'Đã xảy ra lỗi khi lưu chương trình.'
                );
            })
            .always(function () {
                isSaving = false;

                $button.prop('disabled', false)
                    .html(originalHtml);
            });
    }
    function loadPromotionForm() {
        return $.ajax({
            url: urls.form,
            type: 'GET',
            cache: false
        }).done(function (html) {
            $('#promotion-modal-body').html(html);

            // Khởi tạo Select2 và các controls sau khi partial đã được nạp.
            initializeFormControls();
        }).fail(function (xhr) {
            console.error('Load promotion form failed:', xhr.responseText);

            showError('Không thể tải biểu mẫu Promotion.');
        });
    }
    // =========================================================
    // Open modal
    // =========================================================

    function openCreateModal() {
        loadPromotionForm().done(function () {
            resetPromotionForm();

            $('#promotion-modal-title').text('Thêm Promotion');

            promotionModal.show();
        });
    }

    function openEditModal(id) {
        loadPromotionForm().done(function () {
            $.ajax({
                url: urls.detail + id,
                type: 'GET',
                success: function (response) {
                    const result = getResponseData(response);

                    if (!response.succeeded || !result) {
                        showError(response.message || 'Không thể tải thông tin Promotion.');
                        return;
                    }

                    fillPromotionForm(result);

                    $('#promotion-modal-title').text('Cập nhật Promotion');

                    promotionModal.show();
                },
                error: function (xhr) {
                    console.error('Get promotion detail failed:', xhr.responseText);

                    showError('Không thể tải thông tin Promotion.');
                }
            });
        });
    }

    // =========================================================
    // Events
    // =========================================================

    $(function () {
        const modalElement = document.querySelector(modalSelector);

        if (!modalElement) {
            return;
        }

        promotionModal =
            bootstrap.Modal.getOrCreateInstance(modalElement);


        $(document).on(
            'change',
            '#promotion-type, #promotion-scope',
            updatePromotionFormVisibility
        );

        $(document).on('click', '#btn-add-reward-product', function () {
            addRewardProduct();
        });

        $(document).on('click', '.js-remove-reward', function () {
            const $select = $(this)
                .closest('.js-reward-row')
                .find('.js-reward-product-select');

            destroySelect2($select);

            $(this).closest('.js-reward-row').remove();
        });

        $(document).on('submit', formSelector, savePromotion);

        $(document).on('promotion:create', openCreateModal);

        $(document).on('promotion:edit', function (event, id) {
            openEditModal(id);
        });

        $(modalSelector).on('hidden.bs.modal', function () {
            resetPromotionForm();
        });
    });

})(jQuery);
