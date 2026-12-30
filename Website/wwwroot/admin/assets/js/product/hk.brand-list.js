
document.addEventListener("DOMContentLoaded", function () {
    "use strict";

    // =========================================================
    // ELEMENTS
    // =========================================================

    const form = document.querySelector("#form-create-brand");
    const tableElement = document.querySelector(".datatables-brand-list");

    const offcanvasElement = document.querySelector("#offcanvasEcommerceBrandList");
    const offcanvasTitle = document.querySelector("#brandOffcanvasTitle");

    const nameInput = document.querySelector("#Name");
    const slugInput = document.querySelector("#Slug");

    const seoToggle = document.querySelector("#toggleSeoSettings");
    const seoContainer = document.querySelector("#seoSettingsContainer");

    const isActiveInput = document.querySelector("#IsActive");
    const noIndexInput = document.querySelector("#NoIndex");

    const btnGenerateSlug = document.querySelector("#btn-generate-slug");
    const btnReset = document.querySelector("#btn-reset-brand");
    const btnSubmit = document.querySelector("#btn-submit-brand");

    const logoInput = document.getElementById('LogoFile');
    const logoPreview = document.querySelector("#brand-logo-preview");
    const logoPreviewContainer = document.querySelector("#brand-logo-preview-container");
    let logoPreviewUrl = null;
    let originalBrandData = null;

    if (!form || !tableElement) {
        return;
    }

    // =========================================================
    // URLS
    // =========================================================

    const urls = {
        list: "/admin/product/get-brands",
        save: "/admin/product/edit-brand",
        delete: "/admin/product/delete-brand",
        detail: "/admin/product/get-brand/",
        generateSlug: "/admin/product/generate-slug-brand"
    };

    // =========================================================
    // QUILL
    // =========================================================

    const commentEditor = document.querySelector('.comment-editor');
    let commentQuill = null;
    if (commentEditor) {
        commentQuill = new Quill(commentEditor, {
            modules: {
                toolbar: '.comment-toolbar',
            },
            placeholder: 'Miêu tả...',
            theme: 'snow'
        });
    }


    // =========================================================
    // HELPERS
    // =========================================================

    function getAntiForgeryToken() {
        return form.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
    }

    function showToast(message, type = "success") {
        if (typeof Toast !== "undefined" && typeof Toast[type] === "function") {
            Toast[type](message);
            return;
        }

        if (typeof Toastify !== "undefined") {
            Toastify({
                text: message,
                duration: 3000,
                gravity: "top",
                position: "right"
            }).showToast();

            return;
        }

        console.log(message);
    }

    function showError(message) {
        if (typeof Swal !== "undefined") {
            Swal.fire({
                icon: "error",
                title: "Error",
                text: message
            });
        } else {
            alert(message);
        }
    }

    function escapeHtml(value) {
        return String(value ?? "").replace(/[&<>"']/g, function (char) {
            return {
                "&": "&amp;",
                "<": "&lt;",
                ">": "&gt;",
                '"': "&quot;",
                "'": "&#39;"
            }[char];
        });
    }

    function normalizeBoolean(value) {
        return value === true ||
            value === "true" ||
            value === "True" ||
            value === 1 ||
            value === "1";
    }

    function setButtonLoading(loading) {
        if (!btnSubmit) return;

        btnSubmit.disabled = loading;

        if (loading) {
            btnSubmit.dataset.originalText = btnSubmit.innerHTML;
            btnSubmit.innerHTML =
                '<span class="spinner-border spinner-border-sm me-1"></span> Saving...';
        } else {
            btnSubmit.innerHTML =
                btnSubmit.dataset.originalText || "Save";
        }
    }

    function getOffcanvasInstance() {
        if (!offcanvasElement || typeof bootstrap === "undefined") {
            return null;
        }

        return bootstrap.Offcanvas.getOrCreateInstance(offcanvasElement);
    }

    function closeOffcanvas() {
        getOffcanvasInstance()?.hide();
    }

    // =========================================================
    // SEO SETTINGS
    // =========================================================

    function setSeoVisibility(visible) {
        if (seoToggle) {
            seoToggle.checked = visible;
        }

        if (seoContainer) {
            seoContainer.style.display = visible ? "block" : "none";
        }
    }

    if (seoToggle) {
        seoToggle.addEventListener("change", function () {
            setSeoVisibility(this.checked);
        });
    }

    // =========================================================
    // LOGO PREVIEW
    // =========================================================

    function clearLogoPreview() {
        if (logoPreviewUrl) {
            URL.revokeObjectURL(logoPreviewUrl);
            logoPreviewUrl = null;
        }
    }

    function updateLogoPreview(src) {
        if (!logoPreviewContainer || !logoPreview) return;

        clearLogoPreview();

        if (!src) {
            logoPreview.src = "";
            logoPreviewContainer.style.display = "none";
            return;
        }

        const imageUrl = src.startsWith("http") ? src : `/uploads/${src.replace(/^\/+/, "")}`;

        logoPreview.src = imageUrl;
        logoPreviewContainer.style.display = "block";
    }

    if (logoInput) {
        logoInput.addEventListener("change", function () {
            const file = this.files?.[0];

            if (!file) return;

            const allowedTypes = [
                "image/jpeg",
                "image/png",
                "image/webp"
            ];

            if (!allowedTypes.includes(file.type)) {
                this.value = "";
                showToast("Only PNG, JPG and WebP images are allowed.", "error");
                return;
            }

            if (file.size > 2 * 1024 * 1024) {
                this.value = "";
                showToast("Logo image must not exceed 2 MB.", "error");
                return;
            }

            clearLogoPreview();

            logoPreviewUrl = URL.createObjectURL(file);

            if (logoPreview) {
                logoPreview.src = logoPreviewUrl;
                logoPreviewContainer.style.display = "block";
            }
        });
    }

    if (logoPreview) {
        logoPreview.addEventListener("error", function () {
            logoPreviewContainer.style.display = "none";
        });
    }
    

    // =========================================================
    // VALIDATION
    // =========================================================

    function clearValidationErrors() {
        form.querySelectorAll(".is-invalid").forEach(element => {
            element.classList.remove("is-invalid");
        });

        form.querySelectorAll("[data-valmsg-for]").forEach(element => {
            element.textContent = "";
            element.classList.remove("field-validation-error");
            element.classList.add("field-validation-valid");
        });
    }

    function displayValidationErrors(errors) {
        clearValidationErrors();

        if (!errors) return;

        Object.keys(errors).forEach(key => {
            const messages = errors[key];
            const message = Array.isArray(messages)
                ? messages[0]
                : messages;

            const input = form.querySelector(
                `[name="${CSS.escape(key)}"]`
            );

            const validationMessage = form.querySelector(
                `[data-valmsg-for="${CSS.escape(key)}"]`
            );

            if (input) {
                input.classList.add("is-invalid");
            }

            if (validationMessage) {
                validationMessage.textContent = message;
                validationMessage.classList.remove("field-validation-valid");
                validationMessage.classList.add("field-validation-error");
            }
        });
    }

    function populateBrandForm(brand) {
        if (!brand) return;
        console.log(brand);
        form.querySelector("#Id").value = brand.id ?? 0;

        nameInput.value = brand.name ?? "";
        slugInput.value = brand.slug ?? "";

        logoInput.value = "";
        updateLogoPreview(brand.logoUrl);

        form.querySelector("#SeoTitle").value = brand.seoTitle ?? "";

        form.querySelector("#SeoDescription").value =
            brand.seoDescription ?? "";

        form.querySelector("#SeoKeywords").value = brand.seoKeywords ?? "";

        form.querySelector("#IsActive").value = normalizeBoolean(brand.isActive) ? "true" : "false";

        form.querySelector("#NoIndex").checked = normalizeBoolean(brand.noIndex);

        if (commentQuill) {
            commentQuill.root.innerHTML = brand.description ?? "";
        }

        const hasSeoData = !!(brand.seoTitle || brand.seoDescription || brand.seoKeywords ||
            normalizeBoolean(brand.noIndex));

        setSeoVisibility(hasSeoData);
    }
    // =========================================================
    // FORM RESET
    // =========================================================

    function resetBrandForm() {
        if (!originalBrandData) {
            form.reset();

            form.querySelector("#Id").value = "0";

            if (commentQuill) {
                commentQuill.setText("");
            }

            setSeoVisibility(false);

            const noIndexInput = form.querySelector("#NoIndex");
            if (noIndexInput) {
                noIndexInput.checked = false;
            }


            updateLogoPreview("");
        } else {
            // UPDATE: Khôi phục dữ liệu ban đầu
            populateBrandForm(originalBrandData);
        }


        clearValidationErrors();

        if (btnSubmit) {
            btnSubmit.disabled = false;
            btnSubmit.innerHTML = "Xác nhận";
        }
    }

    if (btnReset) {
        btnReset.addEventListener("click", resetBrandForm);
    }

    // =========================================================
    // CREATE BRAND
    // =========================================================

    window.prepareCreateBrand = function () {
        resetBrandForm();
        originalBrandData = false;
        if (offcanvasTitle) {
            offcanvasTitle.textContent = "Add Brand";
        }
    };

    // =========================================================
    // GENERATE SLUG
    // =========================================================

    async function generateSlug() {
        const name = nameInput?.value.trim();

        if (!name) {
            showToast("Please enter brand name first.", "error");
            nameInput?.focus();
            return;
        }

        if (btnGenerateSlug) {
            btnGenerateSlug.disabled = true;
        }

        try {
            const params = new URLSearchParams({ name });

            const response = await fetch(
                `${urls.generateSlug}?${params.toString()}`,
                {
                    method: "GET",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                }
            );

            const result = await response.json();

            if (!response.ok || result.succeeded === false) {
                throw new Error(result.message || "Cannot generate slug.");
            }

            const slug = result.data ?? result.slug ?? result;

            if (typeof slug === "string" && slug) {
                slugInput.value = slug;
            } else {
                throw new Error("Invalid slug response.");
            }
        } catch (error) {
            showError(error.message || "Cannot generate slug.");
        } finally {
            if (btnGenerateSlug) {
                btnGenerateSlug.disabled = false;
            }
        }
    }

    if (btnGenerateSlug) {
        btnGenerateSlug.addEventListener("click", generateSlug);
    }

    // =========================================================
    // GET BRAND DETAIL
    // =========================================================

    window.prepareEditBrand = async function (id) {
        if (!id || id <= 0) {
            showError("Invalid brand ID.");
            return;
        }

        try {
            const response = await fetch(
                `${urls.detail}${id}`,
                {
                    method: "GET",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                }
            );

            const result = await response.json();

            if (!response.ok || result.succeeded === false) {
                throw new Error(result.message || "Cannot load brand.");
            }

            const brand = result.data ?? result;

            originalBrandData = structuredClone(brand);
            resetBrandForm();
            populateBrandForm(brand);

            if (offcanvasTitle) {
                offcanvasTitle.textContent = "Edit Brand";
            }

            getOffcanvasInstance()?.show();

        } catch (error) {
            showError(error.message || "Cannot load brand.");
        }
    };

    // =========================================================
    // SAVE BRAND
    // =========================================================

    async function saveBrand() {
        clearValidationErrors();

        const formData = new FormData(form);

        if (commentQuill) {
            formData.set("Description", commentQuill.root.innerHTML);
        }

        // Ensure unchecked switches are submitted correctly.
        formData.set("IsActive", isActiveInput?.value ?? "true");
        formData.set("NoIndex", noIndexInput?.checked ? "true" : "false");

        setButtonLoading(true);

        try {
            const response = await fetch(urls.save, {
                method: "POST",
                headers: {
                    "RequestVerificationToken": getAntiForgeryToken(),
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: formData
            });

            const responseText = await response.text();

            console.log(response);
            let result = {};

            try {
                result = responseText ? JSON.parse(responseText) : {};
            } catch {
                throw new Error(
                    `Server returned an invalid response (HTTP ${response.status}).`
                );
            }

            if (response.status === 400 && result.errors) {
                displayValidationErrors(result.errors);
                return;
            }
            if (!response.ok || result.succeeded === false) {
                throw new Error(result.message || `Lưu thất bại (HTTP ${response.status}).`);
            }

            showToast(result.message || "Thêm thương hiệu thành công.");

            closeOffcanvas();

            resetBrandForm();

            if (window.brandTable) {
                window.brandTable.ajax.reload(null, false);
            }

        } catch (error) {
            showError(error.message || "An error occurred while saving brand.");
        } finally {
            setButtonLoading(false);
        }
    }

    form.addEventListener("submit", function (event) {
        event.preventDefault();
        saveBrand();
    });

    // =========================================================
    // DELETE BRAND
    // =========================================================

    async function deleteBrand(id) {
        if (!id || id <= 0) return;

        const confirmed = typeof Swal !== "undefined"
            ? await Swal.fire({
                title: "Delete brand?",
                text: "This brand will be removed from the list.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes, delete it",
                cancelButtonText: "Cancel",
                customClass: {
                    confirmButton: "btn btn-danger me-2",
                    cancelButton: "btn btn-label-secondary"
                },
                buttonsStyling: false
            })
            : { isConfirmed: confirm("Delete this brand?") };

        if (!confirmed.isConfirmed) return;

        try {
            const formData = new FormData();

            formData.append("id", id);

            const response = await fetch(urls.delete, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": getAntiForgeryToken(),
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: JSON.stringify({ id: id })
            });

            const result = await response.json();

            if (!response.ok || result.success === false) {
                throw new Error(result.message || "Cannot delete brand.");
            }

            showToast(result.message || "Brand deleted successfully.");

            if (window.brandTable) {
                window.brandTable.ajax.reload(null, false);
            }

        } catch (error) {
            showError(error.message || "An error occurred while deleting brand.");
        }
    }

    window.deleteBrand = deleteBrand;


    // =========================================================
    // DATATABLES
    // =========================================================

    if (typeof $ === "undefined" || !$.fn.DataTable) {
        console.error("DataTables is not loaded.");
        return;
    }

    // Brand initials
    function getBrandInitials(name) {
        return String(name ?? "")
            .trim()
            .split(/\s+/)
            .filter(Boolean)
            .map(word => word.charAt(0))
            .join("")
            .toUpperCase();
    }

    // Brand logo URL
    function getBrandLogoUrl(logoUrl) {
        if (!logoUrl) return "";

        const url = String(logoUrl).trim();

        if (/^https?:\/\//i.test(url)) {
            return url;
        }

        return `/uploads/${url.replace(/^\/+/, "")}`;
    }

    // Render brand
    function renderBrand(data, type, row) {
        if (type !== "display") {
            return row.name ?? "";
        }

        const name = escapeHtml(row.name);
        const description = escapeHtml(row.description);
        const initials = escapeHtml(getBrandInitials(row.name));
        const logoUrl = getBrandLogoUrl(row.imageUrl);
        return `
            <div class="d-flex align-items-center">

                <div class="avatar-wrapper me-3 rounded-2 bg-label-secondary">
                    <div class="avatar">
                        ${logoUrl ? `
                                    <img
                                        src="${escapeHtml(logoUrl)}"
                                        alt="${name}"
                                        class="rounded-2"
                                        style="width: 100%; height: 100%; object-fit: contain;"
                                        onerror="this.outerHTML='<span class=&quot;avatar-initial rounded-2 bg-label-primary&quot;>${initials}</span>'">
                                `
                                : `
                                    <span class="avatar-initial rounded-2 bg-label-primary">
                                        ${initials}
                                    </span>
                                `
            }
                    </div>
                </div>

                <div class="d-flex flex-column justify-content-center">

                    <span class="text-heading text-wrap fw-medium">
                        ${name}
                    </span>

                    ${description
                ? `
                                <span class="text-truncate mb-0 d-none d-sm-block">
                                    <small>${description}</small>
                                </span>
                            `
                : ""
            }

                </div>

            </div>
        `;
    }

    // Render status
    function renderBrandStatus(data, type) {
        const isActive = normalizeBoolean(data);

        if (type !== "display") {
            return isActive ? 1 : 0;
        }

        return isActive
            ? '<span class="badge bg-label-success">Hoạt động</span>'
            : '<span class="badge bg-label-warning">Tạm ngừng</span>';
    }

    // Render actions
    function renderBrandActions(data, type, row) {
        if (type !== "display") {
            return "";
        }

        const id = Number(row.id);

        return `
            <div class="d-flex align-items-sm-center justify-content-sm-center">

                <button
                    type="button"
                    class="btn btn-icon btn-text-secondary rounded-pill waves-effect waves-light"
                    onclick="prepareEditBrand(${id})"
                    aria-label="Chỉnh sửa thương hiệu">
                    <i class="ti ti-edit"></i>
                </button>

                <button
                    type="button"
                    class="btn btn-icon btn-text-secondary rounded-pill waves-effect waves-light"
                    onclick="deleteBrand(${id})"
                    aria-label="Xóa thương hiệu">
                    <i class="ti ti-trash"></i>
                </button>

            </div>
        `;
    }

    window.brandTable = $(tableElement).DataTable({
        processing: true,
        serverSide: true,
        paging: true,
        pagingType: "simple_numbers",
        responsive: true,
        searchDelay: 500,

        ajax: {
            url: urls.list,
            type: "POST",
            contentType: "application/json; charset=utf-8",

            headers: {
                "RequestVerificationToken": getAntiForgeryToken()
            },

            data: function (data) {
                const order = data.order?.[0];

                const columnMap = {
                    1: "name",
                    2: "slug",
                    3: "isActive",
                    4: "productCount"
                };

                return JSON.stringify({
                    Draw: data.draw,
                    Start: data.start,
                    Length: data.length,
                    Search: data.search?.value || "",
                    SortColumn: columnMap[order?.column] || "name",
                    SortDirection: order?.dir || "asc"
                });
            },

            dataSrc: function (json) {
                return json.data ?? json.Data ?? [];
            },

            error: function (xhr) {
                console.error("Brand DataTable error:", xhr.responseText);
                showToast("Cannot load brands.", "error");
            }
        },

        columns: [
            { data: null },
            { data: "name" },
            { data: "slug" },
            { data: "isActive" },
            { data: "productCount" },
            { data: null }
        ],

        columnDefs: [

            // Responsive control
            {
                targets: 0,
                className: "control",
                searchable: false,
                orderable: false,
                responsivePriority: 2,
                render: () => ""
            },

            // Brand
            {
                targets: 1,
                responsivePriority: 1,
                render: renderBrand
            },

            // Slug
            {
                targets: 2,
                render: function (data, type) {
                    return type === "display"
                        ? `<span class="text-muted">${escapeHtml(data)}</span>`
                        : (data ?? "");
                }
            },

            // Status
            {
                targets: 3,
                render: renderBrandStatus
            },

            // Product count
            {
                targets: 4,
                responsivePriority: 3,
                render: function (data, type) {
                    const count = Number(data) || 0;

                    return type === "display"
                        ? `<div class="text-sm-end">${count}</div>`
                        : count;
                }
            },

            // Actions
            {
                targets: 5,
                title: "Thao tác",
                searchable: false,
                orderable: false,
                responsivePriority: 2,
                render: renderBrandActions
            }
        ],

        order: [[1, "asc"]],

        pageLength: 10,
        lengthMenu: [5, 10, 20, 50, 70, 100],

        language: {
            processing: "Đang tải...",
            info: "Hiển thị _START_ đến _END_ trong _TOTAL_ mục",
            infoFiltered: "(đã lọc từ _MAX_ mục)",
            infoEmpty: "Không có dữ liệu",
            zeroRecords: "Không tìm thấy dữ liệu",
            emptyTable: "Không có dữ liệu",
            lengthMenu: "_MENU_",
            search: "",
            searchPlaceholder: "Tìm kiếm...",

            paginate: {
                next: '<i class="ti ti-chevron-right ti-sm"></i>',
                previous: '<i class="ti ti-chevron-left ti-sm"></i>'
            }
        },

        dom: '<"card-header d-flex flex-wrap py-0 flex-column flex-sm-row pt-2"' +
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
        buttons: [
            {
                text: '<i class="ti ti-plus ti-xs me-0 me-sm-2"></i><span class="d-none d-sm-inline-block">Thêm thương hiệu</span>',
                className: 'add-new btn btn-primary ms-2 waves-effect waves-light',
                attr: {
                    'data-bs-toggle': 'offcanvas',
                    'data-bs-target': '#offcanvasEcommerceBrandList',
                    'onclick': 'prepareCreateBrand()'
                }
            }
        ],
        responsive: {
            details: {
                display:
                    $.fn.dataTable.Responsive.display.modal({
                        header: function (row) {
                            var data = row.data();
                            return 'Chi tiết thương hiệu: ' + data.name;
                        }
                    }),

                type: 'column',

                renderer: function (api, rowIdx, columns) {

                    var data = $.map(columns, function (col, index) {

                        // Bỏ qua cột control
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

    // Remove small sizing from DataTables controls
    $(tableElement).on('draw.dt', function () {
        $('.dt-search .form-control').removeClass('form-control-sm');
        $('.dt-length .form-select').removeClass('form-select-sm');
    });

    $('.dt-search .form-control').removeClass('form-control-sm');
    $('.dt-length .form-select').removeClass('form-select-sm');
    
});
