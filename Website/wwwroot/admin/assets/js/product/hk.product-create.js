document.addEventListener("DOMContentLoaded", async function () {
    "use strict";

    // =========================================================
    // CREATE PRODUCT
    // =========================================================

    const productForm = document.querySelector("#productForm");

    if (!productForm) {
        return;
    }

    // =========================================================
    // INITIALIZE PRODUCT EDITOR
    // =========================================================

    /*
     * ProductEditor chịu trách nhiệm:
     *
     * - Product Images FilePond
     * - Product Tags Tagify
     * - Category
     * - Attributes
     * - Cropper
     * - Product Options
     * - Variant generation
     * - Variant FilePond
     * - Variant Image Groups
     *
     * Create mode:
     *
     * - Không có product data
     * - Editor khởi tạo state rỗng
     */

    let editor;

    try {
        editor = await ProductEditor.init({
            mode: "create",
            form: productForm,
        });
    } catch (error) {
        console.error("ProductEditor initialization error:", error);

        Toast.error("Không thể khởi tạo trình chỉnh sửa sản phẩm.");

        return;
    }

    // =========================================================
    // ELEMENTS
    // =========================================================

    const nameInput = $("#Name");

    const slugInput = $("#Slug");

    const skuInput = $("#Sku");

    const metaTitle = $("#MetaTitle");
    const metaDescription = $("#MetaDescription");
    const metaKeywords = $("#MetaKeywords");
    const canonicalUrl = $("#CanonicalUrl");
    const noIndex = $("#NoIndex").is(":checked");

    $("CategoryId").select2({
        width: '100%'
    });

    // =========================================================
    // SUBMIT
    // =========================================================

    productForm.addEventListener("submit", async function (event) {
        event.preventDefault();

        const submitter = event.submitter;

        const submitAction =
            submitter?.dataset.action || "draft";

        await submitCreate(submitAction);
    });

    // =========================================================
    // SUBMIT CREATE
    // =========================================================


    async function submitCreate(submitAction) {
        clearValidationErrors(productForm);

        // =====================================================
        // GET EDITOR STATE
        // =====================================================

        const state = editor.getState();

        const productImages = state.productImages || [];
        const productTags = state.tags || [];
        const options = state.options || [];
        const variants = state.variants || [];
        const variantImageGroups =
            state.variantImageGroups || new Map();

        const hasVariants = options.length > 0;

        // =====================================================
        // BASIC DATA
        // =====================================================

        const name = nameInput.val()?.trim();
        const slug = slugInput.val()?.trim();
        const sku = skuInput.val()?.trim();

        // =====================================================
        // VALIDATE PRODUCT IMAGES
        // =====================================================

        if (productImages.length === 0) {
            showValidationError(
                "Images",
                "Thêm ít nhất 1 ảnh sản phẩm."
            );
            return;
        }

        // =====================================================
        // VALIDATE NAME
        // =====================================================

        if (!name) {
            showValidationError(
                "Name",
                "Tên không được để trống."
            );

            $("#Name").trigger("focus");
            return;
        }

        // =====================================================
        // VALIDATE SKU
        // =====================================================

        if (!sku) {
            showValidationError(
                "SKU",
                "SKU không được để trống."
            );

            skuInput.trigger("focus");
            return;
        }

        // =====================================================
        // VALIDATE SLUG
        // =====================================================

        if (!slug) {
            showValidationError(
                "Slug",
                "Đường dẫn không được để trống."
            );

            $("#Slug").trigger("focus");
            return;
        }

        // =====================================================
        // VALIDATE CATEGORY
        // =====================================================

        const categoryId = $("#CategoryId").val();

        if (!categoryId || categoryId === "0") {
            showValidationError(
                "CategoryId",
                "Vui lòng chọn danh mục sản phẩm."
            );

            $("#CategoryId").trigger("focus");
            return;
        }

        // =====================================================
        // VALIDATE PRICE / STOCK / WEIGHT
        // =====================================================

        if (hasVariants) {
            // =================================================
            // PRODUCT HAS VARIANTS
            // =================================================

            if (variants.length === 0) {
                Toast.warning(
                    "Vui lòng kiểm tra lại cấu hình biến thể sản phẩm."
                );
                return;
            }

            if (validateVariants(variants)) {
                return;
            }
        } else {
            // =================================================
            // PRODUCT WITHOUT VARIANTS
            // =================================================

            const defaultVariant = state.defaultVariant || {};

            // PRICE
            const price = defaultVariant.price;

            if (
                price === null ||
                price === undefined ||
                String(price).trim() === "" ||
                !Number.isFinite(Number(price)) ||
                Number(price) < 0
            ) {
                showDefaultVariantError(
                    "DefaultVariant.Price",
                    "Giá sản phẩm không được để trống hoặc không hợp lệ.",
                    "#variant-default-price"
                );
                return;
            }

            // STOCK
            const stock = defaultVariant.stock;

            if (
                stock === null ||
                stock === undefined ||
                String(stock).trim() === "" ||
                !Number.isInteger(Number(stock)) ||
                Number(stock) < 0
            ) {
                showDefaultVariantError(
                    "DefaultVariant.Stock",
                    "Số lượng tồn kho phải là số nguyên không âm.",
                    "#variant-default-stock"
                );
                return;
            }

            // WEIGHT
            const weight = defaultVariant.weight;

            if (
                weight === null ||
                weight === undefined ||
                String(weight).trim() === "" ||
                !Number.isFinite(Number(weight)) ||
                Number(weight) <= 0
            ) {
                showDefaultVariantError(
                    "DefaultVariant.Weight",
                    "Trọng lượng sản phẩm phải lớn hơn 0.",
                    "#variant-default-weight"
                );
                return;
            }
        }

        // =====================================================
        // BUILD FORM DATA
        // =====================================================

        const formData = buildFormData({
            options,
            variants,
            productImages,
            productTags,
            variantImageGroups,
            submitAction,
            description: state.description || "",
            defaultVariant: state.defaultVariant
        });

        // =====================================================
        // DEBUG
        // =====================================================

        console.log(
            "========== CREATE PRODUCT SUBMIT =========="
        );

        console.log({
            hasVariants,
            options,
            variants
        });

        for (const [key, value] of formData.entries()) {
            console.log(key, value);
        }

        // =====================================================
        // SUBMIT
        // =====================================================

        await sendCreateRequest(formData);


        // =====================================================
        // VALIDATION HELPERS
        // =====================================================

        function showValidationError(field, message) {
            Toast.warning(message);

            handleValidationErrors(
                {
                    responseJSON: {
                        errors: {
                            [field]: [message]
                        }
                    }
                },
                productForm
            );
        }

        function showDefaultVariantError(
            field,
            message,
            selector
        ) {
            showValidationError(field, message);

            $(selector).trigger("focus");
        }

        // =====================================================
        // VALIDATE VARIANTS
        // =====================================================

        function validateVariants(variants) {
            for (let index = 0; index < variants.length; index++) {
                const variant = variants[index];

                if (!variant) {
                    continue;
                }

                const variantNumber = index + 1;

                const row = findVariantTableRow(variant.key);

                // IMAGE
                const image = variant.image;

                const hasNewImage = Boolean(image?.file);

                if (!hasNewImage) {
                    Toast.warning(
                        `Variant #${variantNumber}: Vui lòng tải lên ít nhất 1 ảnh.`
                    );

                    focusVariantImage(row);
                    return true;
                }

                // PRICE
                if (
                    variant.price === null ||
                    variant.price === undefined ||
                    String(variant.price).trim() === "" ||
                    !Number.isFinite(Number(variant.price)) ||
                    Number(variant.price) < 0
                ) {
                    showVariantError(
                        index,
                        variantNumber,
                        "Price",
                        "Giá variant không được để trống hoặc không hợp lệ.",
                        row,
                        ".variant-price"
                    );

                    return true;
                }

                // WEIGHT
                if (
                    variant.weight === null ||
                    variant.weight === undefined ||
                    String(variant.weight).trim() === "" ||
                    !Number.isFinite(Number(variant.weight)) ||
                    Number(variant.weight) <= 0
                ) {
                    showVariantError(
                        index,
                        variantNumber,
                        "Weight",
                        "Trọng lượng variant phải lớn hơn 0.",
                        row,
                        ".variant-weight"
                    );

                    return true;
                }

                // STOCK
                if (
                    variant.stock === null ||
                    variant.stock === undefined ||
                    String(variant.stock).trim() === "" ||
                    !Number.isInteger(Number(variant.stock)) ||
                    Number(variant.stock) < 0
                ) {
                    showVariantError(
                        index,
                        variantNumber,
                        "Stock",
                        "Số lượng tồn kho phải là số nguyên không âm.",
                        row,
                        ".variant-stock"
                    );

                    return true;
                }

                // SKU
                if (
                    !variant.sku ||
                    String(variant.sku).trim() === ""
                ) {
                    showVariantError(
                        index,
                        variantNumber,
                        "SKU",
                        "SKU variant không được để trống.",
                        row,
                        ".variant-sku"
                    );

                    return true;
                }
            }

            return false;
        }

        // =====================================================
        // VARIANT VALIDATION ERROR
        // =====================================================

        function showVariantError(
            index,
            variantNumber,
            field,
            message,
            row,
            selector
        ) {
            Toast.warning(
                `Variant #${variantNumber}: ${message}`
            );

            handleValidationErrors(
                {
                    responseJSON: {
                        errors: {
                            [`Variants[${index}].${field}`]: [
                                message
                            ]
                        }
                    }
                },
                productForm
            );

            focusVariantInput(row, selector);
        }

        // =====================================================
        // FIND VARIANT TABLE ROW
        // =====================================================

        function findVariantTableRow(variantKey) {
            if (!variantKey) {
                return null;
            }

            const inputs = document.querySelectorAll(
                "[data-variant-key]"
            );

            for (const input of inputs) {
                if (
                    input.getAttribute("data-variant-key") ===
                    variantKey
                ) {
                    return input.closest("tr");
                }
            }

            return null;
        }

        // =====================================================
        // FOCUS VARIANT INPUT
        // =====================================================

        function focusVariantInput(row, selector) {
            if (!row) {
                return;
            }

            const input = row.querySelector(selector);

            if (!input) {
                return;
            }

            input.classList.add("is-invalid");

            input.focus();

            input.scrollIntoView({
                behavior: "smooth",
                block: "center"
            });

            setTimeout(function () {
                input.classList.remove("is-invalid");
            }, 3000);
        }

        // =====================================================
        // FOCUS VARIANT IMAGE
        // =====================================================

        function focusVariantImage(row) {
            if (!row) {
                return;
            }

            const container = row.querySelector(
                ".variant-filepond-container"
            );

            if (!container) {
                return;
            }

            container.classList.add(
                "border",
                "border-danger"
            );

            container.scrollIntoView({
                behavior: "smooth",
                block: "center"
            });

            setTimeout(function () {
                container.classList.remove(
                    "border",
                    "border-danger"
                );
            }, 3000);
        }
    }


    // =========================================================
    // BUILD FORM DATA
    // =========================================================
    function getProductTagsValue(tags = []) {
        if (!Array.isArray(tags)) {
            return [];
        }

        return tags
            .map(function (tag) {
                return String(
                    tag?.value ??
                    tag?.Value ??
                    tag
                ).trim();
            })
            .filter(Boolean);
    }
    function buildFormData({
        options,
        variants,
        productImages,
        productTags,
        variantImageGroups,
        submitAction,
        description,
        defaultVariant,
    }) {
        /*
         * Bắt đầu từ form hiện tại.
         *
         * Không cần tự append:
         *
         * Name
         * SKU
         * Slug
         * CategoryId
         * ...
         *
         * vì FormData(form) đã lấy chúng.
         */

        const formData = new FormData(productForm);

        // =====================================================
        // CATEGORY / BRAND
        // =====================================================

        const categorySelect = productForm.querySelector(
            '[name="CategoryId"]'
        );

        const brandSelect = productForm.querySelector(
            '[name="BrandId"]'
        );

        if (categorySelect) {
            formData.set("CategoryId", categorySelect.value || "0");
        }

        if (brandSelect) {
            formData.set("BrandId", brandSelect.value || "");
        }

        // =====================================================
        // COLLECTIONS
        // =====================================================

        const collectionSelect = productForm.querySelector(
            '[name="SelectedCollectionIds"]'
        );

        formData.delete("SelectedCollectionIds");

        if (collectionSelect) {
            Array.from(collectionSelect.selectedOptions).forEach(option => {
                if (option.value) {
                    formData.append(
                        "SelectedCollectionIds",
                        option.value
                    );
                }
            });
        }

        // =====================================================
        // DEFAULT VARIANT
        // =====================================================

        // Product SKU là nguồn duy nhất của technical default SKU.
        const productSku = skuInput.val()?.trim() || "";

        formData.set("DefaultVariant.Sku", productSku);

        const productMetaTitle = metaTitle.val()?.trim() || "";
        const productMetaDescription = metaDescription.val()?.trim() || "";
        const productMetaKeywords = metaKeywords.val()?.trim() || "";
        const productCanonicalUrl = canonicalUrl.val()?.trim() || "";
        formData.set("MetaTitle", productMetaTitle);
        formData.set("MetaDescription", productMetaDescription);
        formData.set("MetaKeywords", productMetaKeywords);
        formData.set("CanonicalUrl", productCanonicalUrl);
        formData.set("NoIndex", String(noIndex));
        // =====================================================
        // PRODUCT IMAGES
        // =====================================================

        /*
         * Xóa Images/ProductImages cũ nếu HTML form
         * có input file liên quan.
         */

        removeFormDataKeys(
            formData,
            [
                "Images",
                "ProductImages",
            ],
        );


        productImages.forEach(function (image, index) {
            if (!image?.file) {
                return;
            }

            formData.append(
                `ProductImages[${index}].File`,
                image.file,
                image.file.name,
            );

            formData.append(
                `ProductImages[${index}].DisplayOrder`,
                String(image.displayOrder ?? index),
            );

            formData.append(
                `ProductImages[${index}].IsPrimary`,
                String(
                    image.isPrimary ??
                    index === 0,
                ),
            );
        });

        // =====================================================
        // Add Tags
        // =====================================================
        const tagValues = (productTags || [])
            .map(tag => typeof tag === "string" ? tag : tag.value)
            .map(tag => String(tag).trim())
            .filter(Boolean);
        formData.set(
            "Tags",
            JSON.stringify(tagValues),
        );

        // =====================================================
        // REMOVE ASP.NET REPEATER OPTIONS
        // =====================================================

        removeFormDataKeysByPrefix(
            formData,
            "Options[",
        );

        // =====================================================
        // OPTIONS
        // =====================================================

        formData.set(
            "Options",
            JSON.stringify(options),
        );

        // =====================================================
        // VARIANTS
        // =====================================================

        formData.set(
            "Variants",
            JSON.stringify(
                variants.map(function (variant) {
                    return {
                        options:
                            variant.options || {},

                        price:
                            variant.price !== "" &&
                                variant.price !== null &&
                                variant.price !== undefined
                                ? Number(variant.price)
                                : null,
                        weight:
                            variant.weight !== "" &&
                                variant.weight !== null &&
                                variant.weight !== undefined
                                ? Number(variant.weight)
                                : null,
                        stock:
                            variant.stock !== "" &&
                                variant.stock !== null &&
                                variant.stock !== undefined
                                ? Number(variant.stock)
                                : 0,

                        sku:
                            variant.sku?.trim() ||
                            null,
                    };
                }),
            ),
        );

        // =====================================================
        // DESCRIPTION
        // =====================================================
        formData.set("Description", description || "");
        // =====================================================
        // VARIANT IMAGES
        // =====================================================

        removeFormDataKeysByPrefix(
            formData,
            "VariantImages[",
        );

        let imageIndex = 0;
        console.log(
            "===== SUBMIT VARIANT IMAGES =====",
        );

        console.log(
            "variantImageGroups:",
            variantImageGroups,
        );

        console.log(
            "variantImageGroups.size:",
            variantImageGroups.size,
        );
        variantImageGroups.forEach(function (group, key) {
            console.log(
                "GROUP:",
                key,
                group,
            );
            const image = group?.image;
            console.log(
                "IMAGE:",
                image,
            );

            console.log(
                "IMAGE FILE:",
                image?.file,
            );

            if (!image?.file) {
                console.warn(
                    "SKIP VARIANT IMAGE:",
                    key,
                );

                return;
            }

            formData.append(
                `VariantImages[${imageIndex}].Key`,
                key,
            );

            formData.append(
                `VariantImages[${imageIndex}].File`,
                image.file,
                image.name ||
                image.file.name,
            );

            imageIndex++;
        });
        console.log(
            "Variant image count:",
            imageIndex,
        );
        // =====================================================
        // ACTION
        // =====================================================

        formData.set(
            "Action",
            submitAction,
        );

        return formData;
    }

    // =========================================================
    // REMOVE FORM DATA KEYS
    // =========================================================

    function removeFormDataKeys(formData, keys) {
        for (const key of [...formData.keys()]) {
            if (keys.includes(key)) {
                formData.delete(key);
            }
        }
    }

    // =========================================================
    // REMOVE FORM DATA PREFIX
    // =========================================================

    function removeFormDataKeysByPrefix(
        formData,
        prefix,
    ) {
        for (const key of [...formData.keys()]) {
            if (key.startsWith(prefix)) {
                formData.delete(key);
            }
        }
    }

    // =========================================================
    // SEND CREATE REQUEST
    // =========================================================

    async function sendCreateRequest(formData) {
        const url = productForm.action;

        try {
            const response = await $.ajax({
                url: url,

                type: "POST",

                data: formData,

                processData: false,

                contentType: false,

                beforeSend: function () {
                    setSubmitButtonsDisabled(
                        true,
                    );
                },
            });

            if (response.success) {
                /*
                 * Giữ behavior hiện tại:
                 * redirect trước, Toast sau.
                 */

                window.location.href =
                    response.redirectUrl;

                setTimeout(function () {
                    Toast.success(
                        response.message,
                    );
                }, 500);

                return;
            }

            Toast.error(
                response.message ||
                "Không thể tạo sản phẩm.",
            );
        } catch (xhr) {
            console.error(
                "Create product error:",
                xhr,
            );
            //Toast.error(

            //    "Không thể tạo sản phẩm: " + xhr,
            //);
            /*
             * Validation error từ server.
             */

            if (
                xhr?.responseJSON?.errors
            ) {
                handleValidationErrors(
                    xhr,
                    productForm,
                );
            } else {
                Toast.error(xhr?.responseJSON?.message || "Không thể tạo sản phẩm.");
            }
        } finally {
            setSubmitButtonsDisabled(
                false,
            );
        }
    }

    // =========================================================
    // DISABLE SUBMIT BUTTONS
    // =========================================================

    function setSubmitButtonsDisabled(disabled) {
        const buttons = [
            "#btnPublish",
            "#btnSaveDraft",
            "#btnDiscard",
        ];

        buttons.forEach(function (selector) {
            const button =
                productForm.querySelector(
                    selector,
                );

            if (!button) {
                return;
            }

            button.disabled = disabled;
        });
    }

    // =========================================================
    // GENERATE SLUG
    // =========================================================

    const btnGenerateSlug =
        document.querySelector(
            "#btn-generate-slug",
        );

    btnGenerateSlug?.addEventListener(
        "click",
        async function (event) {
            event.preventDefault();

            const name =
                nameInput.val()?.trim();

            if (!name) {
                Toast.warning(
                    "Hãy nhập tên sản phẩm trước.",
                );

                nameInput.trigger("focus");

                return;
            }

            try {
                btnGenerateSlug.classList.add(
                    "disabled",
                );

                btnGenerateSlug.disabled = true;

                btnGenerateSlug.innerHTML =
                    "Generating...";

                const response =
                    await fetch(
                        `/admin/product/generate-slug-product?name=${encodeURIComponent(
                            name,
                        )}`,
                    );

                const result =
                    await response.json();

                if (
                    !response.ok ||
                    !result.success
                ) {
                    Toast.error(
                        result.message ||
                        "Unable to generate slug.",
                    );

                    return;
                }

                slugInput.val(
                    result.slug,
                );

                clearValidationErrors(
                    productForm,
                );
            } catch (error) {
                console.error(
                    "Generate slug error:",
                    error,
                );

                Toast.error(
                    "Unable to generate slug.",
                );
            } finally {
                btnGenerateSlug.classList.remove(
                    "disabled",
                );

                btnGenerateSlug.disabled = false;

                btnGenerateSlug.innerHTML =
                    '<i class="ti ti-wand me-1"></i> Generate Slug';
            }
        },
    );

    // =========================================================
    // CREATE CATEGORY
    // =========================================================

    $(document).on(
        "click",
        "#btn-add-category",
        function () {
            const element =
                document.getElementById(
                    "offcanvasCreateCategory",
                );

            if (!element) {
                console.error(
                    "#offcanvasCreateCategory not found",
                );

                return;
            }

            const offcanvas =
                bootstrap.Offcanvas.getOrCreateInstance(
                    element,
                );

            offcanvas.show();
        },
    );

    // =========================================================
    // DISCARD
    // =========================================================

    document
        .getElementById("btnDiscard")
        ?.addEventListener(
            "click",
            async function (event) {
                event.preventDefault();

                const result =
                    await Swal.fire({
                        title:
                            "Hủy tạo sản phẩm?",

                        text:
                            "Các thông tin bạn đã nhập sẽ bị mất.",

                        icon: "warning",

                        showCancelButton: true,

                        confirmButtonText:
                            "Xác nhận",

                        cancelButtonText:
                            "Hủy",

                        reverseButtons: true,
                    });

                if (!result.isConfirmed) {
                    return;
                }

                window.location.href = "/admin/product";
            },
        );
});