$(function () {
    'use strict';

    // =========================================================
    // ELEMENTS & CONFIGURATION
    // =========================================================

    const selectors = {
        table: '.datatables-category-list',
        form: '#form-create-category',
        offcanvas: '#offcanvasEcommerceCategoryList',
        offcanvasTitle: '#offcanvasEcommerceCategoryListLabel',
        name: '#Name',
        slug: '#Slug',
        description: '.comment-editor',
        seoToggle: '#toggleSeoSettings',
        seoContainer: '#seoSettingsContainer'
    };

    const $table = $(selectors.table);

    const form = document.querySelector(selectors.form);
    const offcanvasElement = document.querySelector(selectors.offcanvas);
    const commentEditor = document.querySelector(selectors.description);
    const seoToggle = document.querySelector(selectors.seoToggle);
    const seoContainer = document.querySelector(selectors.seoContainer);

    let commentQuill = null;
    let categoryTable = null;

    const statusMap = {
        true: {
            title: 'Hoạt động',
            className: 'bg-label-success'
        },
        false: {
            title: 'Tạm ngừng',
            className: 'bg-label-warning'
        }
    };

    // =========================================================
    // COMMON HELPERS
    // =========================================================

    function escapeHtml(value) {
        return String(value ?? '').replace(/[&<>"']/g, character => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        })[character]);
    }

    function normalizeBoolean(value) {
        return value === true ||
            value === 1 ||
            value === '1' ||
            String(value).toLowerCase() === 'true';
    }

    function showError(message) {
        Toast.error(message || 'Đã xảy ra lỗi. Vui lòng thử lại.');
    }

    function getOffcanvas() {
        if (!offcanvasElement || typeof bootstrap === 'undefined') {
            return null;
        }

        return bootstrap.Offcanvas.getOrCreateInstance(offcanvasElement);
    }

    function closeOffcanvas() {
        getOffcanvas()?.hide();
    }

    function setSubmitState(isSubmitting) {
        const submitButton = form?.querySelector('button[type="submit"]');

        if (submitButton) {
            submitButton.disabled = isSubmitting;
        }
    }

    function setSeoVisibility(isVisible) {
        if (seoToggle) {
            seoToggle.checked = isVisible;
        }

        if (seoContainer) {
            seoContainer.style.display = isVisible ? 'block' : 'none';
        }
    }

    function clearFormValidation() {
        if (form && typeof clearValidationErrors === 'function') {
            clearValidationErrors(form);
        }
    }

    // =========================================================
    // QUILL EDITOR
    // =========================================================

    if (commentEditor && typeof Quill !== 'undefined') {
        commentQuill = new Quill(commentEditor, {
            modules: {
                toolbar: '.comment-toolbar'
            },
            placeholder: 'Miêu tả...',
            theme: 'snow'
        });
    }

    function setDescription(value = '') {
        if (commentQuill) {
            commentQuill.root.innerHTML = value;
        }
    }

    // =========================================================
    // CATEGORY DATATABLE
    // =========================================================

    function getCategoryInitials(name) {
        return String(name ?? '')
            .trim()
            .split(/\s+/)
            .filter(Boolean)
            .map(word => word.charAt(0))
            .join('')
            .toUpperCase();
    }

    function renderCategory(data, type, row) {
        if (type !== 'display') {
            return row.name ?? '';
        }

        const name = escapeHtml(row.name);
        const description = escapeHtml(row.description);
        const initials = escapeHtml(getCategoryInitials(row.name));

        return `
            <div class="d-flex align-items-center">

                <div class="avatar-wrapper me-3 rounded-2 bg-label-secondary">
                    <div class="avatar">
                        <span class="avatar-initial rounded-2 bg-label-primary">
                            ${initials}
                        </span>
                    </div>
                </div>

                <div class="d-flex flex-column justify-content-center">

                    <span class="text-heading text-wrap fw-medium">
                        ${name}
                    </span>

                    ${description ? `
                        <span class="text-truncate mb-0 d-none d-sm-block">
                            <small>${description}</small>
                        </span>` : ''}

                </div>

            </div>
        `;
    }

    function renderStatus(data, type, row) {
        const isActive = normalizeBoolean(row.isActive);
        const status = statusMap[isActive];

        if (type !== 'display') {
            return isActive ? 1 : 0;
        }

        return status
            ? `<span class="badge ${status.className}">${status.title}</span>`
            : '';
    }

    function renderActions(data, type, row) {
        if (type !== 'display') {
            return '';
        }

        const id = Number(row.id);

        return `
            <div class="d-flex align-items-sm-center justify-content-sm-center">

                <button
                    type="button"
                    class="btn btn-icon btn-text-secondary rounded-pill waves-effect waves-light btn-edit-category"
                    data-id="${id}"
                    aria-label="Chỉnh sửa danh mục">
                    <i class="ti ti-edit"></i>
                </button>

                <button
                    type="button"
                    class="btn btn-icon btn-text-secondary rounded-pill waves-effect waves-light btn-delete-category"
                    data-id="${id}"
                    aria-label="Xóa danh mục">
                    <i class="ti ti-trash"></i>
                </button>

            </div>
        `;
    }

    function initializeCategoryTable() {
        if (!$table.length) {
            return;
        }

        $.fn.dataTable.ext.pager.numbers_length = 7;

        categoryTable = $table.DataTable({

            processing: true,
            serverSide: true,
            paging: true,
            pagingType: 'simple_numbers',

            ajax: {
                url: '/admin/product/get-categories',
                type: 'POST',
                contentType: 'application/json',

                data: function (request) {
                    const columnMap = {
                        0: 'id',
                        1: 'Tên',
                        2: 'slug',
                        3: 'Trạng thái',
                        4: 'SL Sản phẩm'
                    };

                    const order = request.order?.[0];

                    return JSON.stringify({
                        draw: request.draw,
                        start: request.start,
                        length: request.length,

                        search: request.search?.value || '',
                        sortColumn: order ? columnMap[order.column] || 'id' : 'id',
                        sortDirection: order?.dir || 'asc'
                    });
                },

                dataSrc: 'data'
            },

            columns: [
                { data: 'id' },
                { data: 'name' },
                { data: 'slug' },
                { data: 'isActive' },
                { data: 'productCount' },
                { data: null }
            ],

            columnDefs: [

                // Responsive control
                {
                    targets: 0,
                    className: 'control',
                    searchable: false,
                    orderable: false,
                    responsivePriority: 0,
                    render: () => ''
                },

                // Category
                {
                    targets: 1,
                    responsivePriority: 1,
                    render: renderCategory
                },

                // Slug
                {
                    targets: 2,
                    render: function (data, type) {
                        return type === 'display'
                            ? `<span class="text-muted">${escapeHtml(data)}</span>`
                            : (data ?? '');
                    }
                },

                // Status
                {
                    targets: 3,
                    render: renderStatus
                },

                // Product count
                {
                    targets: 4,
                    responsivePriority: 3,

                    render: function (data, type) {
                        const count = Number(data) || 0;

                        return type === 'display'
                            ? `<div class="text-sm-end">${count}</div>`
                            : count;
                    }
                },

                // Actions
                {
                    targets: 5,
                    title: 'Thao tác',
                    searchable: false,
                    orderable: false,
                    responsivePriority: 2,
                    render: renderActions
                }
            ],

            dom:
                '<"card-header d-flex flex-wrap py-0 flex-column flex-sm-row pt-2"' +
                '<f>' +
                '<"d-flex justify-content-center justify-content-md-end align-items-baseline ms-md-auto"' +
                '<"dt-action-buttons d-flex justify-content-center flex-md-row align-items-baseline"lB>' +
                '>' +
                '>' +
                't' +
                '<"row m-0"' +
                '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center justify-content-md-start"i>' +
                '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center"p>' +
                '>',

            lengthMenu: [5, 10, 20, 50, 70, 100],

            language: {
                info: 'Hiển thị _START_ đến _END_ trong _TOTAL_ mục',
                infoFiltered: '(đã lọc từ _MAX_ mục)',
                infoEmpty: 'Không có dữ liệu',
                zeroRecords: 'Không tìm thấy dữ liệu',
                sLengthMenu: '_MENU_',
                search: '',
                searchPlaceholder: 'Tìm kiếm...',

                paginate: {
                    next: '<i class="ti ti-chevron-right ti-sm"></i>',
                    previous: '<i class="ti ti-chevron-left ti-sm"></i>'
                }
            },

            buttons: [
                {
                    text:
                        '<i class="ti ti-plus ti-xs me-0 me-sm-2"></i>' +
                        '<span class="d-none d-sm-inline-block">Thêm danh mục</span>',

                    className: 'add-new btn btn-primary ms-2 waves-effect waves-light',

                    attr: {
                        'data-bs-toggle': 'offcanvas',
                        'data-bs-target': selectors.offcanvas
                    }
                }
            ],

            responsive: {
                details: {
                    display:
                        $.fn.dataTable.Responsive.display.modal({
                            header: function (row) {
                                var data = row.data();
                                return 'Chi tiết danh mục: ' + data.name;
                            }
                        }),

                    type: 'column',

                    renderer: function (api, rowIdx, columns) {

                        var data = $.map(columns, function (col, index) {

                            // Bỏ qua cột responsive control
                            if (index === 0) {
                                return '';
                            }

                            return col.title !== ''
                                ? '<tr>' +
                                '<td>' +
                                col.title +
                                ':' +
                                '</td>' +
                                '<td>' +
                                col.data +
                                '</td>' +
                                '</tr>'
                                : '';

                        }).join('');

                        return data
                            ? $('<table class="table"><tbody /></table>')
                                .append(data)
                            : false;
                    }
                }
            }
        });

        // Remove small sizing from DataTables controls.
        $table.on('draw.dt', function () {
            $('.dt-search .form-control').removeClass('form-control-sm');
            $('.dt-length .form-select').removeClass('form-select-sm');
        });

        $('.dt-search .form-control').removeClass('form-control-sm');
        $('.dt-length .form-select').removeClass('form-select-sm');
    }

    function reloadCategoryTable() {
        categoryTable?.ajax.reload(null, false);
    }

    // =========================================================
    // CATEGORY FORM
    // =========================================================

    function resetCategoryForm() {
        if (!form) {
            return;
        }

        form.reset();

        // ID
        $('#Id').val(0);

        // Default status
        $('#IsActive').val('true').trigger('change');

        // Quill
        setDescription('');

        // SEO
        setSeoVisibility(false);

        // Validation
        clearFormValidation();

        // Button
        $('.data-submit').text('Xác nhận');

        // Title
        $(selectors.offcanvasTitle).text('Thêm mới');
    }

    function prepareCreateCategory() {
        resetCategoryForm();
    }

    function prepareEditCategory(category) {
        if (!category || !form) {
            return;
        }

        $('#Id').val(category.id ?? 0);
        $('#Name').val(category.name ?? '');
        $('#Slug').val(category.slug ?? '');
        $('#DisplayOrder').val(category.displayOrder ?? 0);

        // SEO fields
        $('#SeoTitle').val(category.seoTitle ?? '');
        $('#SeoDescription').val(category.seoDescription ?? '');
        $('#SeoKeywords').val(category.seoKeywords ?? '');
        $('#CanonicalUrl').val(category.canonicalUrl ?? '');

        $('#NoIndex').prop('checked', normalizeBoolean(category.noIndex)
        );

        // Status
        $('#IsActive')
            .val(normalizeBoolean(category.isActive) ? 'true' : 'false')
            .trigger('change');

        // Description
        setDescription(category.description ?? '');

        // SEO visibility
        const hasSeoData = Boolean(
            category.seoTitle ||
            category.seoDescription ||
            category.seoKeywords ||
            category.canonicalUrl ||
            normalizeBoolean(category.noIndex)
        );

        setSeoVisibility(hasSeoData);

        // Validation
        clearFormValidation();

        // Button
        $('.data-submit').text('Cập nhật');

        // Title
        $(selectors.offcanvasTitle).text('Chỉnh sửa danh mục');
    }

    // =========================================================
    // GENERATE SLUG
    // =========================================================

    async function generateCategorySlug(event) {
        event.preventDefault();

        const name = $(selectors.name).val()?.trim();

        if (!name) {
            Toast.warning('Vui lòng nhập tên danh mục trước.');
            $(selectors.name).trigger('focus');
            return;
        }

        const button = event.currentTarget;
        const originalHtml = button.innerHTML;

        try {
            button.disabled = true;
            button.innerHTML = 'Đang tạo...';

            const response = await fetch(
                `/admin/product/generate-slug-category?name=${encodeURIComponent(name)}`
            );

            const result = await response.json();

            if (!response.ok || !result.success) {
                showError(result.message || 'Không thể tạo slug.');
                return;
            }

            $(selectors.slug).val(result.slug ?? '');

            clearFormValidation();

        } catch (error) {
            console.error(error);
            showError('Không thể tạo slug.');

        } finally {
            button.disabled = false;
            button.innerHTML = originalHtml;
        }
    }

    // =========================================================
    // SAVE CATEGORY
    // =========================================================

    async function saveCategory() {
        if (!form) {
            return;
        }

        const formData = new FormData(form);

        // Quill description
        if (commentQuill) {
            formData.set(
                'Description',
                commentQuill.root.innerHTML
            );
        }

        setSubmitState(true);

        try {
            const response = await $.ajax({
                url: '/admin/product/edit-product-category',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false
            });

            if (!response?.success) {
                showError(response?.message);
                return;
            }

            // Success
            Toast.success(
                response.message || 'Lưu danh mục thành công.'
            );

            closeOffcanvas();

            resetCategoryForm();

            reloadCategoryTable();

        } catch (xhr) {
            if (typeof handleValidationErrors === 'function') {
                handleValidationErrors(xhr, form);
            } else {
                showError(xhr?.responseJSON?.message);
            }

        } finally {
            setSubmitState(false);
        }
    }

    // =========================================================
    // EDIT CATEGORY
    // =========================================================

    async function editCategory(id) {
        try {
            const response = await fetch(
                `/admin/product/get-category/${encodeURIComponent(id)}`
            );

            const result = await response.json();

            if (!response.ok || !result?.data) {
                showError(
                    result?.message || 'Không thể tải thông tin danh mục.'
                );
                return;
            }

            prepareEditCategory(result.data);

            getOffcanvas()?.show();

        } catch (error) {
            console.error(error);
            showError('Không thể tải thông tin danh mục.');
        }
    }

    // =========================================================
    // DELETE CATEGORY
    // =========================================================

    async function deleteCategory(id) {
        const confirmation = await Swal.fire({
            title: 'Xóa danh mục?',
            text: 'Bạn có chắc muốn xóa danh mục này?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Xóa',
            cancelButtonText: 'Hủy'
        });

        if (!confirmation.isConfirmed) {
            return;
        }

        const token = form?.querySelector(
            'input[name="__RequestVerificationToken"]'
        )?.value;

        try {
            const response = await fetch(
                '/admin/product/delete-category',
                {
                    method: 'POST',

                    headers: {
                        'Content-Type': 'application/json',

                        ...(token
                            ? { 'RequestVerificationToken': token }
                            : {})
                    },

                    body: JSON.stringify({
                        id: Number(id)
                    })
                }
            );

            const result = await response.json();

            if (!response.ok || result?.success === false) {
                showError(
                    result?.detail ||
                    result?.message ||
                    'Không thể xóa danh mục.'
                );
                return;
            }

            Toast.success(
                result?.message || 'Xóa danh mục thành công.'
            );

            reloadCategoryTable();

        } catch (error) {
            console.error(error);
            showError('Có lỗi xảy ra khi xóa danh mục.');
        }
    }

    // =========================================================
    // EVENT HANDLERS
    // =========================================================

    // Initialize DataTable
    initializeCategoryTable();

    // Generate slug
    document.querySelector('#btn-generate-slug')
        ?.addEventListener('click', generateCategorySlug);

    // SEO visibility
    seoToggle?.addEventListener('change', function () {
        setSeoVisibility(this.checked);
    });

    // Submit form
    $(document).on('submit', selectors.form, function (event) {
        event.preventDefault();
        saveCategory();
    });

    // Reset description
    document.querySelector('#btn-reset-category')
        ?.addEventListener('click', function () {
            clearFormValidation();
            setDescription('');
        });

    // Create category
    $(document).on('click', '.add-new', function () {
        prepareCreateCategory();
    });

    // Edit category
    $(document).on('click', '.btn-edit-category', function () {
        const id = $(this).data('id');
        editCategory(id);
    });

    // Delete category
    $(document).on('click', '.btn-delete-category', function () {
        const id = $(this).data('id');
        deleteCategory(id);
    });

});