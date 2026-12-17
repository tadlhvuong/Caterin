
document.addEventListener("DOMContentLoaded", function () {
    "use strict";

    // =========================================================
    // ELEMENTS
    // =========================================================

    const form = document.querySelector("#form-create-collection");
    const tableElement = document.querySelector(".datatables-collection-list");

    if (!form || !tableElement) {
        return;
    }

    const offcanvasElement = document.querySelector("#offcanvasEcommerceCollectionList");
    const offcanvasTitle = document.querySelector("#collectionOffcanvasTitle");

    const nameInput = form.querySelector("#Name");
    const slugInput = form.querySelector("#Slug");
    const imageUrlInput = form.querySelector("#ImageUrl");

    const seoToggle = form.querySelector("#toggleSeoSettings");
    const seoContainer = form.querySelector("#seoSettingsContainer");

    const btnGenerateSlug = form.querySelector("#btn-generate-slug");
    const btnReset = form.querySelector("#btn-reset-collection");
    const btnSubmit = form.querySelector("#btn-submit-collection");

    const imagePreviewContainer = form.querySelector("#collection-image-preview-container");
    const imagePreview = form.querySelector("#collection-image-preview");

    // =========================================================
    // URLS
    // =========================================================

    const urls = {
        list: "/admin/product/get-collections",
        save: "/admin/product/edit-collection",
        delete: "/admin/product/delete-collection",
        detail: "/admin/product/get-collection/",
        generateSlug: "/admin/product/generate-slug-collection"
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
        }
    }

    function showError(message) {
        Swal.fire({
            icon: "error",
            title: "Error",
            text: message
        });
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
            btnSubmit.innerHTML = btnSubmit.dataset.originalText || "Save";
        }
    }

    function getOffcanvasInstance() {
        if (!offcanvasElement || typeof bootstrap === "undefined") {
            return null;
        }

        return bootstrap.Offcanvas.getOrCreateInstance(offcanvasElement);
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
    // IMAGE PREVIEW
    // =========================================================

    function updateImagePreview(url) {
        if (!imagePreviewContainer || !imagePreview) return;

        const value = (url || "").trim();

        if (!value) {
            imagePreview.src = "";
            imagePreviewContainer.style.display = "none";
            return;
        }

        imagePreview.src = value;
        imagePreviewContainer.style.display = "block";
    }

    if (imageUrlInput) {
        imageUrlInput.addEventListener("input", function () {
            updateImagePreview(this.value);
        });
    }

    if (imagePreview) {
        imagePreview.addEventListener("error", function () {
            imagePreviewContainer.style.display = "none";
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
            const message = Array.isArray(messages) ? messages[0] : messages;

            const input = form.querySelector(`[name="${CSS.escape(key)}"]`);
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
    // RESET FORM
    // =========================================================

    function resetCollectionForm() {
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

        updateImagePreview("");

        clearValidationErrors();

        if (btnSubmit) {
            btnSubmit.disabled = false;
            btnSubmit.innerHTML = "Save";
        }
    }

    if (btnReset) {
        btnReset.addEventListener("click", resetCollectionForm);
    }

    // =========================================================
    // CREATE COLLECTION
    // =========================================================

    window.prepareCreateCollection = function () {
        resetCollectionForm();

        if (offcanvasTitle) {
            offcanvasTitle.textContent = "Add Collection";
        }
    };

    // =========================================================
    // GENERATE SLUG
    // =========================================================

    async function generateSlug() {
        const name = nameInput?.value.trim();

        if (!name) {
            showToast("Please enter collection name first.", "warning");
            nameInput?.focus();
            return;
        }

        btnGenerateSlug.disabled = true;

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

            if (typeof slug !== "string" || !slug) {
                throw new Error("Invalid slug response.");
            }

            slugInput.value = slug;

        } catch (error) {
            showError(error.message);
        } finally {
            btnGenerateSlug.disabled = false;
        }
    }

    if (btnGenerateSlug) {
        btnGenerateSlug.addEventListener("click", generateSlug);
    }

    // =========================================================
    // GET COLLECTION DETAIL
    // =========================================================

    window.prepareEditCollection = async function (id) {
        if (!id || id <= 0) {
            showError("Invalid collection ID.");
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
                throw new Error(result.message || "Cannot load collection.");
            }

            const collection = result.data ?? result;

            resetCollectionForm();

            form.querySelector("#Id").value = collection.id ?? id;

            nameInput.value = collection.name ?? "";
            slugInput.value = collection.slug ?? "";

            imageUrlInput.value = collection.imageUrl ?? "";
            updateImagePreview(collection.imageUrl);

            form.querySelector("#SeoTitle").value =
                collection.seoTitle ?? "";

            form.querySelector("#SeoDescription").value =
                collection.seoDescription ?? "";

            form.querySelector("#SeoKeywords").value =
                collection.seoKeywords ?? "";

            form.querySelector("#IsActive").value =
                normalizeBoolean(collection.isActive) ? "true" : "false";

            form.querySelector("#NoIndex").checked =
                normalizeBoolean(collection.noIndex);

            if (commentQuill) {
                commentQuill.root.innerHTML = collection.description ?? "";
            }

            const hasSeoData =
                !!(collection.seoTitle ||
                    collection.seoDescription ||
                    collection.seoKeywords ||
                    normalizeBoolean(collection.noIndex));

            setSeoVisibility(hasSeoData);

            if (offcanvasTitle) {
                offcanvasTitle.textContent = "Edit Collection";
            }

            getOffcanvasInstance()?.show();

        } catch (error) {
            showError(error.message || "Cannot load collection.");
        }
    };

    // =========================================================
    // SAVE COLLECTION
    // =========================================================

    async function saveCollection() {
        clearValidationErrors();

        const formData = new FormData(form);

        if (commentQuill) {
            formData.set("Description", commentQuill.root.innerHTML);
        }

        formData.set(
            "NoIndex",
            form.querySelector("#NoIndex").checked ? "true" : "false"
        );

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
                throw new Error(result.message || "Cannot save collection.");
            }

            showToast(result.message || "Collection saved successfully.");

            getOffcanvasInstance()?.hide();

            resetCollectionForm();

            if (window.collectionTable) {
                window.collectionTable.ajax.reload(null, false);
            }

        } catch (error) {
            showError(error.message || "An error occurred while saving collection.");
        } finally {
            setButtonLoading(false);
        }
    }

    form.addEventListener("submit", function (event) {
        event.preventDefault();
        saveCollection();
    });

    // =========================================================
    // DELETE COLLECTION
    // =========================================================

    async function deleteCollection(id) {
        if (!id || id <= 0) return;

        const confirmed = await Swal.fire({
            title: "Delete collection?",
            text: "This collection will be removed from the list.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: "Yes, delete it",
            cancelButtonText: "Cancel",
            customClass: {
                confirmButton: "btn btn-danger me-2",
                cancelButton: "btn btn-label-secondary"
            },
            buttonsStyling: false
        });

        if (!confirmed.isConfirmed) return;

        try {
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
                throw new Error(result.message || "Cannot delete collection.");
            }

            showToast(result.message || "Collection deleted successfully.");

            if (window.collectionTable) {
                window.collectionTable.ajax.reload(null, false);
            }

        } catch (error) {
            showError(error.message || "An error occurred while deleting collection.");
        }
    }

    window.deleteCollection = deleteCollection;

    // =========================================================
    // DATATABLES
    // =========================================================

    if (typeof $ === "undefined" || !$.fn.DataTable) {
        console.error("DataTables is not loaded.");
        return;
    }

    window.collectionTable = $(tableElement).DataTable({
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
                console.error("Collection DataTable error:", xhr.responseText);
                showToast("Cannot load collections.", "error");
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
                                    onclick="prepareEditCollection(${id})"
                                    title="Edit">
                                <i class="ti ti-edit"></i>
                            </button>

                            <button type="button"
                                    class="btn btn-sm btn-icon text-danger"
                                    onclick="deleteCollection(${id})"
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
            searchPlaceholder: "Search collection...",
            lengthMenu: "_MENU_",
            info: "Showing _START_ to _END_ of _TOTAL_ collections",
            infoEmpty: "No collections available",
            zeroRecords: "No matching collections found",
            emptyTable: "No collections available"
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
