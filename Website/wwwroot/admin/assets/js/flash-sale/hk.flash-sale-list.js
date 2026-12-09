
$(function () {
    'use strict';

    /* =========================================================
   FLASH SALE - STICKY HEADER SYNC
========================================================= */

    const $stickyToolbar = $('.flash-sale-sticky-toolbar');
    const $stickyColumns = $('.flash-sale-sticky-columns');
    const $columnGrid = $stickyColumns.find('.flash-sale-column-grid');
    const $tableScroll = $('.flash-sale-table-scroll');

    function updateFlashSaleStickyTop() {
        const isMobile = window.matchMedia('(max-width: 767.98px)').matches;

        const baseTop = isMobile ? 0 : 64;

        const toolbarHeight = $stickyToolbar.length &&
            $stickyToolbar.is(':visible')
            ? $stickyToolbar.outerHeight()
            : 0;

        document.documentElement.style.setProperty(
            '--flash-sale-sticky-top',
            `${baseTop + toolbarHeight}px`
        );
    }

    function syncFlashSaleHeaderScroll() {
        if (!$tableScroll.length || !$columnGrid.length) return;

        const scrollLeft = $tableScroll.scrollLeft();

        $columnGrid.css(
            'transform',
            `translateX(-${scrollLeft}px)`
        );
    }

    $tableScroll.on('scroll', syncFlashSaleHeaderScroll);

    $(window).on('resize', function () {
        updateFlashSaleStickyTop();
        syncFlashSaleHeaderScroll();
    });

    updateFlashSaleStickyTop();
    syncFlashSaleHeaderScroll();

    if ($stickyToolbar.length && window.ResizeObserver) {
        const toolbarObserver = new ResizeObserver(function () {
            updateFlashSaleStickyTop();
        });

        toolbarObserver.observe($stickyToolbar[0]);
    }

    const urls = {
        getFlashSales: '/admin/flash-sale/get-flash-sales',
        detail: '/admin/flash-sale/detail/',
        delete: '/admin/flash-sale/delete',
        form: '/admin/flash-sale/form'
    };

    const $table = $('#flashSaleTable');
    const $filterStatus = $('#filterStatus');
    const $filterHasProducts = $('#filterHasProducts');
    const $filterCount = $('#flash-sale-filter-count');

    const token = $('#flash-sale-antiforgery-form')
        .find('input[name="__RequestVerificationToken"]')
        .val();

    let dataTable = null;

    // =================================
    // Helpers
    // =================================

    function escapeHtml(value) {
        return $('<div>').text(value ?? '').html();
    }

    function formatDate(value) {
        if (!value) return '-';

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) return '-';

        return date.toLocaleString('vi-VN', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }

    function formatNumber(value) {
        return Number(value || 0).toLocaleString('vi-VN');
    }
    function getPublishedBadge(isPublished) {
        return isPublished
            ? '<span class="badge bg-label-success">Đã công bố</span>'
            : '<span class="badge bg-label-secondary">Chưa công bố</span>';
    }
    function getStatusBadge(status) {
        console.log(status);
        const statuses = {
            //Unpublished: {
            //    text: 'Chưa công bố',
            //    className: 'bg-label-secondary'
            //},
            Upcoming: {
                text: 'Sắp diễn ra',
                className: 'bg-label-info'
            },
            Ongoing: {
                text: 'Đang diễn ra',
                className: 'bg-label-success'
            },
            Ended: {
                text: 'Đã kết thúc',
                className: 'bg-label-dark'
            }
        };

        const item = statuses[status] || {
            text: status || 'Không xác định',
            className: 'bg-label-secondary'
        };

        return `
            <span class="badge ${item.className}">
                ${escapeHtml(item.text)}
            </span>
        `;
    }

    function getFilterData() {
        console.log($filterStatus.val());
        console.log($filterHasProducts.val());
        return {
            status: $filterStatus.val() || null,
            hasProducts: $filterHasProducts.val() === ''
                ? null
                : $filterHasProducts.val() === 'true'
        };
    }

    function updateFilterCount() {
        let count = 0;

        if ($filterStatus.val()) count++;
        if ($filterHasProducts.val() !== '') count++;

        if (count > 0) {
            $filterCount
                .text(count)
                .removeClass('d-none');
        } else {
            $filterCount
                .text('0')
                .addClass('d-none');
        }
    }

    function isMobile() {
        return window.matchMedia('(max-width: 991.98px)').matches;
    }

    function closeFilterOffcanvas() {
        if (!isMobile()) return;

        const element = document.getElementById('flashSaleFilterPanel');

        if (!element || !window.bootstrap?.Offcanvas) return;

        const instance = bootstrap.Offcanvas.getInstance(element);

        instance?.hide();
    }

    function showError(message) {
        if (window.toastr) {
            toastr.error(message);
        } else {
            alert(message);
        }
    }

    function showSuccess(message) {
        if (window.toastr) {
            toastr.success(message);
        }
    }

    // =================================
    // DataTable
    // =================================

    function initializeDataTable() {
        dataTable = $table.DataTable({
            processing: true,
            serverSide: true,
            searching: true,
            ordering: true,
            autoWidth: false,
            responsive: {
                details: {
                    type: 'column',
                    target: 0
                }
            },

            pageLength: 10,
            lengthMenu: [
                [5, 10, 20, 50, 70, 100],
                [5, 10, 20, 50, 70, 100]
            ],

            order: [[2, 'desc']],

            dom:
                '<"card-header d-flex flex-wrap justify-content-between align-items-center gap-3"' +
                '<"d-flex align-items-center"f>' +
                '<"d-flex flex-wrap align-items-center"l>' +
                '>' +
                'rt' +
                '<"row mx-0 px-3 py-3"' +
                '<"col-sm-12 col-md-6"i>' +
                '<"col-sm-12 col-md-6"p>' +
                '>',

            ajax: {
                url: urls.getFlashSales,
                type: 'POST',
                contentType: 'application/json; charset=utf-8',
                headers: {
                    RequestVerificationToken: token
                },

                data: function (data) {
                    const filters = getFilterData();

                    const request = {
                        draw: data.draw,
                        start: data.start,
                        length: data.length,
                        search: data.search?.value || '',
                        sortColumn: getSortColumn(data),
                        sortDirection: getSortDirection(data),
                        status: filters.status,
                        hasProducts: filters.hasProducts
                    };

                    return JSON.stringify(request);
                },

                error: function (xhr) {
                    console.error('Flash Sale DataTable error:', xhr);

                    showError('Không thể tải danh sách Flash Sale.');
                }
            },

            columns: [
                {
                    responsivePriority: 1,
                    data: null,
                    defaultContent: '',
                    className: 'control dtr-control',
                    orderable: false,
                    searchable: false,
                    width: '30px'
                },
                {
                    responsivePriority: 2,
                    data: 'name',
                    name: 'name',
                    render: function (data, type, row) {
                        if (type !== 'display') return data;

                        return `
                            <div class="d-flex flex-column">
                                <span class="fw-semibold text-heading">
                                    ${escapeHtml(data)}
                                </span>
                                <small class="text-muted">
                                    #${row.id}
                                </small>
                            </div>
                        `;
                    }
                },
                {
                    data: 'startAt',
                    name: 'startAt',
                    render: function (data, type) {
                        return type === 'display'
                            ? formatDate(data)
                            : data;
                    }
                },
                {
                    data: 'endAt',
                    name: 'endAt',
                    render: function (data, type) {
                        return type === 'display'
                            ? formatDate(data)
                            : data;
                    }
                },
                {
                    data: 'totalItems',
                    name: 'totalItems',
                    className: 'text-center',
                    render: function (data, type) {
                        return type === 'display'
                            ? formatNumber(data)
                            : data;
                    }
                },
                {
                    data: 'totalQuantity',
                    name: 'totalQuantity',
                    className: 'text-center',
                    render: function (data, type) {
                        return type === 'display'
                            ? formatNumber(data)
                            : data;
                    }
                },
                {
                    data: 'soldQuantity',
                    name: 'soldQuantity',
                    className: 'text-center',
                    render: function (data, type) {
                        return type === 'display'
                            ? formatNumber(data)
                            : data;
                    }
                },
                {
                    data: null,
                    name: 'status',
                    className: 'text-center',
                    orderable: false,
                    render: function (data, type, row) {
                        if (type !== 'display') return '';

                        return `
            <div class="d-flex flex-wrap justify-content-center gap-1">
                ${getPublishedBadge(row.isPublished)}
                ${getStatusBadge(row.status)}
            </div>
        `;
                    }
                },
                {
                    responsivePriority: 3,
                    data: null,
                    orderable: false,
                    searchable: false,
                    className: 'text-center',
                    render: function (data, type, row) {
                        if (type !== 'display') return '';

                        const detailButton = `
            <button type="button"
                    class="btn btn-sm btn-icon btn-text-info btn-detail-flash-sale"
                    data-id="${row.id}"
                    title="Chi tiết">
                <i class="ti ti-eye"></i>
            </button>`;

                        const editButton = row.canEdit
                            ? `
                <button type="button"
                        class="btn btn-sm btn-icon btn-text-primary btn-edit-flash-sale"
                        data-id="${row.id}"
                        title="Chỉnh sửa">
                    <i class="ti ti-edit"></i>
                </button>`
                            : '';

                        const deleteButton = row.canDelete
                            ? `
                <button type="button"
                        class="btn btn-sm btn-icon btn-text-danger btn-delete-flash-sale"
                        data-id="${row.id}"
                        data-name="${escapeHtml(row.name)}"
                        title="Xóa">
                    <i class="ti ti-trash"></i>
                </button>`
                            : '';

                        return `
            <div class="d-inline-flex align-items-center gap-1">
                ${row.canEdit || row.canDelete
                                ? editButton + deleteButton
                                : detailButton}
            </div>
        `;
                    }
                }
            ],

            language: {
                processing: 'Đang tải...',
                search: '',
                searchPlaceholder: 'Tìm kiếm Flash Sale...',
                lengthMenu: '_MENU_',
                info: 'Hiển thị _START_ đến _END_ trong tổng _TOTAL_ chương trình',
                infoEmpty: 'Không có dữ liệu',
                infoFiltered: '(lọc từ _MAX_ chương trình)',
                zeroRecords: 'Không tìm thấy chương trình phù hợp',
                emptyTable: 'Chưa có chương trình Flash Sale',
                paginate: {
                    first: 'Đầu',
                    last: 'Cuối',
                    next: '<i class="ti ti-chevron-right"></i>',
                    previous: '<i class="ti ti-chevron-left"></i>'
                }
            },

            initComplete: function () {
                const wrapper = $table.closest('.dataTables_wrapper');

                wrapper.find('.dataTables_filter input')
                    .addClass('form-control')
                    .attr('placeholder', 'Tìm kiếm Flash Sale...')
                    .css('min-width', '220px');

                wrapper.find('.dataTables_length select')
                    .addClass('form-select');
            }
        });
    }

    function getSortColumn(data) {
        const column = data.order?.[0]?.column;

        const sortableColumns = {
            1: 'Name',
            2: 'StartAt',
            3: 'EndAt'
        };

        return sortableColumns[column] || 'StartAt';
    }

    function getSortDirection(data) {
        return data.order?.[0]?.dir === 'asc'
            ? 'asc'
            : 'desc';
    }

    // =================================
    // Filter events
    // =================================

    $filterStatus.add($filterHasProducts).on('change', function () {
        updateFilterCount();

        // Desktop: tự động tải lại khi thay đổi bộ lọc.
        // Mobile: chờ người dùng bấm Áp dụng.
        if (!isMobile() && dataTable) {
            dataTable.ajax.reload();
        }
    });

    $('#btnApplyFlashSaleFilter').on('click', function () {
        if (dataTable) {
            dataTable.ajax.reload();
        }

        closeFilterOffcanvas();
    });

    $('#btnResetFlashSaleFilter').on('click', function () {
        $filterStatus.val('');
        $filterHasProducts.val('');

        updateFilterCount();

        if (dataTable) {
            dataTable.ajax.reload();
        }

        closeFilterOffcanvas();
    });

    $('#btn-close-flash-sale-filter').on('click', function () {
        closeFilterOffcanvas();
    });

    // =================================
    // Edit
    // =================================

    $table.on('click', '.btn-edit-flash-sale', function () {
        const id = Number($(this).data('id'));

        if (!id) return;

        window.location.href = `${urls.form}?id=${id}`;
    });

    // =================================
    //Details
    // =================================

    $table.on('click', '.btn-detail-flash-sale', function () {
        const id = Number($(this).data('id'));

        if (!id) return;

        window.location.href = `${urls.form}?id=${id}&mode=detail`;
    });
    // =================================
    // Delete
    // =================================

    async function deleteFlashSale(id, name) {
        const confirmed = await Swal.fire({
            title: 'Xóa chương trình Flash Sale?',
            html: `Bạn có chắc muốn xóa chương trình <strong>${escapeHtml(name)}</strong>?`,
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

        if (!confirmed.isConfirmed) return;

        $.ajax({
            url: urls.delete,
            type: 'POST',
            data: {
                id: id,
                __RequestVerificationToken: token
            },

            success: function (response) {
                if (!response?.succeeded) {
                    const message = response?.message
                        || response?.errors?.[0]?.message
                        || 'Không thể xóa chương trình Flash Sale.';

                    showError(message);
                    return;
                }

                showSuccess(response.message || 'Đã xóa chương trình Flash Sale.');

                dataTable.ajax.reload(null, false);
            },

            error: function (xhr) {
                console.error('Delete Flash Sale error:', xhr);

                showError('Có lỗi xảy ra khi xóa chương trình Flash Sale.');
            }
        });
    }

    $table.on('click', '.btn-delete-flash-sale', function () {
        const id = Number($(this).data('id'));
        const name = $(this).data('name');

        if (!id) return;

        deleteFlashSale(id, name);
    });

    // =================================
    // Initialize
    // =================================

    updateFilterCount();
    initializeDataTable();
});
