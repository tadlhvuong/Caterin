/**
 * app-ecommerce-product-list
 */

'use strict';

// Datatable (jquery)
$(function () {
  let borderColor, bodyBg, headingColor;

  if (isDarkStyle) {
    borderColor = config.colors_dark.borderColor;
    bodyBg = config.colors_dark.bodyBg;
    headingColor = config.colors_dark.headingColor;
  } else {
    borderColor = config.colors.borderColor;
    bodyBg = config.colors.bodyBg;
    headingColor = config.colors.headingColor;
  }
    var statusObj = {
        0: {
            title: 'Ẩn',
            class: 'bg-label-secondary'
        },
        1: {
            title: 'Đang bán',
            class: 'bg-label-success'
        },
        2: {
            title: 'Ngừng bán',
            class: 'bg-label-warning'
        },
        3: {
            title: 'Lưu trữ',
            class: 'bg-label-secondary'
        }
    };
    var stockFilterObj = {
        0: {
            title: 'Hết hàng'
        },
        1: {
            title: 'Còn hàng'
        }
    };
    const selectedProductIds = new Set();
    function truncateProductName(name, maxLength) {
        if (!name) return '';

        name = name.trim();

        if (name.length <= maxLength) {
            return name;
        }

        return name.substring(0, Math.max(3, maxLength)).trimEnd() + '...';
    }

    function getProductNameLimit() {
        if (window.innerWidth < 576) return 20;
        if (window.innerWidth < 768) return 30;
        return 60;
    }
  // Variable declaration for table
    var dt_product_table = $('.datatables-products');

    $.fn.dataTable.ext.pager.numbers_length = 5;
    if (dt_product_table.length) {
        var dt_products = dt_product_table.DataTable({
            processing: true,
            serverSide: true,
            paging: true,
            pagingType: "simple_numbers",
            ajax: {
                url: '/admin/product/get-products',
                type: 'POST',
                contentType: 'application/json',
                data: function (d) {
                    var order = d.order && d.order.length ? d.order[0] : null;
                    return JSON.stringify({
                        draw: d.draw,
                        start: d.start,
                        length: d.length,

                        search: d.search ? d.search.value : null,

                        sortColumn: order ? d.columns[order.column].data : null,

                        sortDirection: order ? order.dir : null,

                        status: $('#FilterStatus').val() ? parseInt($('#FilterStatus').val(), 10) : null,
                        categoryId: $('#FilterCategory').val() ? parseInt($('#FilterCategory').val(), 10) : null,
                        stock: $('#ProductStock').val() ? parseInt($('#ProductStock').val(), 10) : null
                    });
                },
                //dataSrc: function (json) {
                //    console.log('Product list response:', json);
                //    console.table(json.data);
                //    return json.data;
                //},

                error: function (xhr, error, thrown) {
                    console.error('DataTable error:', xhr);

                    Swal.fire({
                        icon: 'error',
                        title: 'Có lỗi xảy ra',
                        text: 'Không thể tải danh sách sản phẩm.',
                        confirmButtonText: 'Đóng'
                    });
                }
            },
            select: {
                style: 'multi'
            },

            columns: [
                { data: 'id' },
                { data: 'id' },
                { data: 'productName' },
                { data: 'category' },
                { data: 'stock' },
                { data: 'price' },
                { data: 'quantity' },
                { data: 'status' },
                { data: null }
            ],

            columnDefs: [
                {
                    className: 'control',
                    searchable: false,
                    orderable: false,
                    responsivePriority: 0,
                    targets: 0,
                    render: function () {
                        return '';
                    }
                },

                {
                    targets: 1,
                    orderable: false,
                    searchable: false,
                    checkboxes: true,
                    responsivePriority: 2,

                    render: function () {
                        return '<input type="checkbox" class="dt-checkboxes form-check-input">';
                    },
                    checkboxes: {
                        selectAllRender: '<input type="checkbox" id="select-all-products" class="form-check-input">'
                    }
                },

                {
                    targets: 2,
                    responsivePriority: 1,

                    render: function (data, type, full) {
                        const name = full.name || '';
                        const id = full.id;
                        const sku = full.sku || '';
                        const image = full.imageUrl;
                        const editUrl = '/admin/product/edit/' + id;

                        let output;

                        if (image) {
                            output =
                                '<img src="' + image +
                                '" alt="Product-' + id +
                                '" class="rounded-2">';
                        } else {
                            const initials = name
                                .trim()
                                .split(/\s+/)
                                .slice(0, 2)
                                .map(word => word.charAt(0))
                                .join('')
                                .toUpperCase();

                            output =
                                '<span class="avatar-initial rounded-2 bg-label-secondary">' +
                                initials +
                                '</span>';
                        }

                        // DataTables responsive: giữ nội dung dạng text.
                        if (type === 'sort' || type === 'type') {
                            return name;
                        }
                        const displayName = truncateProductName(
                            name,
                            getProductNameLimit()
                        );

                        return (
                            '<div class="d-flex justify-content-start align-items-center product-name">' +

                            '<a href="' + editUrl + '" class="avatar-wrapper text-decoration-none me-3 flex-shrink-0">' +
                            '<div class="avatar rounded-2 bg-label-secondary">' +
                            output +
                            '</div>' +
                            '</a>' +

                            '<div class="d-flex flex-column min-w-0 product-info">' +

                            '<a href="' + editUrl + '" ' +
                            'class="text-heading fw-medium product-title" ' +
                            'title="' + name.replace(/"/g, '&quot;') + '">' +
                            displayName +
                            '</a>' +

                            '<small class="text-muted text-truncate">' +
                            sku +
                            '</small>' +

                            '</div>' +

                            '</div>'
                        );
                    }
                },

                {
                    targets: 3,

                    render: function (data, type, full) {

                        var category = full.categoryName;

                        return (
                            '<span class="text-truncate d-flex align-items-center text-heading">' +
                            category +
                            '</span>'
                        );
                    }
                },

                {
                    targets: 4,
                    orderable: false,
                    render: function (data, type, full) {
                        var inStock = full.inStock;
                        return inStock
                            ? '<span class="badge bg-label-success">Còn hàng</span>'
                            : '<span class="badge bg-label-danger">Hết hàng</span>';
                    }
                },
                {
                    targets: 5,
                    responsivePriority: 5,

                    render: function (data, type, row) {

                        return '<span>' + formatProductPrice(row) + '</span>';
                        
                    }
                },

                {
                    targets: 6,

                    render: function (data, type, full) {
                        return '<span>' + (full.quantity ?? 0) + '</span>';
                    }
                },

                {
                    targets: -2,
                    responsivePriority: 4,

                    render: function (data, type, full) {

                        var status = full.status;

                        var item = statusObj[status];

                        if (!item) {
                            return '';
                        }

                        return ('<span class="badge ' + item.class + '">' + item.title + '</span>'
                        );
                    }
                },

                {
                    targets: -1,
                    title: 'Actions',
                    searchable: false,
                    orderable: false,
                    responsivePriority: 3,

                    render: function (data, type, full) {
                        const isActive = full.status === 1;
                        const suspendText = isActive ? 'Suspend' : 'Activate';

                        return (
                            '<div class="d-inline-block text-nowrap">' +

                            // Edit
                            '<a href="/admin/product/edit/' +
                            full.id +
                            '" class="btn btn-sm btn-icon btn-text-secondary rounded-pill waves-effect waves-light" title="Edit">' +
                            '<i class="ti ti-edit ti-md"></i>' +
                            '</a>' +

                            // Duplicate
                            '<button type="button" ' +
                            'class="btn btn-sm btn-icon btn-text-secondary rounded-pill waves-effect waves-light product-duplicate" ' +
                            'data-id="' + full.id + '" title="Duplicate">' +
                            '<i class="ti ti-copy ti-md"></i>' +
                            '</button>' +

                            // Suspend / Activate
                            '<button type="button" ' +
                            'class="btn btn-sm btn-icon btn-text-secondary rounded-pill waves-effect waves-light product-suspend" ' +
                            'data-id="' + full.id + '" title="' + suspendText + '">' +
                            '<i class="ti ti-' + (isActive ? 'player-pause' : 'player-play') + ' ti-md"></i>' +
                            '</button>' +

                            '</div>'
                        );
                    }
                }
            ],

            dom:
                '<"card-header d-flex flex-wrap py-0 flex-column flex-sm-row pt-2"' +
                '<f>' +
                '<"d-flex justify-content-center justify-content-md-end align-items-baseline ms-md-auto"' +
                '<"dt-action-buttons d-flex justify-content-center flex-md-row align-items-baseline"' + '<"mx-2"l>' +
                '<"mx-2"B>' + '>' +
                '>' +
                '>' +
                't' +

                '<"row m-0"' +
                '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center justify-content-md-start"i>' +
                '<"col-sm-12 col-md-6 mt-2 d-flex justify-content-center"p>' +
                '>',

            lengthMenu: [5, 10, 20, 50, 70, 100],
            pageLength: 20,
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
                        '<span class="d-none d-sm-inline-block">Thêm sản phẩm</span>',

                    className: 'add-new btn btn-primary waves-effect waves-light',
                },
                {
                    extend: 'print',
                    text: '<i class="ti ti-printer"></i> Print',
                    className: 'btn btn-label-secondary',
                    title: function () {
                        const filters = [];

                        const categoryId = $('#FilterCategory option:selected').text();
                        const status = $('#FilterStatus option:selected').text();
                        const stock = $('#ProductStock option:selected').text();

                        if ($('#FilterCategory').val()) {
                            filters.push(categoryId);
                        }
                        if ($('#FilterStatus').val()) {
                            filters.push(status);
                        }

                        if ($('#ProductStock').val()) {
                            filters.push(stock);
                        }

                        return 'Danh sách sản phẩm' +
                            (filters.length ? ' - ' + filters.join(' - ') : '');
                    },
                    exportOptions: {
                        columns: [2, 3, 4, 5, 6, 7],
                        rows: function (idx, data) {
                            return selectedProductIds.has(data.id);
                        },
                        format: {
                            body: function (data, row, column, node) {
                                if (column === 2) {
                                    const $node = $('<div>').html(data);

                                    const name = $node
                                        .find('.product-title')
                                        .text().trim();

                                    const sku = $node
                                        .find('.product-info small')
                                        .text().trim();

                                    return `
                        <strong>${name}</strong><br>
                        <small>SKU: ${sku}</small>
                    `;
                                }

                                return $('<div>').html(data).text().trim();
                            }
                        }
                    },

                    customize: function (win) {
                        const printWindow = win;

                        const restoreMainWindow = function () {
                            if (!window.closed) {
                                window.focus();

                                // Đảm bảo các input/select trở lại trạng thái tương tác.
                                document.activeElement?.blur();
                            }
                        };

                        $(printWindow).on('afterprint', function () {
                            restoreMainWindow();
                        });

                        $(printWindow).on('beforeunload pagehide', function () {
                            restoreMainWindow();
                        });
                        $(win.document.body).css({
                            fontSize: '11px',
                            fontFamily: 'Arial, sans-serif'
                        });

                        $(win.document.body).find('table')
                            .addClass('compact')
                            .css({
                                width: '100%',
                                borderCollapse: 'collapse'
                            });

                        $(win.document.body).find('th, td').css({
                            border: '1px solid #ddd',
                            padding: '7px',
                            verticalAlign: 'middle'
                        });
                    }
                }
            ],

            responsive: {
                details: {
                    display:
                        $.fn.dataTable.Responsive.display.modal({
                            header: function (row) {
                                var data = row.data();
                                return 'Chi tiết  ' + data.name;
                            }
                        }),

                    type: 'column',

                    renderer: function (api, rowIdx, columns) {

                        var rowData = api.row(rowIdx).data();

                        var image = rowData.imageUrl
                            ? '<img src="' + rowData.imageUrl + '" ' +
                            'alt="' + rowData.name + '" ' +
                            'class="product-responsive-image">'
                            : '<div class="product-responsive-placeholder">' +
                            '<i class="ti ti-photo"></i>' +
                            '</div>';

                        var data = $.map(columns, function (col, index) {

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

                        return (
                            '<div class="product-responsive-detail">' +

                            '<div class="product-responsive-header">' +
                            image +
                            '<div class="product-responsive-info">' +
                            '<div class="fw-medium">' + rowData.name + '</div>' +
                            '<small class="text-muted">SKU: ' + (rowData.sku || '') + '</small>' +
                            '</div>' +
                            '</div>' +

                            '<table class="table table-sm mb-0">' +
                            '<tbody>' + data + '</tbody>' +
                            '</table>' +

                            '</div>'
                        );
                    }
                }
            },
            headerCallback: function (thead) {
                const $header =
                    $(thead).find('th').eq(1);

                if (!$header.find('#select-all-products').length) {
                    $header.html(
                        '<input type="checkbox" ' +
                        'id="select-all-products" ' +
                        'class="form-check-input">'
                    );
                }
            },
            drawCallback: function () {
                //Lưu trữ khi chuyển page
                const api = this.api();

                api.rows({ page: 'current' }).every(function () {
                    const row = this.data();
                    const checkbox = $(this.node()).find('.dt-checkboxes');

                    checkbox.prop('checked', selectedProductIds.has(row.id));
                });
                //end lưu trữ

                updateSelectAllState();
            },
            initComplete: function () {
                // Adding status filter once table initialized
                $.get('/admin/product/statuses', function (statuses) {
                    var select = $(
                        '<select id="FilterStatus" class="form-select">' +
                        '<option value="">Chọn trạng thái</option>' +
                        '</select>'
                    );

                    select.appendTo('.product_status');

                    statuses.forEach(function (status) {
                        select.append(
                            `<option value="${status.value}">${status.name}</option>`
                        );
                    });

                    select.on('change', function () {
                        dt_products.ajax.reload();
                    });

                });
                $.get('/admin/product/categories', function (categories) {
                    var select = $(
                        '<select id="FilterCategory" class="form-select">' +
                        '<option value="">Tất cả danh mục</option>' +
                        '</select>'
                    );

                    select.appendTo('.product_category');

                    categories.forEach(function (category) {
                        select.append(`<option value="${category.value}">${category.name}</option>`);
                    });

                    select.on('change', function () {
                        dt_products.ajax.reload();
                    });
                });
                var stockSelect = $(
                    '<select id="ProductStock" class="form-select">' +
                    '<option value="">Tồn kho</option>' +
                    '<option value="1">Còn hàng</option>' +
                    '<option value="0">Hết hàng</option>' +
                    '</select>'
                );
                stockSelect
                    .appendTo('.product_stock')
                    .on('change', function () {
                        dt_products.ajax.reload();
                    });
            }

        });

    }
    function formatProductPrice(row) {
        const minPrice = Number(row.minPrice || 0);
        const maxPrice = Number(row.maxPrice || 0);

        if (minPrice === maxPrice) {
            return minPrice.toLocaleString("vi-VN");
        }

        return `${minPrice.toLocaleString("vi-VN")} - ${maxPrice.toLocaleString("vi-VN")}`;
    }
    function updateSelectAllState() {
    const $checkboxes =
        $('.datatables-products tbody .dt-checkboxes');

    const total = $checkboxes.length;
    const checked =
        $checkboxes.filter(':checked').length;

    const selectAll = document.getElementById('select-all-products');

    if (!selectAll) {
        return;
    }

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


// Checkbox All
$(document).on('change', '#select-all-products', function () {
        const checked = this.checked;

    //$('.datatables-products tbody .dt-checkboxes').prop('checked', checked);

        $('.datatables-products tbody .dt-checkboxes')
            .each(function () {

                const row = dt_products
                    .row($(this).closest('tr'))
                    .data();

                if (!row) return;

                if (checked) {
                    selectedProductIds.add(row.id);
                } else {
                    selectedProductIds.delete(row.id);
                }

            $(this).prop('checked', checked);
        });

    this.indeterminate = false;
    updateSelectAllState();
    }
);


// Checkbox từng row
$('.datatables-products tbody').on('change', '.dt-checkboxes',
    function () {
        //Lưu trữ id khi chuyển page
        const row = dt_products.row($(this).closest('tr')).data();
        if (!row) return;

        if (this.checked) {
            selectedProductIds.add(row.id);
        } else {
            selectedProductIds.delete(row.id);
        }
        //end lưu trữ
        updateSelectAllState();
    }
);
  // Delete Record
  $('.datatables-products tbody').on('click', '.delete-record', function () {
    dt_products.row($(this).parents('tr')).remove().draw();
  });

    setTimeout(() => {
        $('.dt-search .form-control')
            .removeClass('form-control-sm');

        $('.dt-length .form-select')
            .removeClass('form-select-sm');
    }, 300);

    $('.datatables-products tbody').on('change', '.dt-checkboxes', function () {
        const total = $('.datatables-products tbody .dt-checkboxes').length;
        const checked = $('.datatables-products tbody .dt-checkboxes:checked').length;

        $('#select-all-products').prop(
            'checked',
            total > 0 && total === checked
        );
    });


    $(document).on('click', '.add-new', function () {
        window.location.href='/admin/product/create'
    });

    $(document).on('click', '.product-suspend', function () {
        const token = $('#antiForgeryForm input[name="__RequestVerificationToken"]').val();
        const id = $(this).data('id');

        $.ajax({
            url: '/admin/product/toggle-suspend',
            type: 'POST',
            contentType: 'application/json; charset=utf-8',
            headers: {
                'RequestVerificationToken': token
            },
            data: JSON.stringify({ id: id }),
            success: function (response) {
                if (response.success) {
                    Toast.success(response.message);
                    dt_products.ajax.reload(null, false);
                    $('.dtr-bs-modal').modal('hide');
                } else {
                    Toast.error(response.message);
                }
            },
            error: function (xhr) {
                Toast.error('Có lỗi xảy ra.');
                console.error(xhr);
            }
        });
    });

});
