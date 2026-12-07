'use strict';

$(function () {
    const tableSelector = '#promotion-table';
    const token = $('#promotion-antiforgery-form input[name="__RequestVerificationToken"]').val();

    const tableElement = $(tableSelector);

    if (!tableElement.length) return;

    const urls = {
        list: '/admin/promotion/get-promotions',
        togglePublish: '/admin/promotion/toggle-publish',
        delete: '/admin/promotion/delete'
    };

    $.fn.dataTable.ext.pager.numbers_length = 5;

    const table = tableElement.DataTable({
        processing: true,
        serverSide: true,
        paging: true,
        pagingType: 'simple_numbers',
        searching: true,
        ordering: true,
        autoWidth: false,

        pageLength: 10,
        lengthMenu: [5, 10, 20, 50, 70, 100],

        select: {
            style: 'multi'
        },

        ajax: {
            url: urls.list,
            type: 'POST',
            contentType: 'application/json',
            headers: {
                RequestVerificationToken: token
            },

            data: function (d) {
                return JSON.stringify({
                    draw: d.draw,
                    start: d.start,
                    length: d.length,

                    search: d.search ? d.search.value : null,

                    sortColumn: getSortColumn(d),
                    sortDirection: getSortDirection(d),

                    status: $('#filter-status').val()
                        ? parseInt($('#filter-status').val(), 10)
                        : null,

                    promotionType: $('#filter-promotion-type').val()
                        ? parseInt($('#filter-promotion-type').val(), 10)
                        : null,

                    promotionScope: $('#filter-promotion-scope').val()
                        ? parseInt($('#filter-promotion-scope').val(), 10)
                        : null,

                    isPublished: parseNullableBoolean(
                        $('#filter-published').val()
                    )
                });
            },

            error: function (xhr) {
                console.error('Promotion DataTable error:', xhr);
                showError('Không thể tải danh sách Promotion.');
            }
        },

        columns: [
            { data: 'id' },
            { data: 'id' },
            { data: 'name' },
            { data: 'promotionType' },
            { data: 'promotionScope' },
            { data: 'discountValue' },
            { data: 'startAt' },
            { data: 'usedCount' },
            { data: 'status' },
            { data: 'isPublished' },
            { data: null }
        ],

        columnDefs: [
            // Responsive control
            {
                className: 'control',
                searchable: false,
                orderable: false,
                responsivePriority: 2,
                targets: 0,

                render: function () {
                    return '';
                }
            },

            // Checkbox
            {
                targets: 1,
                orderable: false,
                searchable: false,
                checkboxes: true,
                responsivePriority: 3,

                render: function () {
                    return '<input type="checkbox" class="dt-checkboxes form-check-input">';
                },

                checkboxes: {
                    selectAllRender:
                        '<input type="checkbox" id="select-all-promotions" class="form-check-input">'
                }
            },

            // Promotion Name
            {
                targets: 2,
                responsivePriority: 1,

                render: function (data) {
                    return `
                        <div class="d-flex flex-column">
                            <span class="fw-semibold">
                                ${escapeHtml(data)}
                            </span>
                        </div>`;
                }
            },

            // Promotion Type
            {
                targets: 3,

                render: function (data) {
                    return renderPromotionType(data);
                }
            },

            // Promotion Scope
            {
                targets: 4,

                render: function (data) {
                    return renderPromotionScope(data);
                }
            },

            // Promotion Value
            {
                targets: 5,
                responsivePriority: 4,

                render: function (data, type, row) {
                    return renderPromotionValue(row);
                }
            },

            // Validity
            {
                targets: 6,
                responsivePriority: 5,

                render: function (data, type, row) {
                    return `
                        <div class="text-nowrap">
                            <div>${formatDate(row.startAt)}</div>
                            <small class="text-muted">
                                đến ${formatDate(row.endAt)}
                            </small>
                        </div>`;
                }
            },

            // Usage
            {
                targets: 7,
                responsivePriority: 5,

                render: function (data, type, row) {
                    const limit = row.usageLimit == null
                        ? '∞'
                        : formatNumber(row.usageLimit);

                    return `
                        <span class="text-nowrap">
                            ${formatNumber(row.usedCount)} / ${limit}
                        </span>`;
                }
            },

            // Status
            {
                targets: 8,

                render: function (data) {
                    return renderStatus(data);
                }
            },

            // Publish
            {
                targets: 9,
                orderable: false,
                searchable: false,

                render: function (data, type, row) {
                    const checked = row.isPublished ? 'checked' : '';

                    return `
                        <label class="switch switch-sm">
                            <input type="checkbox"
                                   class="switch-input js-toggle-publish"
                                   data-id="${row.id}"
                                   ${checked}>
                            <span class="switch-toggle-slider">
                                <span class="switch-on"></span>
                                <span class="switch-off"></span>
                            </span>
                        </label>`;
                }
            },

            // Actions
            {
                targets: 10,
                title: 'Thao tác',
                searchable: false,
                orderable: false,
                responsivePriority: 4,

                render: function (data, type, row) {
                    return `
                        <div class="d-inline-block text-nowrap">

                            <button type="button"
                                    class="btn btn-sm btn-icon btn-text-secondary rounded-pill waves-effect waves-light js-edit-promotion"
                                    data-id="${row.id}">
                                <i class="ti ti-edit ti-md"></i>
                            </button>

                            <button type="button"
                                    class="btn btn-sm btn-icon btn-text-secondary rounded-pill dropdown-toggle hide-arrow"
                                    data-bs-toggle="dropdown">
                                <i class="ti ti-dots-vertical ti-md"></i>
                            </button>

                            <div class="dropdown-menu dropdown-menu-end m-0">

                                <a href="javascript:void(0);"
                                   class="dropdown-item text-danger js-delete-promotion"
                                   data-id="${row.id}"
                                   data-name="${encodeURIComponent(row.name || '')}">
                                    Xóa
                                </a>

                            </div>
                        </div>`;
                }
            }
        ],

        order: [[2, 'asc']],

        dom:
            '<"card-header d-flex flex-wrap py-0 flex-column flex-sm-row pt-2"' +
            '<f>' +
            '<"d-flex justify-content-center justify-content-md-end align-items-baseline ms-md-auto"' +
            '<"dt-action-buttons d-flex justify-content-center flex-md-row align-items-baseline"' +
            '<"mx-2"l>' +
            '<"mx-2"B>' +
            '>' +
            '>' +
            '>' +
            't' +
            '<"row m-0"' +
            '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center justify-content-md-start"i>' +
            '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center"p>' +
            '>',

        language: {
            processing: 'Đang tải...',
            emptyTable: 'Chưa có chương trình khuyến mãi nào',
            zeroRecords: 'Không tìm thấy chương trình phù hợp',

            info: 'Hiển thị _START_ đến _END_ trong _TOTAL_ mục',
            infoFiltered: '(đã lọc từ _MAX_ mục)',
            infoEmpty: 'Không có dữ liệu',

            lengthMenu: '_MENU_',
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
                    '<span class="d-none d-sm-inline-block">Thêm Promotion</span>',

                className: 'add-new btn btn-primary waves-effect waves-light',

                action: function () {
                    $(document).trigger('promotion:create');
                }
            },

            {
                extend: 'print',
                text: '<i class="ti ti-printer"></i> Print',
                className: 'btn btn-label-secondary',

                exportOptions: {
                    columns: [2, 3, 4, 5, 6, 7, 8],
                    rows: function (idx, data, node) {
                        const checkbox = $(node).find('.dt-checkboxes');

                        return checkbox.prop('checked');
                    }
                }
            }
        ],

        responsive: {
            details: {
                display: $.fn.dataTable.Responsive.display.modal({
                    header: function (row) {
                        const data = row.data();

                        return 'Chi tiết Promotion ' + data.name;
                    }
                }),

                type: 'column',

                renderer: function (api, rowIdx, columns) {
                    const data = $.map(columns, function (col, index) {
                        if (index < 2) {
                            return '';
                        }

                        return col.title !== ''
                            ? '<tr>' +
                            '<td>' + col.title + ':</td>' +
                            '<td>' + col.data + '</td>' +
                            '</tr>'
                            : '';
                    }).join('');

                    return data
                        ? $('<table class="table"><tbody /></table>').append(data)
                        : false;
                }
            }
        },

        headerCallback: function (thead) {
            const $header = $(thead).find('th').eq(1);

            if (!$header.find('#select-all-promotions').length) {
                $header.html(
                    '<input type="checkbox" ' +
                    'id="select-all-promotions" ' +
                    'class="form-check-input">'
                );
            }
        },

        drawCallback: function () {
            updateSelectAllState();
        },

        initComplete: function () {
            setTimeout(() => {
                $('.dt-search .form-control')
                    .removeClass('form-control-sm');

                $('.dt-length .form-select')
                    .removeClass('form-select-sm');
            }, 300);
        }
    });

    // =========================
    // Filter
    // =========================

    const filterSelectors = [
        '#filter-status',
        '#filter-promotion-type',
        '#filter-promotion-scope',
        '#filter-published'
    ];

    const filterMediaQuery = window.matchMedia('(max-width: 991.98px)');

    function updateFilterCount() {
        const count = filterSelectors.filter(selector => {
            return $(selector).val() !== '';
        }).length;

        const badge = $('#promotion-filter-count');

        badge.text(count);
        badge.toggleClass('d-none', count === 0);
    }

    // Desktop: tự động lọc khi thay đổi.
    // Mobile: đợi người dùng nhấn Áp dụng.
    $(document).on('change', filterSelectors.join(', '), function () {
        updateFilterCount();

        if (!filterMediaQuery.matches) {
            table.ajax.reload();
        }
    });

    // Mobile: áp dụng bộ lọc
    $('#btn-apply-filter-mobile').on('click', function () {
        table.ajax.reload();
        closePromotionFilter();
    });

    // Reset bộ lọc
    $('#btn-reset-filter').on('click', function () {
        $(filterSelectors.join(', ')).val('');

        updateFilterCount();
        table.ajax.reload();

        closePromotionFilter();
    });

    $('#btn-close-promotion-filter').on('click', function () {
        closePromotionFilter();
    });

    updateFilterCount();

    function closePromotionFilter() {
        if (!filterMediaQuery.matches) return;

        const panel = document.getElementById('promotionFilterPanel');

        if (!panel || typeof bootstrap === 'undefined' || !bootstrap.Offcanvas) {
            return;
        }

        const instance = bootstrap.Offcanvas.getInstance(panel);

        if (instance) {
            instance.hide();
        }
    }

    // =========================
    // Checkbox
    // =========================

    function updateSelectAllState() {
        const $checkboxes = $(
            '#promotion-table tbody .dt-checkboxes'
        );

        const total = $checkboxes.length;
        const checked = $checkboxes.filter(':checked').length;

        const selectAll = document.getElementById(
            'select-all-promotions'
        );

        if (!selectAll) return;

        if (total === 0) {
            selectAll.checked = false;
            selectAll.indeterminate = false;
        }
        else if (checked === total) {
            selectAll.checked = true;
            selectAll.indeterminate = false;
        }
        else if (checked > 0) {
            selectAll.checked = false;
            selectAll.indeterminate = true;
        }
        else {
            selectAll.checked = false;
            selectAll.indeterminate = false;
        }
    }

    $(document).on(
        'change',
        '#select-all-promotions',
        function () {
            const checked = this.checked;

            $('#promotion-table tbody .dt-checkboxes')
                .prop('checked', checked);

            this.indeterminate = false;
        }
    );

    $('#promotion-table tbody').on(
        'change',
        '.dt-checkboxes',
        function () {
            updateSelectAllState();
        }
    );

    // =========================
    // Toggle Publish
    // =========================

    $(document).on('change', '.js-toggle-publish', async function () {
        const checkbox = $(this);
        const id = checkbox.data('id');
        const newValue = checkbox.is(':checked');

        checkbox.prop('disabled', true);

        try {
            const result = await $.ajax({
                url: urls.togglePublish,
                type: 'POST',

                data: {
                    id: id,
                    __RequestVerificationToken: token
                }
            });

            if (!result.succeeded) {
                checkbox.prop('checked', !newValue);
                showError(getErrorMessage(result));
                return;
            }

            showSuccess(
                result.message || 'Cập nhật trạng thái thành công.'
            );

            table.ajax.reload(null, false);

        } catch (error) {
            checkbox.prop('checked', !newValue);
            showError('Không thể cập nhật trạng thái Promotion.');

        } finally {
            checkbox.prop('disabled', false);
        }
    });

    // =========================
    // Delete
    // =========================

    $(document).on('click', '.js-delete-promotion', async function () {
        const button = $(this);
        const id = button.data('id');

        const name = decodeURIComponent(
            button.attr('data-name') || ''
        );

        const confirmed = await confirmDelete(
            `Bạn có chắc chắn muốn xóa chương trình "${name}" không?`
        );

        if (!confirmed) return;

        try {
            const result = await $.ajax({
                url: urls.delete,
                type: 'POST',

                data: {
                    id: id,
                    __RequestVerificationToken: token
                }
            });

            if (!result.succeeded) {
                showError(getErrorMessage(result));
                return;
            }

            showSuccess(result.message || 'Đã xóa Promotion.');

            table.ajax.reload(null, false);

        } catch (error) {
            showError('Không thể xóa Promotion.');
        }
    });

    // =========================
    // Edit
    // =========================

    $(document).on('click', '.js-edit-promotion', function () {
        const id = $(this).data('id');

        $(document).trigger('promotion:edit', [id]);
    });

    // =========================
    // Helpers
    // =========================

    function getSortColumn(data) {
        if (!data.order || !data.order.length) {
            return 'sortOrder';
        }

        const index = data.order[0].column;
        const column = data.columns[index];

        const map = {
            name: 'name',
            promotionType: 'promotionType',
            promotionScope: 'promotionScope',
            discountValue: 'discountValue',
            startAt: 'startAt',
            usedCount: 'usedCount'
        };

        return map[column.data] || 'sortOrder';
    }

    function getSortDirection(data) {
        if (!data.order || !data.order.length) {
            return 'asc';
        }

        return data.order[0].dir === 'desc' ? 'desc' : 'asc';
    }

    function parseNullableBoolean(value) {
        if (value === 'true') return true;
        if (value === 'false') return false;

        return null;
    }

    function getEnumKind(selector, value) {
        const option = $(selector).find('option').filter(function () {
            return String($(this).val()) === String(value);
        }).first();

        return option.attr('data-kind') || String(value ?? '');
    }

    function renderPromotionType(value) {
        const kind = getEnumKind('#filter-promotion-type', value);

        const types = {
            Percentage: ['Phần trăm', 'success'],
            FixedAmount: ['Số tiền cố định', 'info'],
            FreeShipping: ['Miễn phí vận chuyển', 'primary'],
            BuyXGetY: ['Mua X tặng Y', 'warning']
        };

        const type = types[kind] || ['Không xác định', 'secondary'];

        return `
            <span class="badge bg-label-${type[1]}">
                ${type[0]}
            </span>`;
    }

    function renderPromotionScope(value) {
        const kind = getEnumKind('#filter-promotion-scope', value);

        const scopes = {
            Order: 'Toàn đơn hàng',
            AllProducts: 'Tất cả sản phẩm',
            Products: 'Sản phẩm được chọn',
            Categories: 'Danh mục được chọn'
        };

        return `
            <span class="text-nowrap">
                ${escapeHtml(scopes[kind] || kind || '—')}
            </span>`;
    }

    function renderPromotionValue(row) {
        const kind = getEnumKind(
            '#filter-promotion-type',
            row.promotionType
        );

        switch (kind) {
            case 'Percentage': {
                const value = `${formatNumber(row.discountValue)}%`;

                if (row.maximumDiscountAmount != null) {
                    return `
                        <div class="d-flex flex-column text-nowrap">
                            <span class="fw-medium">${value}</span>
                            <small class="text-muted">
                                Tối đa ${formatCurrency(row.maximumDiscountAmount)}
                            </small>
                        </div>`;
                }

                return value;
            }

            case 'FixedAmount':
                return formatCurrency(row.discountValue);

            case 'FreeShipping':
                if (row.maximumShippingDiscount != null) {
                    return `
                        <div class="d-flex flex-column text-nowrap">
                            <span>Miễn phí vận chuyển</span>
                            <small class="text-muted">
                                Tối đa ${formatCurrency(row.maximumShippingDiscount)}
                            </small>
                        </div>`;
                }

                return 'Miễn phí vận chuyển';

            case 'BuyXGetY':
                return `
                    <span class="text-nowrap">
                        Mua ${formatNumber(row.buyQuantity)}
                        tặng ${formatNumber(row.getQuantity)}
                    </span>`;

            default:
                return '—';
        }
    }

    function renderStatus(value) {
        const statuses = {
            1: ['Chưa xuất bản', 'secondary'],
            2: ['Sắp diễn ra', 'info'],
            3: ['Đang hoạt động', 'success'],
            4: ['Hết hạn', 'danger'],
            5: ['Hết lượt', 'warning']
        };

        const status = statuses[Number(value)]
            || ['Không xác định', 'secondary'];

        return `
            <span class="badge bg-label-${status[1]}">
                ${status[0]}
            </span>`;
    }

    function formatDate(value) {
        if (!value) return '—';

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) return '—';

        return new Intl.DateTimeFormat('vi-VN', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric'
        }).format(date);
    }

    function formatNumber(value) {
        return new Intl.NumberFormat('vi-VN')
            .format(value ?? 0);
    }

    function formatCurrency(value) {
        return new Intl.NumberFormat('vi-VN', {
            style: 'currency',
            currency: 'VND',
            maximumFractionDigits: 0
        }).format(value ?? 0);
    }

    function escapeHtml(value) {
        return $('<div>').text(value ?? '').html();
    }

    function getErrorMessage(result) {
        return result.errors?.map(x => x.message).filter(Boolean).join('<br>')
            || result.message
            || 'Có lỗi xảy ra.';
    }

    function showSuccess(message) {
        if (typeof toastr !== 'undefined') {
            toastr.success(message);
        } else {
            console.log(message);
        }
    }

    function showError(message) {
        if (typeof toastr !== 'undefined') {
            toastr.error(message);
        } else {
            console.error(message);
        }
    }

    async function confirmDelete(message) {
        if (typeof Swal === 'undefined') {
            return window.confirm(message);
        }

        const result = await Swal.fire({
            title: 'Xác nhận xóa?',
            text: message,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Xóa',
            cancelButtonText: 'Hủy',

            customClass: {
                confirmButton: 'btn btn-danger me-2',
                cancelButton: 'btn btn-label-secondary'
            },

            buttonsStyling: false
        });

        return result.isConfirmed;
    }
});