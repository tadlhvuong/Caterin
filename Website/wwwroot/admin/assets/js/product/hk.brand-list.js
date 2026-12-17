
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
    const logoUrlInput = document.querySelector("#LogoUrl");

    const seoToggle = document.querySelector("#toggleSeoSettings");
    const seoContainer = document.querySelector("#seoSettingsContainer");

    const isActiveInput = document.querySelector("#IsActive");
    const noIndexInput = document.querySelector("#NoIndex");

    const btnGenerateSlug = document.querySelector("#btn-generate-slug");
    const btnReset = document.querySelector("#btn-reset-brand");
    const btnSubmit = document.querySelector("#btn-submit-brand");

    const logoPreviewContainer = document.querySelector("#brand-logo-preview-container");
    const logoPreview = document.querySelector("#brand-logo-preview");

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

    function updateLogoPreview(url) {
        if (!logoPreviewContainer || !logoPreview) return;

        const value = (url || "").trim();

        if (!value) {
            logoPreview.src = "";
            logoPreviewContainer.style.display = "none";
            return;
        }

        logoPreview.src = value;
        logoPreviewContainer.style.display = "block";
    }

    if (logoUrlInput) {
        logoUrlInput.addEventListener("input", function () {
            updateLogoPreview(this.value);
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

    // =========================================================
    // FORM RESET
    // =========================================================

    function resetBrandForm() {
        form.reset();

        const idInput = form.querySelector("#Id");

        if (idInput) {
            idInput.value = "0";
        }

        if (commentQuill) {
            commentQuill.setText("");
        }

        setSeoVisibility(false);

        if (noIndexInput) {
            noIndexInput.checked = false;
        }

        if (isActiveInput) {
            isActiveInput.checked = true;
        }

        updateLogoPreview("");

        clearValidationErrors();

        if (btnSubmit) {
            btnSubmit.disabled = false;
            btnSubmit.innerHTML = "Save";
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

            resetBrandForm();

            form.querySelector("#Id").value = brand.id ?? id;

            nameInput.value = brand.name ?? "";
            slugInput.value = brand.slug ?? "";

            if (logoUrlInput) {
                logoUrlInput.value = brand.logoUrl ?? "";
                updateLogoPreview(brand.logoUrl);
            }

            form.querySelector("#SeoTitle").value =
                brand.seoTitle ?? "";

            form.querySelector("#SeoDescription").value =
                brand.seoDescription ?? "";

            form.querySelector("#SeoKeywords").value =
                brand.seoKeywords ?? "";

            if (isActiveInput) {
                isActiveInput.checked = normalizeBoolean(brand.isActive);
            }

            if (noIndexInput) {
                noIndexInput.checked = normalizeBoolean(brand.noIndex);
            }

            if (commentQuill) {
                commentQuill.root.innerHTML = brand.description ?? "";
            }

            const hasSeoData =
                !!(brand.seoTitle ||
                    brand.seoDescription ||
                    brand.seoKeywords ||
                    normalizeBoolean(brand.noIndex));

            setSeoVisibility(hasSeoData);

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

            const result = await response.json();

            if (response.status === 400 && result.errors) {
                displayValidationErrors(result.errors);
                return;
            }

            if (!response.ok || result.succeeded === false) {
                throw new Error(result.message || "Cannot save brand.");
            }

            showToast(result.message || "Brand saved successfully.");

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

    window.brandTable = $(tableElement).DataTable({
        processing: true,
        serverSide: true,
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
            {
                data: null,
                defaultContent: "",
                orderable: false,
                searchable: false,
                className: "control"
            },
            {
                data: "name",
                render: function (data) {
                    return `<span class="fw-medium">${escapeHtml(data)}</span>`;
                }
            },
            {
                data: "slug",
                render: function (data) {
                    return `<span>${escapeHtml(data)}</span>`;
                }
            },
            {
                data: "isActive",
                render: function (data) {
                    const active = normalizeBoolean(data);

                    return active
                        ? '<span class="badge bg-label-success">Active</span>'
                        : '<span class="badge bg-label-secondary">Inactive</span>';
                }
            },
            {
                data: "productCount",
                className: "text-center",
                render: function (data) {
                    return Number(data || 0).toLocaleString();
                }
            },
            {
                data: null,
                orderable: false,
                searchable: false,
                className: "text-center",
                render: function (data, type, row) {
                    const id = Number(row.id);

                    return `
                        <div class="d-inline-block text-nowrap">
                            <button type="button"
                                    class="btn btn-sm btn-icon"
                                    onclick="prepareEditBrand(${id})"
                                    title="Edit">
                                <i class="ti ti-edit"></i>
                            </button>

                            <button type="button"
                                    class="btn btn-sm btn-icon text-danger"
                                    onclick="deleteBrand(${id})"
                                    title="Delete">
                                <i class="ti ti-trash"></i>
                            </button>
                        </div>
                    `;
                }
            }
        ],

        order: [[1, "asc"]],

        pageLength: 10,

        lengthMenu: [5, 10, 20, 50, 70, 100],

        language: {
            processing: "Loading...",
            search: "",
            searchPlaceholder: "Search brand...",
            lengthMenu: "_MENU_",
            info: "Showing _START_ to _END_ of _TOTAL_ brands",
            infoEmpty: "No brands available",
            zeroRecords: "No matching brands found",
            emptyTable: "No brands available"
        },

        dom:
            '<"card-header d-flex flex-wrap pb-2"' +
            '<"me-5 ms-n2"f>' +
            '<"d-flex justify-content-start justify-content-md-end align-items-baseline"' +
            '<"dt-action-buttons d-flex align-items-start align-items-md-center justify-content-sm-center gap-4"l>' +
            '>' +
            '>t' +
            '<"row mx-2"' +
            '<"col-sm-12 col-md-6"i>' +
            '<"col-sm-12 col-md-6"p>' +
            '>'
    });
});
