
document.addEventListener("DOMContentLoaded", async function () {
    "use strict";

    const productForm = document.querySelector("#productForm");

    if (!productForm) return;

    let editor = null;
    let isSubmitting = false;
    let currentProduct = null;

    const $form = $(productForm);

    // =========================================================
    // PRODUCT ID
    // =========================================================

    const productId =
        productForm.dataset.productId ||
        productForm.querySelector("#Id")?.value ||
        document.querySelector("#ProductId")?.value ||
        getProductIdFromUrl();

    if (!productId) {
        Toast.error("Không xác định được sản phẩm cần cập nhật.");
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
    // INIT EDITOR
    // =========================================================

    try {
        editor = await ProductEditor.init({
            mode: "update",
            form: productForm
        });

        await loadProduct(productId);
    } catch (error) {
        console.error("Initialize update product error:", error);
        Toast.error("Không thể tải dữ liệu sản phẩm.");
        return;
    }

    // =========================================================
    // LOAD PRODUCT
    // =========================================================

    async function loadProduct(id) {
        try {
            setFormLoading(true);

            const response = await $.ajax({
                url: "/admin/product/get-update-product",
                type: "GET",
                data: { id: id }
            });

            if (!response?.success || !response.data) {
                throw new Error(
                    response?.message || "Không tìm thấy sản phẩm."
                );
            }

            currentProduct = normalizeProductData(response.data);

            // Editor chịu trách nhiệm khôi phục:
            // - Product images
            // - Tags
            // - Quill
            // - Options
            // - Variants
            // - Variant image groups
            // - Default variant
            // - SEO
            await editor.restore(currentProduct);

            // Các trường cơ bản của form.
            setBasicProductData(currentProduct);

            // Đảm bảo hidden Id luôn đúng.
            let idInput = productForm.querySelector("#Id");

            if (!idInput) {
                idInput = document.createElement("input");
                idInput.type = "hidden";
                idInput.id = "Id";
                idInput.name = "Id";
                productForm.appendChild(idInput);
            }

            idInput.value = String(id);
        } finally {
            setFormLoading(false);
        }
    }

    // =========================================================
    // NORMALIZE PRODUCT DATA
    // =========================================================

    function normalizeProductData(data) {
        const source = data || {};

        return {
            ...source,

            id: source.id ?? source.Id ?? productId,

            name: source.name ?? source.Name ?? "",
            slug: source.slug ?? source.Slug ?? "",
            sku: source.sku ?? source.Sku ?? source.SKU ?? "",

            description:
                source.description ??
                source.Description ??
                "",

            categoryId:
                source.categoryId ??
                source.CategoryId ??
                null,

            brandId:
                source.brandId ??
                source.BrandId ??
                null,

            selectedCollectionIds:
                source.selectedCollectionIds ??
                source.SelectedCollectionIds ??
                source.collectionIds ??
                source.CollectionIds ??
                [],

            tags: firstArray(source.tags, source.Tags),

            productImages: firstArray(
                source.productImages,
                source.ProductImages,
                source.images,
                source.Images
            ),

            options: firstArray(
                source.options,
                source.Options
            ),

            variants: firstArray(
                source.variants,
                source.Variants
            ),

            variantImages: firstArray(
                source.variantImages,
                source.VariantImages
            ),

            defaultVariant:
                source.defaultVariant ??
                source.DefaultVariant ??
                {},

            metaTitle:
                source.metaTitle ??
                source.MetaTitle ??
                "",

            metaDescription:
                source.metaDescription ??
                source.MetaDescription ??
                "",

            metaKeywords:
                source.metaKeywords ??
                source.MetaKeywords ??
                "",

            canonicalUrl:
                source.canonicalUrl ??
                source.CanonicalUrl ??
                "",

            noIndex:
                source.noIndex ??
                source.NoIndex ??
                false
        };
    }

    function firstArray(...values) {
        return values.find(Array.isArray) || [];
    }

    // =========================================================
    // SET BASIC PRODUCT DATA
    // =========================================================

    function setBasicProductData(product) {
        if (nameInput) {
            nameInput.value = product.name || "";
        }

        if (slugInput) {
            slugInput.value = product.slug || "";
        }

        if (skuInput) {
            skuInput.value = product.sku || "";
        }

        if (categoryInput && product.categoryId != null) {
            $(categoryInput)
                .val(String(product.categoryId))
                .trigger("change");
        }

        const brandInput = productForm.querySelector("#BrandId");

        if (brandInput && product.brandId != null) {
            $(brandInput)
                .val(String(product.brandId))
                .trigger("change");
        }

        const idInput = productForm.querySelector("#Id");

        if (idInput) {
            idInput.value = String(product.id);
        }
    }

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

        const formData = buildUpdateFormData(state, action);

        await sendUpdateRequest(formData);
    });

    // =========================================================
    // VALIDATION
    // =========================================================

    function validateProduct(state) {
        if (!Array.isArray(state.productImages) || state.productImages.length === 0) {
            return {
                valid: false,
                message: "Vui lòng giữ lại hoặc thêm ít nhất một hình ảnh sản phẩm.",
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

            // Update chấp nhận ảnh đã có Id hoặc ảnh mới.
            if (!hasExistingOrNewVariantImage(variant)) {
                return {
                    valid: false,
                    message: `Vui lòng giữ lại hoặc thêm hình ảnh cho biến thể thứ ${index + 1}.`,
                    target: row?.querySelector(".variant-image") ||
                        row?.querySelector("input[type='file']")
                };
            }
        }

        return null;
    }

    function hasExistingOrNewVariantImage(variant) {
        const image = variant?.image;

        if (!image) return false;

        return Boolean(
            image.id ||
            image.Id ||
            image.mediaId ||
            image.serverId ||
            image.file instanceof Blob
        );
    }

    // =========================================================
    // BUILD FORM DATA
    // =========================================================

    function buildUpdateFormData(state, action) {
        const formData = new FormData(productForm);
        console.log("PRODUCT IMAGE FORMDATA:");

        for (const [key, value] of formData.entries()) {
            if (/^productImages\[\d+\]/i.test(key)) {
                console.log(
                    key,
                    value instanceof File
                        ? `${value.name} (${value.size} bytes)`
                        : value
                );
            }
        }
        // -----------------------------------------------------
        // PRODUCT ID
        // -----------------------------------------------------

        formData.set("Id", String(productId));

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

            if (variant.id != null && variant.id !== "") {
                formData.set("DefaultVariant.Id", String(variant.id));
            }

            formData.set(
                "DefaultVariant.Sku",
                skuInput?.value.trim() || ""
            );

            formData.set(
                "DefaultVariant.Price",
                String(variant.price ?? 0)
            );

            formData.set(
                "DefaultVariant.Weight",
                String(variant.weight ?? 0)
            );

            formData.set(
                "DefaultVariant.Stock",
                String(variant.stock ?? 0)
            );
        }

        // -----------------------------------------------------
        // PRODUCT IMAGES
        // -----------------------------------------------------
        formData.delete("productImages");
        formData.delete("ProductImages");

        removeFormDataPrefix(formData, "productImages[");
        removeFormDataPrefix(formData, "ProductImages[");

        (state.productImages || []).forEach(function (image, index) {
            if (!image) return;

            const imageId =
                image.id ??
                image.Id ??
                image.mediaId ??
                null;

            if (imageId != null && imageId !== "") {
                formData.append(
                    `productImages[${index}].Id`,
                    String(imageId)
                );
            }

            if (image.file instanceof Blob) {
                formData.append(
                    `productImages[${index}].File`,
                    image.file,
                    image.file.name || `product-${index}.jpg`
                );
            }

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
                id: variant.id ?? variant.Id ?? null,
                options: variant.options || {},
                sku: String(variant.sku ?? "").trim(),
                price: Number(variant.price ?? 0),
                weight: Number(variant.weight ?? 0),
                stock: Number(variant.stock ?? 0),
                isDefault: Boolean(variant.isDefault),
                isActive: variant.isActive !== false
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

            if (!image) return;

            const imageId =
                image.id ??
                image.Id ??
                image.mediaId ??
                image.serverId ??
                null;

            if (imageId != null && imageId !== "") {
                formData.append(
                    `VariantImages[${index}].Id`,
                    String(imageId)
                );
            }

            formData.append(
                `VariantImages[${index}].Key`,
                entry.key
            );

            if (image.file instanceof Blob) {
                formData.append(
                    `VariantImages[${index}].File`,
                    image.file,
                    image.file.name || `variant-${index}.jpg`
                );
            }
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

    async function sendUpdateRequest(formData) {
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

            Toast.success(response.message || "Cập nhật sản phẩm thành công.");

            if (response.redirectUrl) {
                window.setTimeout(function () {
                    window.location.href = response.redirectUrl;
                }, 500);
            }
        } catch (error) {
            console.error("Update product error:", error);

            const response = error.responseJSON;

            if (response) {
                handleServerValidation(response);
            } else {
                Toast.error("Không thể cập nhật sản phẩm. Vui lòng thử lại.");
            }
        } finally {
            isSubmitting = false;
            setSubmitButtonsDisabled(false);
        }
    }

    // =========================================================
    // SHARED FORM HELPERS
    // Giữ đồng bộ với create-product.js.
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

    function setFormLoading(loading) {
        productForm.classList.toggle("is-loading", loading);

        if (loading) {
            productForm.setAttribute("aria-busy", "true");
        } else {
            productForm.removeAttribute("aria-busy");
        }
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
    // PRODUCT ID FROM URL
    // =========================================================

    function getProductIdFromUrl() {
        const matches = window.location.pathname.match(/(\d+)(?:\/)?$/);

        return matches ? matches[1] : null;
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
                title: "Hủy cập nhật sản phẩm?",
                text: "Các thay đổi hiện tại sẽ không được lưu.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Rời khỏi trang",
                cancelButtonText: "Tiếp tục chỉnh sửa"
            }).then(result => {
                if (result.isConfirmed) {
                    window.location.href = "/admin/product";
                }
            });

            return;
        }

        if (window.confirm("Hủy cập nhật sản phẩm?")) {
            window.location.href = "/admin/product";
        }
    });

    // =========================================================
    // ADD CATEGORY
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
