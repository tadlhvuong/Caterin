
(function ($, window, document) {
    'use strict';

    const CouponForm = {
        urls: {
            form: '/admin/coupon/form',
            detail: '/admin/coupon/detail',
            create: '/admin/coupon/create',
            edit: '/admin/coupon/edit',
            searchProducts: '/admin/coupon/search-products',
            searchCategories: '/admin/coupon/search-categories'
        },

        selectors: {
            modal: '#coupon-modal',
            modalTitle: '#coupon-modal-title',
            modalBody: '#coupon-modal-body',
            table: '#coupon-table'
        },

        modal: null,
        mode: 'create',
        couponId: null,

        init: function () {
            const modalElement = document.querySelector(this.selectors.modal);

            if (!modalElement) {
                return;
            }

            this.modal = bootstrap.Modal.getOrCreateInstance(modalElement);

            this.bindEvents();
        },

        bindEvents: function () {
            const self = this;

            // Mở form từ các nút Thêm / Sửa / Xem trong danh sách.
            $(document).on('coupon:open-form', function (event, payload, id) {
                let mode = 'create';
                let couponId = null;

                if (typeof payload === 'string') {
                    mode = payload;
                    couponId = id || null;
                } else if (payload && typeof payload === 'object') {
                    mode = payload.mode || 'create';
                    couponId = payload.id || null;
                }

                self.open(mode, couponId);
            });

            // Submit form.
            $(document).on('submit', '#coupon-form', function (event) {
                event.preventDefault();
                self.submit(this);
            });

            // Đổi loại giảm giá.
            $(document).on('change', '#coupon-discount-type', function () {
                self.updateDiscountFields();
            });

            // Chuẩn hóa mã Coupon.
            $(document).on('input', '#coupon-code', function () {
                this.value = this.value.toUpperCase().replace(/\s+/g, '');
            });

            // Khi modal đóng, dọn nội dung.
            $(this.selectors.modal).on('hidden.bs.modal', function () {
                $(self.selectors.modalBody).empty();
                self.mode = 'create';
                self.couponId = null;
            });
        },

        open: function (mode, id) {
            const self = this;

            mode = ['create', 'edit', 'detail'].includes(mode)
                ? mode
                : 'create';

            if (mode !== 'create' && (!id || Number(id) <= 0)) {
                this.notify('error', 'Coupon không hợp lệ.');
                return;
            }

            this.mode = mode;
            this.couponId = id || null;

            this.setModalTitle();

            $(this.selectors.modalBody).html(`
                <div class="d-flex justify-content-center align-items-center py-5">
                    <div class="spinner-border text-primary" role="status">
                        <span class="visually-hidden">Đang tải...</span>
                    </div>
                </div>
            `);

            this.modal.show();
            $.ajax({
                url: this.urls.form,
                type: 'GET',
                success: function (html) {
                    $(self.selectors.modalBody).html(html);

                    self.initializeForm();

                    if (self.mode !== 'create') {
                        self.loadCoupon(self.couponId);
                    }
                },
                error: function (xhr) {
                    self.showError(xhr, 'Không thể tải biểu mẫu Coupon.');
                }
            });
        },
        //    $.ajax({
        //        url: this.urls.form,
        //        type: 'GET',
        //        data: {
        //            id: this.couponId,
        //            mode: this.mode
        //        },
        //        success: function (html) {
        //            $(self.selectors.modalBody).html(html);

        //            self.initializeForm();

        //            if (self.mode !== 'create') {
        //                self.loadCoupon(self.couponId);
        //            }
        //        },
        //        error: function (xhr) {
        //            self.showError(xhr, 'Không thể tải biểu mẫu Coupon.');
        //        }
        //    });
        //},

        setModalTitle: function () {
            const titles = {
                create: 'Thêm Coupon',
                edit: 'Cập nhật Coupon',
                detail: 'Chi tiết Coupon'
            };

            $(this.selectors.modalTitle).text(titles[this.mode]);
        },

        initializeForm: function () {
            this.initializeSelect2();
            this.updateDiscountFields();

            if (this.mode === 'detail') {
                this.setReadonly(true);
            }
        },

        initializeSelect2: function () {
            const self = this;
            const modal = $(this.selectors.modal);

            const configs = [
                {
                    selector: '#coupon-products',
                    url: this.urls.searchProducts,
                    placeholder: 'Tìm kiếm sản phẩm'
                },
                {
                    selector: '#coupon-categories',
                    url: this.urls.searchCategories,
                    placeholder: 'Tìm kiếm danh mục'
                }
            ];

            configs.forEach(function (config) {
                const element = $(config.selector);

                if (!element.length || !$.fn.select2) {
                    return;
                }

                element.select2({
                    width: '100%',
                    multiple: true,
                    placeholder: config.placeholder,
                    allowClear: true,
                    dropdownParent: modal,
                    minimumInputLength: 0,
                    ajax: {
                        url: config.url,
                        dataType: 'json',
                        delay: 300,
                        data: function (params) {
                            return {
                                search: params.term || '',
                                page: params.page || 1
                            };
                        },
                        processResults: function (response) {
                            return {
                                results: response.results || [],
                                pagination: response.pagination || {
                                    more: false
                                }
                            };
                        },
                        cache: true
                    }
                });
            });
        },

        updateDiscountFields: function () {
            const type = Number($('#coupon-discount-type').val());

            const valueGroup = $('#discount-value-group');
            const maxDiscountGroup = $('#maximum-discount-group');
            const shippingGroup = $('#maximum-shipping-group');
            const valueInput = $('#coupon-discount-value');
            const hint = $('#discount-value-hint');

            valueGroup.show();
            maxDiscountGroup.hide();
            shippingGroup.hide();

            valueInput.prop('disabled', false);
            valueInput.prop('required', true);

            if (type === 1) {
                // Percentage.
                maxDiscountGroup.show();
                valueInput.attr({
                    min: 0.01,
                    max: 100,
                    step: 0.01
                });
                hint.text('Nhập phần trăm giảm giá, từ 0 đến 100%.');
            } else if (type === 2) {
                // Fixed amount.
                valueInput.attr({
                    min: 1,
                    max: '',
                    step: 1000
                });
                hint.text('Nhập số tiền giảm giá (VNĐ).');
            } else if (type === 3) {
                // Free shipping.
                valueGroup.hide();
                shippingGroup.show();
                valueInput.val(0);
                valueInput.prop('required', false);
                valueInput.prop('disabled', true);
                hint.text('');
            }
        },

        loadCoupon: function (id) {
            const self = this;

            $.ajax({
                url: `${this.urls.detail}/${id}`,
                type: 'GET',
                success: function (response) {
                    if (!response || response.succeeded !== true || !response.data) {
                        self.notify('error', self.getMessage(response, 'Không tìm thấy Coupon.'));
                        return;
                    }

                    self.fillForm(response.data);
                },
                error: function (xhr) {
                    self.showError(xhr, 'Không thể tải thông tin Coupon.');
                }
            });
        },

        fillForm: function (data) {
            const form = $('#coupon-form');

            if (!form.length) {
                return;
            }

            form.find('[name="Id"]').val(data.id);
            form.find('[name="Code"]').val(data.code || '');
            form.find('[name="Name"]').val(data.name || '');
            form.find('[name="Description"]').val(data.description || '');

            form.find('[name="DiscountType"]').val(data.discountType);
            form.find('[name="DiscountValue"]').val(data.discountValue ?? 0);
            form.find('[name="MaximumDiscountAmount"]').val(data.maximumDiscountAmount ?? '');
            form.find('[name="MinimumOrderAmount"]').val(data.minimumOrderAmount ?? '');
            form.find('[name="MaximumShippingDiscount"]').val(data.maximumShippingDiscount ?? '');

            form.find('[name="StartAt"]').val(this.toLocalDateTime(data.startAt));
            form.find('[name="EndAt"]').val(this.toLocalDateTime(data.endAt));

            form.find('[name="UsageLimit"]').val(data.usageLimit ?? '');
            form.find('[name="UsageLimitPerUser"]').val(data.usageLimitPerUser ?? '');
            form.find('[name="SortOrder"]').val(data.sortOrder ?? 0);

            form.find('[name="CanCombineWithPromotions"]').prop(
                'checked',
                data.canCombineWithPromotions === true
            );

            form.find('[name="IsFeatured"]').prop(
                'checked',
                data.isFeatured === true
            );

            form.find('[name="IsPublished"]').prop(
                'checked',
                data.isPublished === true
            );

            this.updateDiscountFields();

            this.loadSelectedOptions(
                '#coupon-products',
                this.urls.searchProducts,
                data.productIds || []
            );

            this.loadSelectedOptions(
                '#coupon-categories',
                this.urls.searchCategories,
                data.categoryIds || []
            );

            if (this.mode === 'detail') {
                this.setReadonly(true);
            }
        },

        loadSelectedOptions: function (selector, url, ids) {
            const element = $(selector);

            if (!element.length || !Array.isArray(ids) || ids.length === 0) {
                return;
            }

            $.ajax({
                url: url,
                type: 'GET',
                data: {
                    ids: ids
                },
                traditional: true,
                success: function (response) {
                    const results = response.results || [];

                    results.forEach(function (item) {
                        const option = new Option(
                            item.text,
                            item.id,
                            true,
                            true
                        );

                        element.append(option);
                    });

                    element.trigger('change');
                }
            });
        },

        toLocalDateTime: function (value) {
            if (!value) {
                return '';
            }

            const date = new Date(value);

            if (Number.isNaN(date.getTime())) {
                return '';
            }

            const pad = number => String(number).padStart(2, '0');

            return [
                date.getFullYear(),
                '-',
                pad(date.getMonth() + 1),
                '-',
                pad(date.getDate()),
                'T',
                pad(date.getHours()),
                ':',
                pad(date.getMinutes())
            ].join('');
        },

        setReadonly: function (readonly) {
            const form = $('#coupon-form');

            form.find('input, textarea, select').prop('disabled', readonly);

            form.find('.select2-container').toggle(!readonly);

            $('#coupon-form-actions').toggle(!readonly);
        },

        submit: function (formElement) {
            const self = this;
            const form = $(formElement);

            if (!form[0].checkValidity()) {
                form[0].reportValidity();
                return;
            }

            const formData = new FormData(formElement);

            // Checkbox không được gửi khi bỏ chọn.
            // Gửi false rõ ràng để tránh phụ thuộc vào giá trị mặc định.
            [
                'CanCombineWithPromotions',
                'IsFeatured',
                'IsPublished'
            ].forEach(function (name) {
                if (!form.find(`[name="${name}"]`).is(':checked')) {
                    formData.set(name, 'false');
                }
            });

            const isEdit = this.mode === 'edit';

            const url = isEdit
                ? this.urls.edit
                : this.urls.create;

            const token = $('input[name="__RequestVerificationToken"]').first().val();

            const button = $('#btn-save-coupon');
            const oldHtml = button.html();

            button.prop('disabled', true)
                .html('<span class="spinner-border spinner-border-sm me-1"></span> Đang lưu...');

            $.ajax({
                url: url,
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                headers: {
                    RequestVerificationToken: token
                },
                success: function (response) {
                    if (!response || response.succeeded !== true) {
                        self.showValidationErrors(response);
                        return;
                    }

                    self.modal.hide();

                    self.notify(
                        'success',
                        response.message || (isEdit
                            ? 'Cập nhật Coupon thành công.'
                            : 'Thêm Coupon thành công.')
                    );

                    $(self.selectors.table).DataTable().ajax.reload(null, false);
                },
                error: function (xhr) {
                    self.showError(xhr, 'Có lỗi xảy ra khi lưu Coupon.');
                },
                complete: function () {
                    button.prop('disabled', false).html(oldHtml);
                }
            });
        },

        showValidationErrors: function (response) {
            const errors = response?.errors;

            if (!errors) {
                this.notify(
                    'error',
                    this.getMessage(response, 'Dữ liệu không hợp lệ.')
                );
                return;
            }

            let messages = [];

            if (Array.isArray(errors)) {
                messages = errors
                    .map(error => error.message)
                    .filter(Boolean);
            } else {
                messages = Object.values(errors)
                    .flat()
                    .filter(Boolean);
            }

            this.notify(
                'error',
                messages.length
                    ? messages.join('\n')
                    : 'Dữ liệu không hợp lệ.'
            );
        },

        showError: function (xhr, fallback) {
            const response = xhr.responseJSON;

            if (response?.errors?.length) {
                this.showValidationErrors(response);
                return;
            }

            this.notify('error', this.getMessage(response, fallback));
        },

        getMessage: function (response, fallback) {
            if (response?.message) {
                return response.message;
            }

            if (response?.errors?.length) {
                return response.errors
                    .map(error => error.message)
                    .filter(Boolean)
                    .join('\n');
            }

            return fallback;
        },

        notify: function (type, message) {
            if (window.toastr && typeof toastr[type] === 'function') {
                toastr[type](message);
                return;
            }

            if (window.Swal) {
                Swal.fire({
                    icon: type === 'error' ? 'error' : 'success',
                    text: message
                });
                return;
            }

            window.alert(message);
        }
    };

    $(function () {
        CouponForm.init();
    });

    window.CouponForm = CouponForm;

})(jQuery, window, document);
