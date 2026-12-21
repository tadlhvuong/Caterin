
document.addEventListener("DOMContentLoaded", async function () {
    "use strict";

    const productForm = document.querySelector("#productForm");

    if (!productForm) return;

    let editor = null;
    let isSubmitting = false;

    const $form = $(productForm);

    // =========================================================
    // INIT PRODUCT EDITOR
    // =========================================================

    try {
        editor = await ProductEditor.init({
            mode: "create",
            form: productForm
        });
    } catch (error) {
        console.error("Initialize ProductEditor error:", error);
        Toast.error("Không thể khởi tạo giao diện sản phẩm.");
        return;
    }

    // =========================================================
    // FORM ELEMENTS
    // =========================================================

    const nameInput = productForm.querySelector("#Name");
    const slugInput = productForm.querySelector("#Slug");
    const skuInput = productForm.querySelector("#Sku");
    const categoryInput = productForm.querySelector("#CategoryId");

    const submitButtons = productForm.querySelectorAll(
        'button[type="submit"], input[type="submit"]'
    );

    // =========================================================
    // SUBMIT
    // =========================================================

    productForm.addEventListener("submit", async function (event) {
        event.preventDefault();

        if (isSubmitting) return;

        const submitter = event.submitter;
        const action = submitter?.dataset.action || "draft";

        const state = editor.getState();

        const validation = validateProduct(state);

        if (!validation.valid) {
            showValidationError(validation.message, validation.target);
            return;
        }

        const formData = buildCreateFormData(state, action);

        await sendCreateRequest(formData);
    });

    // =========================================================
    // VALIDATION
    // =========================================================

    function validateProduct(state) {
        if (!Array.isArray(state.productImages) || state.productImages.length === 0) {
            return {
                valid: false,
                message: "Vui lòng thêm ít nhất một hình ảnh sản phẩm.",
                target: "#productImages"
            };
        }

        if (!nameInput?.value.trim()) {
            return {
                valid: false,
                message: "Vui lòng nhập tên sản phẩm.",
                target: "#Name"
            };
        }

        if (!skuInput?.value.trim()) {
            return {
                valid: false,
                message: "Vui lòng nhập SKU sản phẩm.",
                target: "#Sku"
            };
        }

        if (!slugInput?.value.trim()) {
            return {
                valid: false,
                message: "Vui lòng nhập đường dẫn sản phẩm.",
                target: "#Slug"
            };
        }

        if (!categoryInput?.value || categoryInput.value === "0") {
            return {
                valid: false,
                message: "Vui lòng chọn danh mục sản phẩm.",
                target: "#CategoryId"
            };
        }

        const options = Array.isArray(state.options) ? state.options : [];
        const variants = Array.isArray(state.variants) ? state.variants : [];

        // Có options nghĩa là sản phẩm có biến thể.
        const hasVariants = options.length > 0;

        if (hasVariants) {
            if (variants.length === 0) {
                return {
                    valid: false,
                    message: "Vui lòng tạo ít nhất một biến thể.",
                    target: "#product-variants-table"
                };
            }

            const variantError = validateVariants(variants);

            if (variantError) {
                return variantError;
            }
        } else {
            const variant = state.defaultVariant || {};

            const price = Number(variant.price);
            const weight = Number(variant.weight);
            const stock = Number(variant.stock);

            if (!Number.isFinite(price) || price < 0) {
                return {
                    valid: false,
                    message: "Giá sản phẩm không hợp lệ.",
                    target: "#variant-default-price"
                };
            }

            if (!Number.isFinite(weight) || weight <= 0) {
                return {
                    valid: false,
                    message: "Trọng lượng sản phẩm phải lớn hơn 0.",
                    target: "#variant-default-weight"
                };
            }

            if (!Number.isInteger(stock) || stock < 0) {
                return {
                    valid: false,
                    message: "Số lượng tồn kho không hợp lệ.",
                    target: "#variant-default-stock"
                };
            }
        }

        return { valid: true };
    }

    function validateVariants(variants) {
        for (let index = 0; index < variants.length; index++) {
            const variant = variants[index] || {};
            const row = findVariantTableRow(index);

            const sku = String(variant.sku ?? "").trim();
            const price = Number(variant.price);
            const weight = Number(variant.weight);
            const stock = Number(variant.stock);

            if (!sku) {
                return {
                    valid: false,
                    message: `Vui lòng nhập SKU cho biến thể thứ ${index + 1}.`,
                    target: row?.querySelector('[data-field="sku"]') ||
                        row?.querySelector("input")
                };
            }

            if (!Number.isFinite(price) || price < 0) {
                return {
                    valid: false,
                    message: `Giá của biến thể thứ ${index + 1} không hợp lệ.`,
                    target: row?.querySelector('[data-field="price"]')
                };
            }

            if (!Number.isFinite(weight) || weight <= 0) {
                return {
                    valid: false,
                    message: `Trọng lượng của biến thể thứ ${index + 1} phải lớn hơn 0.`,
                    target: row?.querySelector('[data-field="weight"]')
                };
            }

            if (!Number.isInteger(stock) || stock < 0) {
                return {
                    valid: false,
                    message: `Tồn kho của biến thể thứ ${index + 1} không hợp lệ.`,
                    target: row?.querySelector('[data-field="stock"]')
                };
            }

            // Create chưa có ảnh lưu trên server.
            if (!variant.image?.file) {
                return {
                    valid: false,
                    message: `Vui lòng thêm hình ảnh cho biến thể thứ ${index + 1}.`,
                    target: row?.querySelector(".variant-image") ||
                        row?.querySelector("input[type='file']")
                };
            }
        }

        return null;
    }

    // =========================================================
    // BUILD FORM DATA
    // =========================================================

    function buildCreateFormData(state, action) {
        const formData = new FormData(productForm);

        // -----------------------------------------------------
        // BASIC FIELDS
        // -----------------------------------------------------

        formData.set("Name", nameInput?.value.trim() || "");
        formData.set("Slug", slugInput?.value.trim() || "");
        formData.set("Sku", skuInput?.value.trim() || "");

        formData.set("CategoryId", categoryInput?.value || "0");

        formData.set(
            "BrandId",
            productForm.querySelector("#BrandId")?.value || ""
        );

        formData.delete("SelectedCollectionIds");

        getSelectedCollectionIds().forEach(id => {
            formData.append("SelectedCollectionIds", String(Number(id)));
        });

        // -----------------------------------------------------
        // SEO
        // -----------------------------------------------------

        formData.set("MetaTitle", state.metaTitle || "");
        formData.set("MetaDescription", state.metaDescription || "");
        formData.set("MetaKeywords", state.metaKeywords || "");
        formData.set("CanonicalUrl", state.canonicalUrl || "");
        formData.set("NoIndex", String(Boolean(state.noIndex)));

        // -----------------------------------------------------
        // DEFAULT VARIANT
        // -----------------------------------------------------

        const hasVariants = Array.isArray(state.options) && state.options.length > 0;

        removeFormDataPrefix(formData, "DefaultVariant.");

        if (!hasVariants) {
            const variant = state.defaultVariant || {};

            formData.set("DefaultVariant.Sku", skuInput?.value.trim() || "");
            formData.set("DefaultVariant.Price", String(variant.price ?? 0));
            formData.set("DefaultVariant.Weight", String(variant.weight ?? 0));
            formData.set("DefaultVariant.Stock", String(variant.stock ?? 0));
        }

        // -----------------------------------------------------
        // PRODUCT IMAGES
        // -----------------------------------------------------
        formData.delete("productImages");
        formData.delete("ProductImages");

        removeFormDataPrefix(formData, "productImages[");
        removeFormDataPrefix(formData, "ProductImages[");

        (state.productImages || []).forEach(function (image, index) {
            if (!(image.file instanceof Blob)) return;

            formData.append(
                `productImages[${index}].File`,
                image.file,
                image.file.name || `product-${index}.jpg`
            );

            formData.append(
                `productImages[${index}].DisplayOrder`,
                String(image.displayOrder ?? index)
            );

            formData.append(
                `productImages[${index}].IsPrimary`,
                String(Boolean(image.isPrimary))
            );
        });

        // -----------------------------------------------------
        // TAGS
        // -----------------------------------------------------

        formData.set("Tags", JSON.stringify(normalizeTags(state.tags)));

        // -----------------------------------------------------
        // OPTIONS
        // -----------------------------------------------------

        removeFormDataPrefix(formData, "Options[");

        formData.set(
            "Options",
            JSON.stringify(Array.isArray(state.options) ? state.options : [])
        );

        // -----------------------------------------------------
        // VARIANTS
        // -----------------------------------------------------

        removeFormDataPrefix(formData, "Variants[");

        const variants = (state.variants || []).map(function (variant) {
            return {
                options: variant.options || {},
                sku: String(variant.sku ?? "").trim(),
                price: Number(variant.price ?? 0),
                weight: Number(variant.weight ?? 0),
                stock: Number(variant.stock ?? 0)
            };
        });

        formData.set("Variants", JSON.stringify(variants));

        // -----------------------------------------------------
        // DESCRIPTION
        // -----------------------------------------------------

        formData.set("Description", state.description || "");

        // -----------------------------------------------------
        // VARIANT IMAGES
        // -----------------------------------------------------

        removeFormDataPrefix(formData, "VariantImages[");

        getVariantImageEntries(state).forEach(function (entry, index) {
            const image = entry.image;

            if (!(image?.file instanceof Blob)) return;

            formData.append(
                `VariantImages[${index}].Key`,
                entry.key
            );

            formData.append(
                `VariantImages[${index}].File`,
                image.file,
                image.file.name || `variant-${index}.jpg`
            );
        });

        // -----------------------------------------------------
        // ACTION
        // -----------------------------------------------------

        formData.set("Action", action);

        return formData;
    }

    // =========================================================
    // AJAX
    // =========================================================

    async function sendCreateRequest(formData) {
        isSubmitting = true;
        setSubmitButtonsDisabled(true);

        try {
            const response = await $.ajax({
                url: productForm.action,
                type: "POST",
                data: formData,
                processData: false,
                contentType: false,
                headers: getRequestHeaders()
            });

            if (!response?.success) {
                handleServerValidation(response);
                return;
            }

            Toast.success(response.message || "Tạo sản phẩm thành công.");

            const redirectUrl = response.redirectUrl || "/admin/product";

            window.setTimeout(function () {
                window.location.href = redirectUrl;
            }, 500);
        } catch (error) {
            console.error("Create product error:", error);

            const response = error.responseJSON;

            if (response) {
                handleServerValidation(response);
            } else {
                Toast.error("Không thể tạo sản phẩm. Vui lòng thử lại.");
            }
        } finally {
            isSubmitting = false;
            setSubmitButtonsDisabled(false);
        }
    }

    // =========================================================
    // SHARED FORM HELPERS
    // Giữ đồng bộ các helper này với update-product.js.
    // =========================================================

    function normalizeTags(tags) {
        if (!Array.isArray(tags)) return [];

        return tags
            .map(function (tag) {
                if (typeof tag === "string") return tag.trim();
                return String(tag?.value ?? tag?.Value ?? "").trim();
            })
            .filter(Boolean);
    }

    function getSelectedCollectionIds() {
        const select = productForm.querySelector("#SelectedCollectionIds");

        if (!select) return [];

        return Array.from(select.selectedOptions)
            .map(option => option.value)
            .filter(Boolean);
    }

    function getVariantImageEntries(state) {
        const groups = state.variantImageGroups;

        if (groups instanceof Map) {
            return Array.from(groups.entries()).map(([key, group]) => ({
                key: String(group?.key ?? key),
                image: group?.image ?? group
            }));
        }

        if (Array.isArray(state.variantImages)) {
            return state.variantImages.map(item => ({
                key: String(item.key ?? item.Key ?? ""),
                image: item.image ?? item
            }));
        }

        return [];
    }

    function removeFormDataPrefix(formData, prefix) {
        const keys = [];

        for (const key of formData.keys()) {
            if (key.startsWith(prefix)) keys.push(key);
        }

        keys.forEach(key => formData.delete(key));
    }

    function getRequestHeaders() {
        const token = productForm.querySelector(
            'input[name="__RequestVerificationToken"]'
        )?.value;

        return token
            ? { RequestVerificationToken: token }
            : {};
    }

    function handleServerValidation(response) {
        const message = response?.message || "Dữ liệu sản phẩm không hợp lệ.";

        if (response?.errors && typeof response.errors === "object") {
            const messages = Object.values(response.errors)
                .flat()
                .filter(Boolean);

            Toast.error(messages.join("\n") || message);
            return;
        }

        Toast.error(message);
    }

    function showValidationError(message, target) {
        Toast.warning(message);

        const element = typeof target === "string"
            ? productForm.querySelector(target) || document.querySelector(target)
            : target;

        if (!element) return;

        element.scrollIntoView({
            behavior: "smooth",
            block: "center"
        });

        if (typeof element.focus === "function") {
            window.setTimeout(() => element.focus(), 250);
        }
    }

    function findVariantTableRow(index) {
        const table = productForm.querySelector("#product-variants-table");

        if (!table) return null;

        const rows = table.querySelectorAll("tbody tr");

        return rows[index] || null;
    }

    function setSubmitButtonsDisabled(disabled) {
        submitButtons.forEach(button => {
            button.disabled = disabled;
        });
    }

    // =========================================================
    // SLUG
    // =========================================================

    const generateSlugButton = productForm.querySelector(
        "#generateSlug, [data-generate-slug]"
    );

    generateSlugButton?.addEventListener("click", function (event) {
        event.preventDefault();

        const value = nameInput?.value.trim();

        if (!value || !slugInput) return;

        slugInput.value = slugify(value);
        slugInput.dispatchEvent(new Event("input", { bubbles: true }));
        slugInput.dispatchEvent(new Event("change", { bubbles: true }));
    });

    function slugify(value) {
        return String(value)
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .replace(/Đ/g, "D")
            .toLowerCase()
            .trim()
            .replace(/[^a-z0-9]+/g, "-")
            .replace(/^-+|-+$/g, "");
    }

    // =========================================================
    // DISCARD
    // =========================================================

    const discardButton = productForm.querySelector(
        "#discardProduct, [data-discard-product]"
    );

    discardButton?.addEventListener("click", function (event) {
        event.preventDefault();

        if (typeof Swal !== "undefined") {
            Swal.fire({
                title: "Hủy tạo sản phẩm?",
                text: "Các thay đổi hiện tại sẽ không được lưu.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Hủy sản phẩm",
                cancelButtonText: "Tiếp tục chỉnh sửa"
            }).then(result => {
                if (result.isConfirmed) {
                    window.location.href = "/admin/product";
                }
            });

            return;
        }

        if (window.confirm("Hủy tạo sản phẩm?")) {
            window.location.href = "/admin/product";
        }
    });

    // =========================================================
    // ADD CATEGORY
    // Giữ nguyên endpoint và form offcanvas đang dùng ở trang.
    // =========================================================

    $(document).on("submit", "#addCategoryForm", async function (event) {
        event.preventDefault();

        const categoryForm = this;
        const formData = new FormData(categoryForm);

        try {
            const result = await $.ajax({
                url: categoryForm.action,
                type: "POST",
                data: formData,
                processData: false,
                contentType: false,
                headers: getRequestHeaders()
            });

            if (!result?.success) {
                Toast.error(result?.message || "Không thể thêm danh mục.");
                return;
            }

            const category = result.data;

            if (category?.value !== undefined && category?.text) {
                const option = new Option(
                    category.text,
                    category.value,
                    true,
                    true
                );

                $("#CategoryId").append(option).trigger("change");
            }

            Toast.success(result.message || "Thêm danh mục thành công.");

            const offcanvasElement = document.querySelector("#addCategoryOffcanvas");

            if (offcanvasElement && window.bootstrap) {
                bootstrap.Offcanvas.getInstance(offcanvasElement)?.hide();
            }

            categoryForm.reset();
        } catch (error) {
            console.error("Add category error:", error);
            Toast.error(
                error.responseJSON?.message || "Không thể thêm danh mục."
            );
        }
    });
});
