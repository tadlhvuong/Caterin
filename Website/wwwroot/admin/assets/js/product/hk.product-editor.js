/**
 * ============================================================
 * PRODUCT EDITOR
 * ============================================================
 *
 * Dùng chung cho Create và Update Product.
 *
 * Trách nhiệm:
 * - Khởi tạo và quản lý UI của Product.
 * - Quản lý Product Images, Cropper, Tags, Quill.
 * - Quản lý Category, Brand, Collection, Attributes.
 * - Quản lý Options, Variants, Variant Images.
 * - Cung cấp state cho Create/Update submit riêng.
 *
 * Không xử lý:
 * - Submit Create / Update.
 * - Gọi API lưu sản phẩm.
 * - Redirect.
 * - Tự tải dữ liệu Product khi Update.
 *
 * API:
 * ProductEditor.init(config)
 * ProductEditor.restore(product)
 * ProductEditor.getState()
 * ProductEditor.destroy()
 *
 * ============================================================
 */

(function (window, $) {
    "use strict";

    if (!$) {
        throw new Error("ProductEditor requires jQuery.");
    }
    $("#btnDiscard").on("click", function () {
        window.location.href = "/admin/product";
    });
    const ProductEditor = (function () {

        // ========================================================
        // CONSTANTS
        // ========================================================

        const MAX_PRODUCT_IMAGES = 10;
        const MAX_IMAGE_SIZE = "5MB";

        const ACCEPTED_IMAGE_TYPES = [
            "image/jpeg",
            "image/png",
            "image/webp"
        ];

        // ========================================================
        // PRIVATE STATE
        // ========================================================

        let initialized = false;
        let mode = "create";
        let elements = {};

        let isRestoring = false;
        let isRestoringOptions = false;
        let isRestoringProductImages = false;
        let isSavingCrop = false;
        let cropTriggerElement = null;

        // ========================================================
        // PRODUCT IMAGES
        // ========================================================

        let productImagePond = null;
        let productImages = [];

        // FilePond ID -> Object URL
        const productImagePreviewUrls = new Map();
        // ========================================================
        // PRODUCT IMAGE SORTABLE
        // ========================================================

        let productImageSortable = null;

        // ========================================================
        // CROPPER
        // ========================================================

        let cropper = null;
        let currentCropFile = null;
        let cropObjectUrl = null;

        // ========================================================
        // PRODUCT TAGS
        // ========================================================

        let productTags = null;

        // ========================================================
        // QUILL
        // ========================================================

        let quill = null;

        // ========================================================
        // SELECT2
        // ========================================================

        const select2Elements = new Set();

        // ========================================================
        // ATTRIBUTES
        // ========================================================

        let attributesCache = [];
        let attributesLoaded = false;

        // ========================================================
        // OPTION REPEATER
        // ========================================================

        let optionRepeaterInitialized = false;

        // ========================================================
        // VARIANT DATATABLE
        // ========================================================

        let variantDataTable = null;

        // ========================================================
        // VARIANT FILEPOND
        // ========================================================

        /*
         * Key ví dụ:
         *
         * Color:Red
         * Color:Blue
         *
         * Mỗi nhóm option đầu tiên có một ảnh riêng.
         */

        const variantFilePonds = new Map();

        // ========================================================
        // VARIANT IMAGE GROUPS
        // ========================================================

        /*
         * Cấu trúc:
         *
         * Map {
         *   "Color:Red" => {
         *      image: {
         *          id,
         *          url,
         *          file,
         *          name,
         *          size,
         *          type,
         *          serverId
         *      }
         *   }
         * }
         */

        const variantImageGroups = new Map();

        // ========================================================
        // VARIANT STATE
        // ========================================================

        const productVariantState = {
            options: [],
            variants: []
        };

        // ========================================================
        // FILEPOND PLUGIN REGISTRATION
        // ========================================================

        let filePondPluginsRegistered = false;

        // ========================================================
        // ELEMENT NORMALIZATION
        // ========================================================

        function resolveElement(element, fallback, root = document) {
            if (element instanceof HTMLElement) {
                return element;
            }

            if (typeof element === "string" && element.trim()) {
                try {
                    return root.querySelector(element) ||
                        document.querySelector(element);
                } catch {
                    return null;
                }
            }

            if (fallback) {
                try {
                    return root.querySelector(fallback) ||
                        document.querySelector(fallback);
                } catch {
                    return null;
                }
            }

            return null;
        }

        function normalizeElements(source = {}) {
            const form =
                resolveElement(source.form, null) ||
                document.querySelector("#createProduct") ||
                document.querySelector("#updateProduct");

            const root = form || document;

            return {
                form,

                productImages: resolveElement(
                    source.productImages,
                    "#productImages",
                    root
                ),

                tags: resolveElement(
                    source.tags,
                    "#Tags",
                    root
                ),

                category: resolveElement(
                    source.category,
                    "#CategoryId",
                    root
                ),

                brand: resolveElement(
                    source.brand,
                    "#BrandId",
                    root
                ),

                collections: resolveElement(
                    source.collections,
                    "#SelectedCollectionIds",
                    root
                ),

                metaTitle: resolveElement(
                    source.metaTitle,
                    "#MetaTitle",
                    root
                ),

                metaDescription: resolveElement(
                    source.metaDescription,
                    "#MetaDescription",
                    root
                ),

                metaKeywords: resolveElement(
                    source.metaKeywords,
                    "#MetaKeywords",
                    root
                ),

                canonicalUrl: resolveElement(
                    source.canonicalUrl,
                    "#CanonicalUrl",
                    root
                ),

                noIndex: resolveElement(
                    source.noIndex,
                    "#NoIndex",
                    root
                ),

                optionsRepeater: resolveElement(
                    source.optionsRepeater,
                    ".form-repeater",
                    root
                ),

                variantsTable: resolveElement(
                    source.variantsTable,
                    "#product-variants-table",
                    root
                ),

                variantDefaultId: resolveElement(
                    source.variantDefaultId,
                    "#variant-default-id",
                    root
                ),

                variantDefaultSku: resolveElement(
                    source.variantDefaultSku,
                    "#variant-default-sku",
                    root
                ),

                variantDefaultPrice: resolveElement(
                    source.variantDefaultPrice,
                    "#variant-default-price",
                    root
                ),

                variantDefaultStock: resolveElement(
                    source.variantDefaultStock,
                    "#variant-default-stock",
                    root
                ),

                variantDefaultWeight: resolveElement(
                    source.variantDefaultWeight,
                    "#variant-default-weight",
                    root
                ),

                btnApplyAll: resolveElement(
                    source.btnApplyAll,
                    "#btn-apply-all",
                    root
                ),

                cropModal: resolveElement(source.cropModal, "#cropModal", root),
                cropImage: resolveElement(source.cropImage, "#cropImage", root),
                cropTitle: resolveElement(source.cropTitle, "#cropTitle", root),

                closeCrop: resolveElement(source.closeCrop, "#closeCrop", root),
                cancelCrop: resolveElement(source.cancelCrop, "#cancelCrop", root),
                saveCrop: resolveElement(source.saveCrop, "#saveCrop", root),

                rotateLeft: resolveElement(source.rotateLeft, "#rotateLeft", root),
                rotateRight: resolveElement(source.rotateRight, "#rotateRight", root),
                zoomIn: resolveElement(source.zoomIn, "#zoomIn", root),
                zoomOut: resolveElement(source.zoomOut, "#zoomOut", root),
                resetCrop: resolveElement(source.resetCrop, "#resetCrop", root),

                commentEditor: resolveElement(
                    source.commentEditor,
                    ".comment-editor",
                    root
                ),

                commentToolbar: resolveElement(
                    source.commentToolbar,
                    ".comment-toolbar",
                    root
                )
            };
        }

        // ========================================================
        // DATA NORMALIZATION
        // ========================================================

        function firstArray(...values) {
            return values.find(Array.isArray) || [];
        }

        function normalizeData(data = {}) {
            const defaultVariant =
                data.defaultVariant ??
                data.DefaultVariant ??
                {};

            return {
                id: data.id ?? data.Id ?? 0,

                categoryId:
                    data.categoryId ??
                    data.CategoryId ??
                    null,

                brandId:
                    data.brandId ??
                    data.BrandId ??
                    null,

                selectedCollectionIds:
                    data.selectedCollectionIds ??
                    data.SelectedCollectionIds ??
                    data.collectionIds ??
                    data.CollectionIds ??
                    [],

                tags: firstArray(
                    data.tags,
                    data.Tags
                ),

                productImages: firstArray(
                    data.productImages,
                    data.ProductImages,
                    data.images,
                    data.Images
                ),

                options: firstArray(
                    data.options,
                    data.Options
                ),

                variants: firstArray(
                    data.variants,
                    data.Variants
                ),

                variantImages: firstArray(
                    data.variantImages,
                    data.VariantImages
                ),

                defaultVariant: {
                    id:
                        defaultVariant.id ??
                        defaultVariant.Id ??
                        null,

                    sku:
                        defaultVariant.sku ??
                        defaultVariant.SKU ??
                        data.sku ??
                        data.Sku ??
                        "",

                    price:
                        defaultVariant.price ??
                        defaultVariant.Price ??
                        "",

                    weight:
                        defaultVariant.weight ??
                        defaultVariant.Weight ??
                        "",

                    stock:
                        defaultVariant.stock ??
                        defaultVariant.Stock ??
                        defaultVariant.availableQuantity ??
                        defaultVariant.AvailableQuantity ??
                        0,

                    isActive:
                        defaultVariant.isActive ??
                        defaultVariant.IsActive ??
                        true,

                    options:
                        defaultVariant.options ??
                        defaultVariant.Options ??
                        {}
                },

                description:
                    data.description ??
                    data.Description ??
                    "",

                metaTitle:
                    data.metaTitle ??
                    data.MetaTitle ??
                    "",

                metaDescription:
                    data.metaDescription ??
                    data.MetaDescription ??
                    "",

                metaKeywords:
                    data.metaKeywords ??
                    data.MetaKeywords ??
                    "",

                canonicalUrl:
                    data.canonicalUrl ??
                    data.CanonicalUrl ??
                    "",

                noIndex:
                    data.noIndex ??
                    data.NoIndex ??
                    false
            };
        }

        // ========================================================
        // FILEPOND PLUGINS
        // ========================================================

        function registerFilePondPlugins() {
            if (filePondPluginsRegistered) {
                return;
            }

            if (
                typeof FilePond === "undefined" ||
                typeof FilePond.registerPlugin !== "function"
            ) {
                throw new Error("FilePond chưa được tải.");
            }

            const plugins = [];

            if (typeof FilePondPluginFileValidateType !== "undefined") {
                plugins.push(FilePondPluginFileValidateType);
            }

            if (typeof FilePondPluginFileValidateSize !== "undefined") {
                plugins.push(FilePondPluginFileValidateSize);
            }

            if (typeof FilePondPluginImagePreview !== "undefined") {
                plugins.push(FilePondPluginImagePreview);
            }

            if (typeof FilePondPluginImageResize !== "undefined") {
                plugins.push(FilePondPluginImageResize);
            }

            if (typeof FilePondPluginImageTransform !== "undefined") {
                plugins.push(FilePondPluginImageTransform);
            }

            if (typeof FilePondPluginFileReorder !== "undefined") {
                plugins.push(FilePondPluginFileReorder);
            }

            if (plugins.length > 0) {
                FilePond.registerPlugin(...plugins);
            }

            filePondPluginsRegistered = true;
        }

        // ========================================================
        // INIT
        // ========================================================

        async function init(config = {}) {
            if (initialized) {
                destroy();
            }

            const {
                mode: requestedMode = "create",
                form = null,
                elements: customElements = {},
                data: initialData = {}
            } = config;

            mode = requestedMode === "update"
                ? "update"
                : "create";

            elements = normalizeElements({
                ...customElements,
                form: customElements.form || form
            });

            if (!elements.form) {
                throw new Error(
                    "Không tìm thấy Product form. Hãy truyền config.form."
                );
            }

            const data = normalizeData(initialData);

            registerFilePondPlugins();

            initializeFormSelect2();

            initializeProductTags(data.tags);

            await loadProductCategories(data.categoryId);
            await loadProductBrands(data.brandId);
            await loadProductCollections(data.selectedCollectionIds);
            await loadAttributes();

            initializeQuill();

            setSeoValues(data);

            initializeProductImageFilePond();

            bindCropperEvents();

            bindGenerateSlug();

            initializeOptionRepeater();

            initializeGlobalEvents();

            initialized = true;

            if (
                mode === "update" &&
                initialData &&
                Object.keys(initialData).length > 0
            ) {
                await restore(initialData);
            }

            return api;
        }

        // ========================================================
        // RESTORE
        // ========================================================

        async function restore(product = {}) {
            if (!initialized) {
                throw new Error(
                    "ProductEditor chưa được khởi tạo. Hãy gọi init() trước."
                );
            }

            const data = normalizeData(product);
            console.log("RESTORE");
            console.log(data);
            isRestoring = true;
            mode = "update";

            try {
                await loadProductCategories(data.categoryId);
                await loadProductBrands(data.brandId);
                await loadProductCollections(data.selectedCollectionIds);

                initializeProductTags(data.tags);

                setSeoValues(data);

                await restoreProductImages(data.productImages);

                await restoreProductData(mode, data);

            } finally {
                isRestoring = false;
            }

            return api;
        }

        // ========================================================
        // FORM SELECT2
        // ========================================================

        function initializeFormSelect2() {
            if (!elements.form || !$.fn.select2) {
                return;
            }

            $(elements.form)
                .find("select.select2")
                .not(".option-name")
                .each(function () {
                    const $select = $(this);

                    if ($select.hasClass("select2-hidden-accessible")) {
                        $select.select2("destroy");
                    }

                    $select.select2({
                        width: "100%",
                        allowClear: true
                    });

                    select2Elements.add(this);
                });
        }

        function destroyFormSelect2() {
            select2Elements.forEach(function (element) {
                try {
                    const $element = $(element);

                    if ($element.hasClass("select2-hidden-accessible")) {
                        $element.select2("destroy");
                    }
                } catch (error) {
                    console.warn("Destroy Select2 error:", error);
                }
            });

            select2Elements.clear();
        }

        // ========================================================
        // SEO
        // ========================================================

        function setSeoValues(data) {
            if (elements.metaTitle) {
                $(elements.metaTitle).val(data.metaTitle ?? "");
            }

            if (elements.metaDescription) {
                $(elements.metaDescription).val(data.metaDescription ?? "");
            }

            if (elements.metaKeywords) {
                $(elements.metaKeywords).val(data.metaKeywords ?? "");
            }

            if (elements.canonicalUrl) {
                $(elements.canonicalUrl).val(data.canonicalUrl ?? "");
            }

            if (elements.noIndex) {
                $(elements.noIndex).prop(
                    "checked",
                    Boolean(data.noIndex)
                );
            }

            initializeSEO();
        }

        function initializeSEO() {
            const form = elements.form;

            if (!form) {
                return;
            }

            const toggle = form.querySelector("#toggleSeoSettings");
            const container = form.querySelector("#seoSettingsContainer");

            if (!toggle || !container) {
                return;
            }

            const hasSeoData = Boolean(
                elements.metaTitle?.value?.trim() ||
                elements.metaDescription?.value?.trim() ||
                elements.metaKeywords?.value?.trim() ||
                elements.canonicalUrl?.value?.trim() ||
                elements.noIndex?.checked
            );

            toggle.checked = hasSeoData;
            container.classList.toggle("d-none", !hasSeoData);

            $(form)
                .off("change.productEditor", "#toggleSeoSettings")
                .on("change.productEditor", "#toggleSeoSettings", function () {
                    container.classList.toggle(
                        "d-none",
                        !this.checked
                    );
                });
        }

        // ========================================================
        // NEXT TICK
        // ========================================================

        function nextTick() {
            return new Promise(resolve => setTimeout(resolve, 0));
        }

        // ========================================================
        // HTML ESCAPE
        // ========================================================

        function escapeHtml(value) {
            const element = document.createElement("div");
            element.textContent = value ?? "";
            return element.innerHTML;
        }

        function escapeAttribute(value) {
            return escapeHtml(value);
        }
        // ========================================================
        // TAG NORMALIZATION
        // ========================================================

        function normalizeTagValues(values) {
            if (!Array.isArray(values)) {
                if (typeof values === "string") {
                    values = values
                        .split(",")
                        .map(value => value.trim())
                        .filter(Boolean);
                } else {
                    values = [];
                }
            }

            return values
                .map(item => {
                    if (typeof item === "string") {
                        return item.trim();
                    }

                    return String(
                        item?.value ??
                        item?.Value ??
                        item?.name ??
                        item?.Name ??
                        ""
                    ).trim();
                })
                .filter(Boolean);
        }

        // ========================================================
        // PRODUCT TAGS
        // ========================================================

        function initializeProductTags(values = []) {
            if (!elements.tags) {
                productTags = null;
                return;
            }

            const input = elements.tags;

            const normalizedValues = normalizeTagValues(values);

            // Destroy instance cũ nếu restore hoặc init lại.
            if (input._productTagify) {
                try {
                    input._productTagify.destroy();
                } catch (error) {
                    console.warn("Destroy Product Tagify error:", error);
                }

                input._productTagify = null;
            }

            if (typeof Tagify === "undefined") {
                console.warn("Tagify chưa được tải.");
                return;
            }

            input.value = "";

            productTags = new Tagify(input, {
                whitelist: [],
                dropdown: {
                    enabled: 0,
                    maxItems: 20
                },
                originalInputValueFormat: tags =>
                    tags.map(tag => tag.value).join(",")
            });

            input._productTagify = productTags;

            if (normalizedValues.length) {
                productTags.addTags(normalizedValues);
            }

            productTags.on("change", function () {
                syncProductTags();
            });
        }

        function syncProductTags() {
            if (!productTags) {
                return [];
            }

            return productTags.value
                .map(item => String(item.value ?? "").trim())
                .filter(Boolean);
        }

        function getProductTagsValue() {
            return syncProductTags();
        }

        function getTags() {
            return syncProductTags();
        }

        // ========================================================
        // CATEGORIES
        // ========================================================

        async function loadProductCategories(selectedId = null) {
            if (!elements.category) return;

            const $select = $(elements.category);

            try {
                $select.prop("disabled", true);

                const response = await fetch(
                    "/admin/product/get-create-product-categories"
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Unable to load categories."
                    );
                }

                $select.empty();

                (Array.isArray(result.data) ? result.data : [])
                    .forEach(item => {
                        $select.append(
                            new Option(item.text, item.value)
                        );
                    });

                $select.val(
                    selectedId !== null &&
                        selectedId !== undefined &&
                        String(selectedId) !== ""
                        ? String(selectedId)
                        : "0"
                );

                $select.trigger("change");

            } catch (error) {
                console.error("Load categories error:", error);
                Toast.error("Unable to load categories.");

            } finally {
                $select.prop("disabled", false);
            }
        }

        // ========================================================
        // BRANDS
        // ========================================================

        async function loadProductBrands(selectedId = null) {
            if (!elements.brand) return;

            const $select = $(elements.brand);

            try {
                $select.prop("disabled", true);

                const response = await fetch(
                    "/admin/product/get-create-product-brands"
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Unable to load brands."
                    );
                }

                $select.empty();

                (Array.isArray(result.data) ? result.data : [])
                    .forEach(item => {
                        $select.append(
                            new Option(item.text, item.value)
                        );
                    });

                $select.val(
                    selectedId !== null &&
                        selectedId !== undefined
                        ? String(selectedId)
                        : ""
                );

                $select.trigger("change");

            } catch (error) {
                console.error("Load brands error:", error);
                Toast.error("Unable to load brands.");

            } finally {
                $select.prop("disabled", false);
            }
        }

        // ========================================================
        // COLLECTIONS
        // ========================================================

        async function loadProductCollections(selectedIds = []) {
            if (!elements.collections) return;

            const $select = $(elements.collections);

            try {
                $select.prop("disabled", true);

                const response = await fetch(
                    "/admin/product/get-create-product-collections"
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Unable to load collections."
                    );
                }

                $select.empty();

                (Array.isArray(result.data) ? result.data : [])
                    .forEach(item => {
                        $select.append(
                            new Option(item.text, item.value)
                        );
                    });

                const ids = Array.isArray(selectedIds)
                    ? selectedIds.map(String)
                    : [];

                $select.val(ids).trigger("change");

            } catch (error) {
                console.error("Load collections error:", error);
                Toast.error("Unable to load collections.");

            } finally {
                $select.prop("disabled", false);
            }
        }

        // ========================================================
        // ATTRIBUTES
        // ========================================================

        async function loadAttributes() {
            if (attributesLoaded) {
                return attributesCache;
            }

            try {
                const response = await fetch(
                    "/admin/product/get-create-attributes"
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Unable to load attributes."
                    );
                }

                attributesCache = Array.isArray(result.data)
                    ? result.data
                    : [];

                attributesLoaded = true;

                return attributesCache;

            } catch (error) {
                console.error("Load attributes error:", error);
                Toast.error("Unable to load attributes.");

                return [];
            }
        }

        function findAttributeCodeByName(name) {
            const normalized = String(name ?? "")
                .trim()
                .toLocaleLowerCase();

            if (!normalized) return "";

            const attribute = attributesCache.find(item => {
                const text = String(item.text ?? "")
                    .trim()
                    .toLocaleLowerCase();

                const value = String(item.value ?? "")
                    .trim()
                    .toLocaleLowerCase();

                return text === normalized || value === normalized;
            });

            return attribute
                ? String(attribute.value ?? "")
                : "";
        }

        function initializeAttributeSelect2($select) {
            if (!$select?.length || !$.fn.select2) return;

            if ($select.hasClass("select2-hidden-accessible")) {
                $select.select2("destroy");
            }

            $select.select2({
                width: "100%",
                placeholder: $select.data("placeholder") || "Chọn phân loại",
                allowClear: true,
                language: "vi"
            });
        }

        function populateAttributeSelect($select, selectedCode = "") {
            if (!$select?.length) return;

            $select.empty();

            $select.append(
                new Option("Chọn phân loại", "", false, false)
            );

            attributesCache.forEach(item => {
                const option = new Option(
                    item.text,
                    item.value,
                    false,
                    String(item.value) === String(selectedCode)
                );

                $select.append(option);
            });

            initializeAttributeSelect2($select);

            $select.val(String(selectedCode ?? "")).trigger("change");
        }

        // ========================================================
        // QUILL
        // ========================================================

        function initializeQuill() {
            if (quill) {
                return quill;
            }

            if (
                typeof Quill === "undefined" ||
                !elements.commentEditor
            ) {
                return null;
            }

            const toolbar = elements.commentToolbar;

            const options = {
                theme: "snow"
            };

            if (toolbar) {
                options.modules = {
                    toolbar: toolbar
                };
            }

            quill = new Quill(
                elements.commentEditor,
                options
            );

            return quill;
        }

        function getQuillHtml() {
            if (!quill) {
                return "";
            }

            const html = quill.root.innerHTML;

            if (
                html === "<p><br></p>" ||
                html === "<div><br></div>"
            ) {
                return "";
            }

            return html;
        }

        function setQuillHtml(html) {
            if (!quill) {
                return;
            }

            quill.root.innerHTML = html ?? "";
        }

        // ========================================================
        // UPLOAD URL
        // ========================================================

        function resolveUploadUrl(source) {
            if (!source) {
                return "";
            }

            const value = String(source).trim();

            if (!value) {
                return "";
            }

            // URL tuyệt đối: giữ nguyên.
            if (/^https?:\/\//i.test(value)) {
                return value;
            }

            // URL đã có /uploads: không thêm lần nữa.
            if (value.startsWith("/uploads/")) {
                return new URL(
                    value,
                    window.location.origin
                ).href;
            }

            // Backend lưu đường dẫn bắt đầu bằng /products/...
            const normalized = value.startsWith("/")
                ? value
                : `/${value}`;

            return new URL(
                `/uploads${normalized}`,
                window.location.origin
            ).href;
        }

        // ========================================================
        // PRODUCT IMAGE HELPERS
        // ========================================================

        function getProductImageGrid() {
            return elements.form?.querySelector("#product-image-grid") ||
                document.querySelector("#product-image-grid");
        }

        function getProductImageAddButton() {
            return elements.form?.querySelector("#product-image-add") ||
                document.querySelector("#product-image-add");
        }

        function getProductImageByPondId(fileId) {
            return productImages.find(item =>
                item.filePondId === fileId
            ) || null;
        }

        function getProductImagePreviewUrl(fileItem) {
            if (!(fileItem?.file instanceof Blob)) {
                console.warn(
                    "Invalid preview file:",
                    fileItem
                );

                return "";
            }

            const cached = productImagePreviewUrls.get(fileItem.id);

            if (cached) {
                return cached;
            }

            const url = URL.createObjectURL(fileItem.file);

            productImagePreviewUrls.set(fileItem.id, url);

            return url;
        }

        function revokeProductImagePreviewUrl(fileId) {
            const url = productImagePreviewUrls.get(fileId);

            if (!url) {
                return;
            }

            URL.revokeObjectURL(url);
            productImagePreviewUrls.delete(fileId);
        }

        function revokeAllProductImagePreviewUrls() {
            productImagePreviewUrls.forEach(url => {
                URL.revokeObjectURL(url);
            });

            productImagePreviewUrls.clear();
        }

        // ========================================================
        // INITIALIZE PRODUCT IMAGE FILEPOND
        // ========================================================

        function initializeProductImageFilePond() {
            if (!elements.productImages) {
                console.warn("Không tìm thấy input #productImages.");
                return;
            }

            if (typeof FilePond === "undefined") {
                console.error("FilePond chưa được tải.");
                return;
            }

            if (productImagePond) {
                const observer =
                    productImagePond.element?._productPreviewObserver;

                observer?.disconnect();
                productImagePond.destroy();
                productImagePond = null;
            }

            productImages = [];

            productImagePond = FilePond.create(
                elements.productImages,
                {
                    allowMultiple: true,
                    allowReorder: true,
                    allowReplaceItem: true,

                    allowProcess: false,
                    instantUpload: false,

                    maxFiles: MAX_PRODUCT_IMAGES,
                    maxFileSize: MAX_IMAGE_SIZE,
                    acceptedFileTypes: ACCEPTED_IMAGE_TYPES,

                    allowImagePreview: false,

                    allowImageTransform: false,
                    allowImageResize: false,

                    labelIdle: "",
                    credits: false,

                    server: {
                        load: function (source, load, error) {
                            const url = resolveUploadUrl(source);

                            if (!url) {
                                error("Invalid image URL.");
                                return;
                            }

                            fetch(url)
                                .then(response => {
                                    if (!response.ok) {
                                        throw new Error(`HTTP ${response.status}`);
                                    }

                                    return response.blob();
                                })
                                .then(blob => load(blob))
                                .catch(err => {
                                    console.error(
                                        "Load product image error:",
                                        err
                                    );

                                    error(err.message);
                                });
                        }
                    }
                }
            );

            bindProductImageEvents();
            bindProductImageGridEvents();

            renderProductImageGrid();
            initializeProductImageSortable();
        }

        // ========================================================
        // RESTORE PRODUCT IMAGES
        // ========================================================

        async function restoreProductImages(images = []) {
            if (!productImagePond) {
                return;
            }

            if (!Array.isArray(images)) {
                images = [];
            }

            isRestoringProductImages = true;

            const grid = getProductImageGrid();

            grid?.classList.add("is-restoring");

            try {
                // ------------------------------------------------
                // REMOVE CURRENT FILES
                // ------------------------------------------------

                const currentFiles = productImagePond.getFiles();

                await Promise.all(
                    currentFiles.map(async file => {
                        revokeProductImagePreviewUrl(file.id);

                        try {
                            await productImagePond.removeFile(file.id);
                        } catch (error) {
                            console.warn(
                                "Remove old product image error:",
                                error
                            );
                        }
                    })
                );

                productImages = [];

                // ------------------------------------------------
                // SORT SERVER IMAGES
                // ------------------------------------------------

                const orderedImages = [...images].sort((a, b) => {
                    const orderA = Number(
                        a.displayOrder ?? a.DisplayOrder ?? 0
                    );

                    const orderB = Number(
                        b.displayOrder ?? b.DisplayOrder ?? 0
                    );

                    return orderA - orderB;
                });

                // ------------------------------------------------
                // ADD ALL FILES CONCURRENTLY
                // ------------------------------------------------

                const results = await Promise.all(
                    orderedImages.map(async (image, index) => {
                        const url =
                            image.url ??
                            image.Url ??
                            image.path ??
                            image.Path ??
                            "";

                        if (!url) {
                            return null;
                        }

                        try {
                            const fileItem = await productImagePond.addFile(
                                url,
                                {
                                    type: "local",
                                    metadata: {
                                        mediaId:
                                            image.id ??
                                            image.Id ??
                                            null,

                                        url,

                                        displayOrder: Number(
                                            image.displayOrder ??
                                            image.DisplayOrder ??
                                            index
                                        ),

                                        isPrimary: Boolean(
                                            image.isPrimary ??
                                            image.IsPrimary ??
                                            false
                                        ),

                                        isExisting: true
                                    }
                                }
                            );

                            if (!fileItem) {
                                return null;
                            }

                            return {
                                id: image.id ?? image.Id ?? null,

                                filePondId: fileItem.id,

                                file: null,

                                url,

                                name:
                                    image.name ??
                                    image.Name ??
                                    fileItem.filename ??
                                    "",

                                size:
                                    image.size ??
                                    image.Size ??
                                    0,

                                type:
                                    image.type ??
                                    image.Type ??
                                    image.contentType ??
                                    image.ContentType ??
                                    "image/*",

                                displayOrder: Number(
                                    image.displayOrder ??
                                    image.DisplayOrder ??
                                    index
                                ),

                                isPrimary: Boolean(
                                    image.isPrimary ??
                                    image.IsPrimary ??
                                    false
                                ),

                                isExisting: true,

                                serverId: null
                            };

                        } catch (error) {
                            console.error(
                                "Restore product image failed:",
                                { url, error }
                            );

                            return null;
                        }
                    })
                );

                // ------------------------------------------------
                // UPDATE STATE ONCE
                // ------------------------------------------------

                productImages = results.filter(Boolean);

                reindexProductImages();

            } catch (error) {
                console.error("Restore product images error:", error);
                throw error;

            } finally {
                isRestoringProductImages = false;

                grid?.classList.remove("is-restoring");

                // Render một lần sau khi tất cả file hoàn tất.
                renderProductImageGrid();
            }
        }

        // ========================================================
        // PRODUCT IMAGE EVENTS
        // ========================================================

        function bindProductImageEvents() {
            if (!productImagePond) {
                return;
            }
            productImagePond.on("addfilestart", function (fileItem) {
                if (!fileItem) {
                    return;
                }

                // Tạo ngay một tile loading cho đúng file vừa chọn.
                createPendingProductImageTile(fileItem);
            });
            
            // ----------------------------------------------------
            // ADD FILE
            // ----------------------------------------------------

            productImagePond.on("addfile", function (error, fileItem) {
                if (error) {
                    handleProductImageError(error, fileItem);
                    return;
                }

                if (!fileItem) {
                    return;
                }

                // Restore sẽ tự xây dựng productImages sau Promise.all.
                if (isRestoringProductImages) {
                    return;
                }

                const metadata = fileItem.getMetadata?.() || {};

                const existing = getProductImageByPondId(fileItem.id);

                if (existing) {
                    renderProductImageGrid();
                    return;
                }

                const isExisting = metadata.isExisting === true;

                productImages.push({
                    id: metadata.mediaId ?? null,
                    filePondId: fileItem.id,

                    file: isExisting ? null : fileItem.file,
                    url: isExisting ? metadata.url ?? null : null,

                    name:
                        fileItem.filename ??
                        fileItem.file?.name ??
                        "",

                    size:
                        fileItem.fileSize ??
                        fileItem.file?.size ??
                        0,

                    type:
                        fileItem.fileType ??
                        fileItem.file?.type ??
                        "image/*",

                    displayOrder: productImages.length,
                    isPrimary: false,

                    isExisting,
                    serverId: fileItem.serverId ?? null
                });

                reindexProductImages();
                renderProductImageGrid();
            });

            // ----------------------------------------------------
            // REMOVE FILE
            // ----------------------------------------------------

            productImagePond.on("removefile", function (error, fileItem) {
                if (error || !fileItem) {
                    return;
                }

                if (
                    isSavingCrop &&
                    currentCropFile &&
                    currentCropFile.id === fileItem.id
                ) {
                    return;
                }

                revokeProductImagePreviewUrl(fileItem.id);

                productImages = productImages.filter(item =>
                    item.filePondId !== fileItem.id
                );

                reindexProductImages();
                renderProductImageGrid();
            });

            // ----------------------------------------------------
            // UPDATE FILES
            // ----------------------------------------------------

            productImagePond.on("updatefiles", function () {
                renderProductImageGrid();
            });

            // ----------------------------------------------------
            // REORDER FILES
            // ----------------------------------------------------

            productImagePond.on("reorderfiles", function (files) {
                syncProductImageOrder();
                renderProductImageGrid();
            });

            // ----------------------------------------------------
            // WARNING
            // ----------------------------------------------------

            productImagePond.on("warning", function (error) {
                if (!error) {
                    return;
                }

                if (
                    String(error.body ?? "")
                        .toLowerCase()
                        .includes("max files")
                ) {
                    Toast.warning(
                        "Bạn chỉ được tải lên tối đa 10 ảnh."
                    );
                }
            });
        }

        function createPendingProductImageTile(fileItem) {
            const grid = getProductImageGrid();
            const addButton = getProductImageAddButton();

            if (!grid || !addButton) {
                return;
            }

            // Không tạo trùng tile.
            let item = grid.querySelector(
                `.product-image-item[data-file-id="${fileItem.id}"]`
            );

            if (item) {
                return;
            }

            item = document.createElement("div");
            item.className = "product-image-item";
            item.dataset.fileId = fileItem.id;
            item.draggable = false;

            const preview = document.createElement("div");
            preview.className = "product-image-preview";

            const loading = document.createElement("div");
            loading.className = "product-image-loading";
            loading.innerHTML =
                '<span class="product-image-spinner"></span>';

            item.append(preview, loading);

            grid.insertBefore(item, addButton);
        }
        // ========================================================
        // PRODUCT IMAGE ERROR
        // ========================================================

        function handleProductImageError(error, fileItem) {
            console.error("Product image error:", error);

            const filename =
                fileItem?.filename ??
                fileItem?.file?.name ??
                "Ảnh";

            if (error?.code === "file-too-large") {
                Toast.error(`${filename}: Ảnh vượt quá 5MB.`);
                return;
            }

            if (error?.code === "file-invalid-type") {
                Toast.error(
                    `${filename}: Chỉ chấp nhận JPG, PNG hoặc WEBP.`
                );
                return;
            }

            Toast.error(`${filename}: Không thể thêm ảnh.`);
        }

        // ========================================================
        // SYNC PRODUCT IMAGE ORDER
        // ========================================================

        function syncProductImageOrder() {
            if (!productImagePond) {
                return;
            }

            const files = productImagePond.getFiles();

            const imageMap = new Map(
                productImages.map(image => [
                    image.filePondId,
                    image
                ])
            );

            // FilePond là nguồn thứ tự duy nhất.
            productImages = files
                .map((file, index) => {
                    const image = imageMap.get(file.id);

                    if (!image) {
                        return null;
                    }

                    return {
                        ...image,
                        displayOrder: index,
                        isPrimary: index === 0
                    };
                })
                .filter(Boolean);
        }

        function reindexProductImages() {
            productImages = productImages.map((image, index) => ({
                ...image,
                displayOrder: index,
                isPrimary: index === 0
            }));
        }

        // ========================================================
        // RENDER PRODUCT IMAGE GRID
        // ========================================================

        function renderProductImageGrid() {
            if (!productImagePond) {
                return;
            }

            const grid = getProductImageGrid();
            const addButton = getProductImageAddButton();

            if (!grid || !addButton) {
                return;
            }

            const files = productImagePond.getFiles();

            const images = [...productImages].sort((a, b) => {
                // Ảnh chính luôn được ưu tiên hiển thị đầu tiên.
                if (a.isPrimary !== b.isPrimary) {
                    return a.isPrimary ? -1 : 1;
                }

                return Number(a.displayOrder ?? 0) -
                    Number(b.displayOrder ?? 0);
            });

            const fileMap = new Map(
                files.map(file => [file.id, file])
            );

            const imageMap = new Map(
                images.map(image => [image.filePondId, image])
            );

            // ----------------------------------------------------
            // REMOVE ITEMS NO LONGER EXIST
            // ----------------------------------------------------

            grid.querySelectorAll(".product-image-item").forEach(item => {
                const fileId = item.dataset.fileId;

                if (!fileMap.has(fileId) || !imageMap.has(fileId)) {
                    item.remove();
                }
            });

            // ----------------------------------------------------
            // RENDER / UPDATE ITEMS
            // ----------------------------------------------------

            images.forEach(function (image) {
                const file = fileMap.get(image.filePondId);

                if (!file) {
                    return;
                }

                const fileId = file.id;

                const imageName =
                    image.name ||
                    file.filename ||
                    file.file?.name ||
                    "Ảnh sản phẩm";

                // ------------------------------------------------
                // FIND EXISTING ITEM
                // ------------------------------------------------

                let item = grid.querySelector(
                    `.product-image-item[data-file-id="${fileId}"]`
                );

                const isNewItem = !item;

                if (!item) {
                    item = document.createElement("div");
                    item.className = "product-image-item";
                    item.dataset.fileId = fileId;
                    item.draggable = true;
                }

                // ------------------------------------------------
                // PRIMARY STATE
                // ------------------------------------------------

                item.classList.toggle(
                    "is-primary",
                    Boolean(image.isPrimary)
                );

                // ------------------------------------------------
                // PREVIEW CONTAINER
                // ------------------------------------------------

                let previewContainer = item.querySelector(
                    ".product-image-preview"
                );

                if (!previewContainer) {
                    previewContainer = document.createElement("div");
                    previewContainer.className = "product-image-preview";
                }

                // Bảo đảm previewContainer luôn nằm trong item.
                if (previewContainer.parentElement !== item) {
                    item.prepend(previewContainer);
                }

                // ------------------------------------------------
                // IMAGE ELEMENT
                // ------------------------------------------------

                let img = previewContainer.querySelector("img");

                if (!img) {
                    img = document.createElement("img");
                    img.alt = imageName;
                    img.loading = "eager";
                    img.decoding = "async";

                    previewContainer.appendChild(img);
                }

                img.alt = imageName;

                // ------------------------------------------------
                // LOADING ELEMENT
                // ------------------------------------------------

                let loading = item.querySelector(
                    ".product-image-loading"
                );

                if (!loading) {
                    loading = document.createElement("div");
                    loading.className = "product-image-loading";

                    const spinner = document.createElement("span");
                    spinner.className = "product-image-spinner";

                    loading.appendChild(spinner);
                    item.appendChild(loading);
                }

                // Bảo đảm item đã được gắn vào grid trước khi tải ảnh.
                if (isNewItem) {
                    grid.insertBefore(item, addButton);
                }

                // ------------------------------------------------
                // IMAGE SOURCE
                // ------------------------------------------------

                let previewUrl = "";

                if (file.file instanceof Blob) {
                    previewUrl = getProductImagePreviewUrl(file);
                }

                if (!previewUrl && image.url) {
                    previewUrl = resolveUploadUrl(image.url);
                }

                // ------------------------------------------------
                // IMAGE LOAD EVENTS
                // ------------------------------------------------

                // Chỉ xử lý khi URL thực sự thay đổi.
                const currentUrl = img.dataset.previewUrl || "";

                if (previewUrl && currentUrl !== previewUrl) {
                    // Hiển thị loading cho tile mới hoặc ảnh thực sự thay đổi.
                    loading.classList.remove("d-none");

                    item.classList.remove("is-image-error");

                    img.dataset.previewUrl = previewUrl;

                    img.onload = function () {
                        if (img.dataset.previewUrl !== previewUrl) {
                            return;
                        }

                        loading.classList.add("d-none");

                        item.classList.remove("is-image-error");
                    };

                    img.onerror = function () {
                        if (img.dataset.previewUrl !== previewUrl) {
                            return;
                        }

                        loading.classList.add("d-none");

                        item.classList.add("is-image-error");

                        console.error(
                            "Không thể hiển thị ProductImage:",
                            {
                                id: image.id,
                                fileId: file.id,
                                filename: imageName,
                                url: image.url,
                                file: file.file
                            }
                        );
                    };

                    // Gán src sau khi item đã được đưa vào DOM.
                    if (isNewItem) {
                        grid.insertBefore(item, addButton);
                    }

                    img.src = previewUrl;

                    // Xử lý ảnh đã cache.
                    if (img.complete) {
                        if (img.naturalWidth > 0) {
                            loading.classList.add("d-none");
                            item.classList.remove("is-image-error");
                        } else {
                            loading.classList.add("d-none");
                            item.classList.add("is-image-error");
                        }
                    }
                } else if (!previewUrl) {
                    loading.classList.add("d-none");

                    item.classList.add("is-image-error");

                    console.warn(
                        "ProductImage chưa có nguồn preview:",
                        {
                            fileId: file.id,
                            file: file.file,
                            image
                        }
                    );
                }

                // ------------------------------------------------
                // ACTIONS
                // ------------------------------------------------

                let actions = item.querySelector(
                    ".product-image-actions"
                );

                if (!actions) {
                    actions = document.createElement("div");

                    actions.className = "product-image-actions";

                    const editButton = document.createElement("button");

                    editButton.type = "button";
                    editButton.className = "product-image-action";
                    editButton.dataset.action = "edit";
                    editButton.title = "Chỉnh sửa ảnh";

                    const editIcon = document.createElement("i");

                    editIcon.className = "ti ti-crop";

                    editButton.appendChild(editIcon);

                    const deleteButton = document.createElement("button");

                    deleteButton.type = "button";
                    deleteButton.className =
                        "product-image-action delete";

                    deleteButton.dataset.action = "delete";
                    deleteButton.title = "Xóa ảnh";
                    deleteButton.textContent = "×";

                    actions.append(editButton, deleteButton);

                    item.appendChild(actions);
                }

                // ------------------------------------------------
                // ENSURE DOM ORDER
                // ------------------------------------------------

                const expectedNextItem = (() => {
                    const index = images.indexOf(image);

                    return index < images.length - 1
                        ? grid.querySelector(
                            `.product-image-item[data-file-id="${images[index + 1].filePondId}"]`
                        )
                        : addButton;
                })();

                if (expectedNextItem && item.nextElementSibling !== expectedNextItem) {
                    grid.insertBefore(item, expectedNextItem);
                }
            });

            // ----------------------------------------------------
            // ADD BUTTON
            // ----------------------------------------------------

            const isFull = images.length >= MAX_PRODUCT_IMAGES;

            addButton.disabled = isFull;
            addButton.classList.toggle("is-disabled", isFull);
        }

        // ========================================================
        // PRODUCT IMAGE GRID EVENTS
        // ========================================================

        function bindProductImageGridEvents() {
            const grid = getProductImageGrid();

            if (!grid || grid.dataset.productEditorBound === "true") {
                return;
            }

            grid.dataset.productEditorBound = "true";

            grid.addEventListener("click", async function (event) {
                const addButton = event.target.closest(
                    "#product-image-add"
                );

                if (addButton) {
                    if (
                        addButton.disabled ||
                        !productImagePond
                    ) {
                        return;
                    }

                    const input = productImagePond.element
                        ?.querySelector('input[type="file"]');

                    input?.click();

                    return;
                }

                const action = event.target.closest("[data-action]");

                if (!action) {
                    return;
                }

                const item = action.closest(".product-image-item");

                if (!item || !productImagePond) {
                    return;
                }

                const fileId = item.dataset.fileId;

                const fileItem = productImagePond
                    .getFiles()
                    .find(file => file.id === fileId);

                if (!fileItem) {
                    return;
                }

                if (action.dataset.action === "edit") {
                    openCropper(fileItem);
                    return;
                }

                if (action.dataset.action === "delete") {
                    try {
                        await productImagePond.removeFile(fileId);
                    } catch (error) {
                        console.error("Remove image error:", error);
                        Toast.error("Không thể xóa ảnh.");
                    }
                }
            });
        }


        // =========================================================
        // GENERATE SLUG
        // =========================================================

        function bindGenerateSlug() {
            const form = elements.form;

            if (!form) {
                return;
            }

            const btnGenerateSlug = form.querySelector(
                "#btn-generate-slug"
            );

            const nameElement = form.querySelector("#Name");
            const slugElement = form.querySelector("#Slug");

            if (!btnGenerateSlug || !nameElement || !slugElement) {
                return;
            }

            btnGenerateSlug.addEventListener("click", async function (event) {
                event.preventDefault();

                const name = nameElement.value?.trim();

                if (!name) {
                    Toast.warning("Hãy nhập tên sản phẩm trước.");
                    nameElement.focus();
                    return;
                }

                try {
                    btnGenerateSlug.disabled = true;
                    btnGenerateSlug.classList.add("disabled");
                    btnGenerateSlug.innerHTML = "Generating...";

                    const response = await fetch(
                        `/admin/product/generate-slug-product?name=${encodeURIComponent(name)}`
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        Toast.error(
                            result.message || "Unable to generate slug."
                        );
                        return;
                    }

                    slugElement.value = result.slug;

                    clearValidationErrors(form);
                } catch (error) {
                    console.error("Generate slug error:", error);
                    Toast.error("Unable to generate slug.");
                } finally {
                    btnGenerateSlug.disabled = false;
                    btnGenerateSlug.classList.remove("disabled");
                    btnGenerateSlug.innerHTML =
                        '<i class="ti ti-wand me-1"></i> Generate Slug';
                }
            });
        }
        // ========================================================
        // PRODUCT IMAGE SORTABLE
        // ========================================================

        function initializeProductImageSortable() {
            const grid = getProductImageGrid();

            if (!grid || typeof Sortable === "undefined") {
                return;
            }

            if (productImageSortable) {
                productImageSortable.destroy();
                productImageSortable = null;
            }

            productImageSortable = new Sortable(grid, {
                animation: 150,

                draggable: ".product-image-item",

                filter: ".product-image-actions, .product-image-action",

                preventOnFilter: false,

                ghostClass: "is-dragging",

                onEnd: async function (event) {
                    if (!productImagePond) {
                        return;
                    }

                    const grid = getProductImageGrid();

                    if (!grid) {
                        return;
                    }

                    try {
                        // Thứ tự người dùng vừa kéo trên UI.
                        const orderedIds = Array.from(
                            grid.querySelectorAll(".product-image-item[data-file-id]")
                        ).map(item => item.dataset.fileId);

                        // Đồng bộ thứ tự vào FilePond.
                        for (let index = 0; index < orderedIds.length; index++) {
                            const currentFiles = productImagePond.getFiles();

                            const currentIndex = currentFiles.findIndex(
                                file => file.id === orderedIds[index]
                            );

                            if (currentIndex === -1 || currentIndex === index) {
                                continue;
                            }

                            await productImagePond.moveFile(
                                orderedIds[index],
                                index
                            );
                        }

                        // Đồng bộ lại dữ liệu theo FilePond.
                        syncProductImageOrder();
                        renderProductImageGrid();

                    } catch (error) {
                        console.error("Reorder product image error:", error);

                        syncProductImageOrder();
                        renderProductImageGrid();

                        Toast.error("Không thể thay đổi thứ tự ảnh.");
                    }
                }
            });
        }

        // ========================================================
        // GET PRODUCT IMAGES
        // ========================================================

        function getProductImages() {
            const grid = getProductImageGrid();

            if (!grid) {
                return productImages.map(image => ({ ...image }));
            }

            const orderedIds = Array.from(
                grid.querySelectorAll(".product-image-item[data-file-id]")
            ).map(item => item.dataset.fileId);

            const imageMap = new Map(
                productImages.map(image => [image.filePondId, image])
            );

            productImages = orderedIds
                .map(fileId => imageMap.get(fileId))
                .filter(Boolean)
                .map((image, index) => ({
                    ...image,
                    displayOrder: index,
                    isPrimary: index === 0
                }));

            return productImages.map(image => ({ ...image }));
        }

        function getProductImagePond() {
            return productImagePond;
        }

        // ========================================================
        // CROPPER EVENTS
        // ========================================================

        function bindCropperEvents() {

            // Đóng bằng nút X
            elements.closeCrop?.addEventListener("click", closeCropper);

            // Nút Hủy
            elements.cancelCrop?.addEventListener("click", closeCropper);

            // Lưu ảnh đã crop
            elements.saveCrop?.addEventListener("click", saveCrop);

            // Xoay trái
            elements.rotateLeft?.addEventListener("click", function () {
                cropper?.rotate(-90);
            });

            // Xoay phải
            elements.rotateRight?.addEventListener("click", function () {
                cropper?.rotate(90);
            });

            // Zoom in
            elements.zoomIn?.addEventListener("click", function () {
                cropper?.zoom(0.1);
            });

            // Zoom out
            elements.zoomOut?.addEventListener("click", function () {
                cropper?.zoom(-0.1);
            });

            // Reset
            elements.resetCrop?.addEventListener("click", function () {
                cropper?.reset();
            });

            // Click vùng bên ngoài dialog để đóng
            elements.cropModal?.addEventListener("click", function (event) {
                if (event.target === elements.cropModal) {
                    closeCropper();
                }
            });

            // Nhấn ESC để đóng
            document.addEventListener("keydown", function (event) {
                if (
                    event.key === "Escape" &&
                    elements.cropModal?.classList.contains("show")
                ) {
                    closeCropper();
                }
            });
        }

        // ========================================================
        // OPEN CROPPER
        // ========================================================

        function openCropper(fileItem) {
            if (!(fileItem?.file instanceof Blob)) {
                Toast.warning("Không tìm thấy ảnh để chỉnh sửa.");
                return;
            }

            if (!elements.cropImage) {
                Toast.warning("Không tìm thấy vùng hiển thị ảnh.");
                return;
            }

            const modal = elements.cropModal;

            if (!(modal instanceof HTMLElement)) {
                console.error("Crop modal không hợp lệ:", modal);
                Toast.error("Không tìm thấy cửa sổ chỉnh sửa ảnh.");
                return;
            }

            const trigger = document.activeElement;

            closeCropper();

            cropTriggerElement = trigger;

            currentCropFile = fileItem;

            cropObjectUrl = URL.createObjectURL(fileItem.file);

            const imageElement = elements.cropImage;

            // ----------------------------------------------------
            // TITLE
            // ----------------------------------------------------

            if (elements.cropTitle) {
                elements.cropTitle.textContent =
                    fileItem.filename || "Chỉnh sửa ảnh";
            }

            // ----------------------------------------------------
            // IMAGE LOAD
            // ----------------------------------------------------

            imageElement.onload = function () {
                if (currentCropFile?.id !== fileItem.id) {
                    return;
                }

                if (typeof Cropper === "undefined") {
                    console.error("Cropper.js chưa được tải.");
                    Toast.error("Cropper.js chưa được tải.");
                    return;
                }

                if (cropper) {
                    cropper.destroy();
                    cropper = null;
                }

                cropper = new Cropper(imageElement, {
                    viewMode: 1,
                    dragMode: "move",
                    autoCropArea: 1,
                    responsive: true,
                    restore: false,
                    guides: true,
                    center: true,
                    highlight: false,
                    cropBoxMovable: true,
                    cropBoxResizable: true,
                    toggleDragModeOnDblclick: false
                });
            };

            imageElement.onerror = function () {
                console.error("Không thể tải ảnh để crop:", fileItem);

                Toast.error("Không thể tải ảnh để chỉnh sửa.");

                closeCropper();
            };

            // ----------------------------------------------------
            // SHOW CUSTOM MODAL
            // ----------------------------------------------------
            modal.inert = false;
            modal.style.display = "flex";
            modal.classList.add("show");
            modal.setAttribute("aria-hidden", "false");

            // Đăng ký onload trước khi gán src.
            imageElement.src = cropObjectUrl;
        }

        // ========================================================
        // SAVE CROP
        // ========================================================

        async function saveCrop() {
            if (
                !cropper ||
                !currentCropFile ||
                !productImagePond ||
                isSavingCrop
            ) {
                return;
            }

            isSavingCrop = true;
            setCropSavingState(true);

            const oldFile = currentCropFile;
            const oldId = oldFile.id;

            try {
                const canvas = cropper.getCroppedCanvas({
                    maxWidth: 2400,
                    maxHeight: 2400,
                    imageSmoothingEnabled: true,
                    imageSmoothingQuality: "high"
                });

                if (!canvas) {
                    throw new Error("Không thể tạo ảnh đã cắt.");
                }

                const blob = await new Promise((resolve, reject) => {
                    canvas.toBlob(
                        result => {
                            if (result) {
                                resolve(result);
                            } else {
                                reject(new Error("Không thể xuất ảnh."));
                            }
                        },
                        "image/jpeg",
                        0.92
                    );
                });

                const originalName =
                    oldFile.filename || "product-image";

                const filename = originalName.replace(
                    /\.[^.]+$/,
                    ""
                ) + ".jpg";

                const croppedFile = new File(
                    [blob],
                    filename,
                    {
                        type: "image/jpeg",
                        lastModified: Date.now()
                    }
                );

                const oldMetadata =
                    oldFile.getMetadata?.() || {};

                // Thêm ảnh mới trước khi xóa ảnh cũ.
                const newFileItem = await productImagePond.addFile(
                    croppedFile,
                    {
                        metadata: {
                            ...oldMetadata,
                            mediaId: oldMetadata.mediaId ?? null,
                            isExisting: false,
                            isCropped: true
                        }
                    }
                );

                if (!newFileItem) {
                    throw new Error("Không thể thêm ảnh đã cắt.");
                }

                const oldImage = getProductImageByPondId(oldId);

                const newImage = getProductImageByPondId(
                    newFileItem.id
                );

                if (oldImage && newImage) {
                    Object.assign(newImage, {
                        id: oldImage.id ?? null,
                        displayOrder: oldImage.displayOrder,
                        isPrimary: oldImage.isPrimary,
                        isExisting: false
                    });
                }

                // Chỉ xóa ảnh cũ sau khi thêm ảnh mới thành công.
                await productImagePond.removeFile(oldId);

                syncProductImageOrder();
                renderProductImageGrid();

                Toast.success("Đã cập nhật ảnh.");

                // Mở khóa trước khi đóng modal.
                isSavingCrop = false;

                closeCropper();

            } catch (error) {
                console.error("Save crop error:", error);

                Toast.error(
                    error.message || "Không thể lưu ảnh đã cắt."
                );

            } finally {
                isSavingCrop = false;
                setCropSavingState(false);
            }
        }
        function setCropSavingState(isSaving) {
            const buttons = [
                elements.saveCrop,
                elements.cancelCrop,
                elements.closeCrop,
                elements.rotateLeft,
                elements.rotateRight,
                elements.zoomIn,
                elements.zoomOut,
                elements.resetCrop
            ];

            buttons.forEach(button => {
                if (button) {
                    button.disabled = isSaving;
                }
            });
            elements.saveCrop?.classList.toggle("is-saving", isSaving);
            if (elements.saveCrop) {
                elements.saveCrop.textContent = isSaving
                    ? "Đang lưu..."
                    : "Lưu thay đổi";
            }
        }
        // ========================================================
        // CLOSE CROPPER
        // ========================================================

        function closeCropper() {
            // Không cho đóng khi đang lưu ảnh.
            if (isSavingCrop) {
                return;
            }

            const modal = elements.cropModal;

            if (modal instanceof HTMLElement) {
                if (modal.contains(document.activeElement)) {
                    document.activeElement.blur();
                }

                modal.classList.remove("show");
                modal.style.display = "none";

                modal.setAttribute("inert", "");
                modal.setAttribute("aria-hidden", "true");
            }

            if (cropper) {
                try {
                    cropper.destroy();
                } catch (error) {
                    console.warn("Destroy Cropper error:", error);
                }

                cropper = null;
            }

            if (elements.cropImage) {
                elements.cropImage.onload = null;
                elements.cropImage.onerror = null;
                elements.cropImage.removeAttribute("src");
            }

            if (cropObjectUrl) {
                URL.revokeObjectURL(cropObjectUrl);
                cropObjectUrl = null;
            }

            currentCropFile = null;

            if (modal instanceof HTMLElement) {
                modal.classList.remove("show");
                modal.style.display = "none";
                modal.setAttribute("aria-hidden", "true");
                modal.inert = true;
            }
        }

        // ========================================================
        // OPTION REPEATER
        // ========================================================

        function getOptionsRepeater() {
            return elements.optionsRepeater
                ? $(elements.optionsRepeater)
                : $();
        }

        function getOptionList() {
            const $repeater = getOptionsRepeater();

            return $repeater.find(
                '[data-repeater-list="Options"]'
            );
        }

        function initializeOptionRepeater() {
            const $repeater = getOptionsRepeater();

            if (!$repeater.length) {
                return;
            }

            if (typeof $repeater.repeater !== "function") {
                console.error("jquery-repeater chưa được tải.");
                return;
            }

            if (optionRepeaterInitialized) {
                return;
            }

            let row = 1;

            $repeater.repeater({
                initEmpty: true,

                show: function () {
                    const $item = $(this);

                    const $controls = $item.find(
                        ".form-control, .form-select"
                    );

                    const $labels = $item.find(".form-label");

                    $controls.each(function (index) {
                        const id = `product-option-${row}-${index}`;

                        $(this).attr("id", id);

                        if ($labels[index]) {
                            $($labels[index]).attr("for", id);
                        }
                    });

                    row++;

                    $item.slideDown(150);

                    initializeOptionItem($item);

                    populateAttributeSelect(
                        $item.find(".option-name")
                    );

                    updateOptionNames();

                    updateApplyButton();
                },

                hide: function (deleteElement) {
                    const $item = $(this);

                    destroyOptionItem($item);

                    $item.slideUp(150, function () {
                        deleteElement();

                        updateOptionNames();

                        updateApplyButton();

                        if (!isRestoringOptions) {
                            generateVariants();
                        }
                    });
                }
            });

            optionRepeaterInitialized = true;

            // Repeater khởi tạo với initEmpty: true.
            updateOptionNames();
            updateApplyButton();
        }

        // ========================================================
        // INITIALIZE OPTION ITEM
        // ========================================================

        function initializeOptionItem($item) {
            if (!$item?.length) {
                return;
            }

            initializeOptionTagify($item);

            const $select = $item.find(".option-name");

            if ($select.length) {
                populateAttributeSelect($select);
            }
        }

        // ========================================================
        // DESTROY OPTION ITEM
        // ========================================================

        function destroyOptionItem($item) {
            if (!$item?.length) {
                return;
            }

            const sortable = $item.data("sortable-instance");

            if (sortable) {
                try {
                    sortable.destroy();
                } catch (error) {
                    console.warn(
                        "Destroy option Sortable error:",
                        error
                    );
                }

                $item.removeData("sortable-instance");
            }

            const tagify = $item.data("tagify-instance");

            if (tagify) {
                try {
                    tagify.destroy();
                } catch (error) {
                    console.warn(
                        "Destroy option Tagify error:",
                        error
                    );
                }

                $item.removeData("tagify-instance");
            }

            const $select = $item.find(".option-name");

            if ($select.hasClass("select2-hidden-accessible")) {
                $select.select2("destroy");
            }
        }

        // ========================================================
        // INITIALIZE OPTION TAGIFY
        // ========================================================

        function initializeOptionTagify($item) {
            const input = $item.find(".option-values")[0];

            if (!input) {
                return null;
            }

            const existing = $item.data("tagify-instance");

            if (existing) {
                return existing;
            }

            if (typeof Tagify === "undefined") {
                console.error("Tagify chưa được tải.");
                return null;
            }

            const tagify = new Tagify(input, {
                duplicates: false,
                editTags: true,

                dropdown: {
                    enabled: 0
                }
            });

            $item.data("tagify-instance", tagify);

            function handleChange() {
                if (isRestoringOptions) {
                    return;
                }

                generateVariants();
            }

            tagify.on("add", handleChange);
            tagify.on("remove", handleChange);
            tagify.on("edit:updated", handleChange);

            initializeTagifySortable($item, tagify);

            return tagify;
        }

        // ========================================================
        // TAGIFY SORTABLE
        // ========================================================

        function initializeTagifySortable($item, tagify) {
            const tagContainer = $item.find(".tagify")[0];

            if (!tagContainer || !tagify) {
                return;
            }

            if ($item.data("sortable-instance")) {
                return;
            }

            if (typeof Sortable === "undefined") {
                return;
            }

            const sortable = Sortable.create(tagContainer, {
                animation: 150,

                draggable: ".tagify__tag",

                handle: ".tagify__tag",

                filter: "input",

                preventOnFilter: false,

                onStart: function () {
                    tagContainer.classList.add(
                        "tagify-sortable-active"
                    );
                },

                onEnd: function () {
                    tagContainer.classList.remove(
                        "tagify-sortable-active"
                    );

                    syncTagifyOrder(tagify, tagContainer);
                }
            });

            $item.data("sortable-instance", sortable);
        }

        // ========================================================
        // SYNC TAGIFY ORDER
        // ========================================================

        function syncTagifyOrder(tagify, tagContainer) {
            if (!tagify || !tagContainer) {
                return;
            }

            const orderedValues = Array.from(
                tagContainer.querySelectorAll(".tagify__tag")
            ).map(tag =>
                String(tag.getAttribute("value") ?? "")
            ).filter(Boolean);

            if (!orderedValues.length) {
                return;
            }

            const tagMap = new Map();

            tagify.value.forEach(tag => {
                tagMap.set(String(tag.value), tag);
            });

            const reorderedTags = orderedValues
                .map(value => tagMap.get(value))
                .filter(Boolean);

            if (reorderedTags.length !== tagify.value.length) {
                return;
            }

            const changed = reorderedTags.some((tag, index) => {
                return String(tag.value) !==
                    String(tagify.value[index]?.value);
            });

            if (!changed) {
                return;
            }

            /*
             * Gán trực tiếp để không kích hoạt Tagify add/remove.
             */

            tagify.value = reorderedTags;

            generateVariants();
        }

        // ========================================================
        // RESTORE OPTIONS
        // ========================================================

        async function restoreOptions(options = []) {
            if (!Array.isArray(options)) {
                return;
            }

            const $repeater = getOptionsRepeater();
            const $list = getOptionList();

            if (!$repeater.length || !$list.length) {
                return;
            }

            isRestoringOptions = true;

            try {
                // Xóa item cũ nếu restore lần thứ hai.
                $list.children("[data-repeater-item]").each(function () {
                    destroyOptionItem($(this));
                    $(this).remove();
                });

                if (!options.length) {
                    syncOptionsFromForm();
                    updateOptionNames();
                    updateApplyButton();
                    return;
                }

                const $createButton = $repeater.find(
                    "[data-repeater-create]"
                );

                if (!$createButton.length) {
                    throw new Error(
                        "Không tìm thấy [data-repeater-create]."
                    );
                }

                for (const option of options) {
                    $createButton.trigger("click");

                    await nextTick();

                    const $item = $list
                        .children("[data-repeater-item]")
                        .last();

                    if (!$item.length) {
                        continue;
                    }

                    const attributeCode = String(
                        option.code ??
                        option.Code ??
                        option.name ??
                        option.Name ??
                        ""
                    );

                    const values = normalizeTagValues(
                        option.values ??
                        option.Values ??
                        []
                    );

                    // Chỉ khởi tạo Tagify, không khởi tạo lại Select2
                    // vì việc này sẽ làm mất attributeCode vừa chọn.
                    initializeOptionTagify($item);

                    const $select = $item.find(".option-name");

                    populateAttributeSelect(
                        $select,
                        attributeCode
                    );

                    const tagify = $item.data("tagify-instance");

                    if (tagify) {
                        tagify.removeAllTags();

                        if (values.length) {
                            tagify.addTags(values);
                        }
                    }
                }

                updateOptionNames();

                updateApplyButton();

                syncOptionsFromForm();

            } finally {
                isRestoringOptions = false;
            }
        }

        // ========================================================
        // SYNC OPTIONS FROM FORM
        // ========================================================

        function syncOptionsFromForm() {
            const options = [];

            getOptionList()
                .children("[data-repeater-item]")
                .each(function () {
                    const $item = $(this);

                    const name = String(
                        $item.find(".option-name").val() ?? ""
                    ).trim();

                    if (!name) {
                        return;
                    }

                    const tagify = $item.data("tagify-instance");

                    if (!tagify) {
                        return;
                    }

                    const values = tagify.value
                        .map(tag => String(tag.value ?? "").trim())
                        .filter(Boolean);

                    options.push({
                        name: name,
                        values: values
                    });
                });

            productVariantState.options = options;

            return options;
        }

        // ========================================================
        // UPDATE OPTION NAMES
        // ========================================================

        function updateOptionNames() {
            const $selects = getOptionList().find(".option-name");

            const selectedNames = $selects
                .map(function () {
                    return String($(this).val() ?? "");
                })
                .get()
                .filter(Boolean);

            $selects.each(function () {
                const currentValue = String($(this).val() ?? "");

                $(this).find("option").each(function () {
                    const optionValue = String($(this).val() ?? "");

                    if (!optionValue) {
                        return;
                    }

                    const shouldDisable =
                        selectedNames.includes(optionValue) &&
                        optionValue !== currentValue;

                    $(this).prop("disabled", shouldDisable);
                });
            });
        }

        // ========================================================
        // UPDATE APPLY BUTTON
        // ========================================================

        function updateApplyButton() {
            const itemCount = getOptionList()
                .children("[data-repeater-item]")
                .length;

            if (!elements.btnApplyAll) {
                return;
            }

            $(elements.btnApplyAll).toggleClass(
                "d-none",
                itemCount === 0
            );
        }

        // ========================================================
        // GENERATE COMBINATIONS
        // ========================================================

        function generateCombinations(options = []) {
            if (!options.length) {
                return [];
            }

            let combinations = [{}];

            for (const option of options) {
                if (!option.values?.length) {
                    return [];
                }

                const nextCombinations = [];

                for (const combination of combinations) {
                    for (const value of option.values) {
                        nextCombinations.push({
                            ...combination,
                            [option.name]: value
                        });
                    }
                }

                combinations = nextCombinations;
            }

            return combinations;
        }

        // ========================================================
        // VARIANT KEY
        // ========================================================

        function getVariantKey(options = {}) {
            return Object.keys(options)
                .sort()
                .map(key => `${key}:${options[key]}`)
                .join("|");
        }

        // ========================================================
        // IMAGE GROUP KEY
        // ========================================================

        function getImageKey(options = {}) {
            const firstOption = productVariantState.options[0];

            if (!firstOption) {
                return "";
            }

            const value = options[firstOption.name];

            if (
                value === undefined ||
                value === null ||
                value === ""
            ) {
                return "";
            }

            return `${firstOption.name}:${value}`;
        }

        // ========================================================
        // ENSURE IMAGE GROUP
        // ========================================================

        function ensureImageGroup(imageKey) {
            if (!imageKey) {
                return null;
            }

            let group = variantImageGroups.get(imageKey);

            if (!group) {
                group = {
                    image: null,
                    pendingMediaId: null
                };

                variantImageGroups.set(imageKey, group);
            }

            return group;
        }

        // ========================================================
        // GET IMAGE GROUP IMAGE
        // ========================================================

        function getImageGroupImage(imageKey) {
            if (!imageKey) {
                return null;
            }

            return variantImageGroups.get(imageKey)?.image ?? null;
        }

        // ========================================================
        // SYNC IMAGE GROUP TO VARIANTS
        // ========================================================

        function syncVariantImagesFromImageGroup(imageKey) {
            const image = getImageGroupImage(imageKey);

            productVariantState.variants.forEach(variant => {
                if (variant.imageKey === imageKey) {
                    variant.image = image;
                }
            });
        }

        // ========================================================
        // GENERATE VARIANTS
        // ========================================================

        function generateVariants() {
            const options = syncOptionsFromForm();

            // ----------------------------------------------------
            // NO OPTIONS
            // ----------------------------------------------------

            if (!options.length) {
                if (isRestoringOptions) {
                    return;
                }

                productVariantState.variants = [];

                cleanupRemovedImageGroups([]);

                renderVariantTable([]);

                return;
            }

            // ----------------------------------------------------
            // EMPTY OPTION VALUES
            // ----------------------------------------------------

            const hasEmptyOption = options.some(option =>
                !Array.isArray(option.values) ||
                option.values.length === 0
            );

            if (hasEmptyOption) {
                //if (!isRestoringOptions) {
                //    // Không xóa state variants cũ.
                //    renderVariantTable([]);
                //}

                return;
            }

            // ----------------------------------------------------
            // GENERATE COMBINATIONS
            // ----------------------------------------------------

            const combinations = generateCombinations(options);

            const oldVariants = productVariantState.variants || [];

            const oldVariantMap = new Map(
                oldVariants.map(variant => [
                    variant.key || getVariantKey(variant.options),
                    variant
                ])
            );

            // ----------------------------------------------------
            // PRESERVE EXISTING VALUES
            // ----------------------------------------------------

            const variants = combinations.map(combination => {
                const key = getVariantKey(combination);
                const imageKey = getImageKey(combination);

                const oldVariant = oldVariantMap.get(key);

                if (oldVariant) {
                    oldVariant.key = key;
                    oldVariant.options = combination;
                    oldVariant.imageKey = imageKey;

                    oldVariant.image = getImageGroupImage(imageKey);

                    return oldVariant;
                }

                return {
                    key,
                    id: null,
                    options: combination,
                    imageKey,

                    price: "",
                    weight: "",
                    stock: "",
                    sku: "",
                    barcode: "",

                    image: getImageGroupImage(imageKey)
                };
            });

            productVariantState.variants = variants;

            cleanupRemovedImageGroups(variants);

            renderVariantTable(variants);
        }

        // ========================================================
        // CLEANUP REMOVED IMAGE GROUPS
        // ========================================================

        function cleanupRemovedImageGroups(variants = []) {
            const activeKeys = new Set(
                variants
                    .map(variant => variant.imageKey)
                    .filter(Boolean)
            );

            for (const imageKey of variantImageGroups.keys()) {
                if (activeKeys.has(imageKey)) {
                    continue;
                }

                destroyVariantFilePond(imageKey);

                variantImageGroups.delete(imageKey);
            }
        }

        // ========================================================
        // DESTROY ONE VARIANT FILEPOND
        // ========================================================

        function destroyVariantFilePond(imageKey) {
            const pond = variantFilePonds.get(imageKey);

            if (!pond) {
                return;
            }

            try {
                pond.destroy();
            } catch (error) {
                console.warn(
                    "Destroy variant FilePond error:",
                    error
                );
            }

            variantFilePonds.delete(imageKey);
        }

        // ========================================================
        // RENDER VARIANT TABLE
        // ========================================================

        function renderVariantTable(variants = []) {
            const $table = elements.variantsTable
                ? $(elements.variantsTable)
                : $();

            if (!$table.length) {
                return;
            }

            if ($.fn.DataTable.isDataTable($table[0])) {
                $table.DataTable().clear().destroy();
            }

            variantDataTable = null;

            $table.find("thead").empty();
            $table.find("tbody").empty();

            if (!variants.length) {
                return;
            }

            const columns = [];

            // ----------------------------------------------------
            // OPTION COLUMNS
            // ----------------------------------------------------

            productVariantState.options.forEach((option, optionIndex) => {
                columns.push({
                    title: escapeHtml(option.name),

                    data: null,

                    orderable: false,
                    searchable: false,

                    className:
                        `variant-option-cell variant-option-${optionIndex} text-center`,

                    render: function (data, type, row, meta) {
                        const value =
                            row.options?.[option.name] ?? "";

                        if (optionIndex === 0) {
                            const firstRow =
                                isFirstRowOfOptionGroup(
                                    meta.row,
                                    variants
                                );

                            if (!firstRow) {
                                return escapeHtml(value);
                            }

                            return `
                                <div class="variant-option-wrapper">
                                    <div class="variant-option-value">
                                        ${escapeHtml(value)}
                                    </div>

                                    <div
                                        class="variant-option-image variant-filepond-container"
                                        data-image-key="${escapeAttribute(
                                encodeURIComponent(row.imageKey)
                            )}">
                                    </div>
                                </div>
                            `;
                        }

                        return `
                            <div class="variant-option-value-only">
                                ${escapeHtml(value)}
                            </div>
                        `;
                    }
                });
            });

            // ----------------------------------------------------
            // PRICE
            // ----------------------------------------------------

            columns.push({
                title: "Price",
                data: null,
                orderable: false,
                searchable: false,
                className: "variant-price-cell",

                render: function (data, type, row) {
                    return `
                        <input
                            type="number"
                            class="form-control variant-price"
                            data-variant-key="${escapeAttribute(row.key)}"
                            value="${escapeAttribute(row.price ?? "")}"
                            min="0"
                            step="1000"
                            placeholder="Price">
                    `;
                }
            });

            // ----------------------------------------------------
            // WEIGHT
            // ----------------------------------------------------

            columns.push({
                title: "Weight",
                data: null,
                orderable: false,
                searchable: false,
                className: "variant-weight-cell",

                render: function (data, type, row) {
                    return `
                        <input
                            type="number"
                            class="form-control variant-weight"
                            data-variant-key="${escapeAttribute(row.key)}"
                            value="${escapeAttribute(row.weight ?? "")}"
                            min="0"
                            step="1"
                            placeholder="Weight">
                    `;
                }
            });

            // ----------------------------------------------------
            // STOCK
            // ----------------------------------------------------

            columns.push({
                title: "Stock",
                data: null,
                orderable: false,
                searchable: false,
                className: "variant-stock-cell",

                render: function (data, type, row) {
                    return `
                        <input
                            type="number"
                            class="form-control variant-stock"
                            data-variant-key="${escapeAttribute(row.key)}"
                            value="${escapeAttribute(row.stock ?? "")}"
                            min="0"
                            step="1"
                            placeholder="Stock">
                    `;
                }
            });

            // ----------------------------------------------------
            // SKU
            // ----------------------------------------------------

            columns.push({
                title: "SKU",
                data: null,
                orderable: false,
                searchable: false,
                className: "variant-sku-cell",

                render: function (data, type, row) {
                    return `
                        <input
                            type="text"
                            class="form-control variant-sku"
                            data-variant-key="${escapeAttribute(row.key)}"
                            value="${escapeAttribute(row.sku ?? "")}"
                            placeholder="SKU">
                    `;
                }
            });

            // ----------------------------------------------------
            // DATATABLE
            // ----------------------------------------------------

            variantDataTable = $table.DataTable({
                data: variants,
                columns,

                paging: false,
                searching: false,
                ordering: false,
                info: false,
                lengthChange: false,

                autoWidth: false,
                responsive: false,
                scrollX: false,

                destroy: true,

                drawCallback: function () {
                    const api = this.api();

                    initializeVariantFilePonds();

                    mergeVariantOptionCells(api);
                }
            });
        }

        // ========================================================
        // FIRST ROW OF OPTION GROUP
        // ========================================================

        function isFirstRowOfOptionGroup(rowIndex, variants) {
            if (rowIndex === 0) {
                return true;
            }

            const firstOption = productVariantState.options[0];

            if (!firstOption) {
                return false;
            }

            const current = variants[rowIndex];
            const previous = variants[rowIndex - 1];

            if (!current || !previous) {
                return false;
            }

            return (
                current.options?.[firstOption.name] !==
                previous.options?.[firstOption.name]
            );
        }

        // ========================================================
        // MERGE VARIANT OPTION CELLS
        // ========================================================

        function mergeVariantOptionCells(api) {
            const rows = api.rows({
                page: "current"
            }).nodes();

            if (!rows?.length) {
                return;
            }

            const optionCount = productVariantState.options.length;

            for (
                let optionIndex = optionCount - 1;
                optionIndex >= 0;
                optionIndex--
            ) {
                mergeOptionColumn(
                    api,
                    rows,
                    optionIndex
                );
            }
        }

        function mergeOptionColumn(api, rows, optionIndex) {
            const selector = `.variant-option-${optionIndex}`;

            let groupStart = 0;
            let previousKey = null;

            for (let rowIndex = 0; rowIndex < rows.length; rowIndex++) {
                const rowData = api.row(rows[rowIndex]).data();

                if (!rowData) {
                    continue;
                }

                const groupValues = [];

                for (let i = 0; i <= optionIndex; i++) {
                    const option = productVariantState.options[i];

                    groupValues.push(
                        rowData.options?.[option.name] ?? ""
                    );
                }

                const currentKey = JSON.stringify(groupValues);

                if (
                    previousKey !== null &&
                    currentKey !== previousKey
                ) {
                    finalizeRowSpan(
                        rows,
                        selector,
                        groupStart,
                        rowIndex - 1
                    );

                    groupStart = rowIndex;
                }

                previousKey = currentKey;
            }

            finalizeRowSpan(
                rows,
                selector,
                groupStart,
                rows.length - 1
            );
        }

        function finalizeRowSpan(
            rows,
            selector,
            startIndex,
            endIndex
        ) {
            const rowSpan = endIndex - startIndex + 1;

            if (rowSpan <= 1) {
                return;
            }

            const $firstCell = $(rows[startIndex]).find(selector);

            if (!$firstCell.length) {
                return;
            }

            $firstCell.attr("rowspan", rowSpan);

            for (
                let index = startIndex + 1;
                index <= endIndex;
                index++
            ) {
                $(rows[index]).find(selector).remove();
            }
        }

        // ========================================================
        // INITIALIZE VARIANT FILEPONDS
        // ========================================================

        function initializeVariantFilePonds() {
            const $table = elements.variantsTable
                ? $(elements.variantsTable)
                : $();

            if (!$table.length) {
                return;
            }

            $table.find(".variant-filepond-container").each(function () {
                const container = this;

                const encodedKey = container.dataset.imageKey;

                if (!encodedKey) {
                    return;
                }

                let imageKey;

                try {
                    imageKey = decodeURIComponent(encodedKey);
                } catch {
                    return;
                }

                if (!imageKey) {
                    return;
                }

                const variant = productVariantState.variants.find(item =>
                    item.imageKey === imageKey
                );

                if (!variant) {
                    return;
                }

                const existingPond = variantFilePonds.get(imageKey);

                if (existingPond) {
                    if (
                        existingPond.element &&
                        existingPond.element.parentNode !== container
                    ) {
                        container.appendChild(existingPond.element);
                    }

                    return;
                }

                createVariantFilePond(
                    container,
                    imageKey,
                    variant
                );
            });
        }

        // ========================================================
        // CREATE VARIANT FILEPOND
        // ========================================================

        function createVariantFilePond(
            container,
            imageKey,
            variant
        ) {
            if (
                !container ||
                !imageKey ||
                variantFilePonds.has(imageKey)
            ) {
                return;
            }

            const input = document.createElement("input");

            input.type = "file";
            input.accept = ACCEPTED_IMAGE_TYPES.join(",");

            container.appendChild(input);

            const image = variant.image ?? null;

            const files = image?.url
                ? [{
                    source: image.url,

                    options: {
                        type: "local",

                        metadata: {
                            mediaId: image.id ?? null,
                            url: image.url,
                            isExisting: true
                        }
                    }
                }]
                : [];

            const pond = FilePond.create(input, {
                allowMultiple: false,
                maxFiles: 1,

                allowReplaceItem: true,
                allowProcess: false,
                instantUpload: false,

                acceptedFileTypes: ACCEPTED_IMAGE_TYPES,

                files,

                allowImagePreview: true,

                imagePreviewHeight: 70,
                imagePreviewMinHeight: 70,
                imagePreviewMaxHeight: 70,

                stylePanelLayout: "compact",
                styleButtonRemoveItemPosition: "left",

                credits: false,

                server: {
                    load: function (source, load, error) {
                        const url = resolveUploadUrl(source);

                        if (!url) {
                            error("Invalid variant image URL.");
                            return;
                        }

                        fetch(url)
                            .then(response => {
                                if (!response.ok) {
                                    throw new Error(
                                        `HTTP ${response.status}`
                                    );
                                }

                                return response.blob();
                            })
                            .then(blob => load(blob))
                            .catch(err => {
                                console.error(
                                    "Variant image load error:",
                                    err
                                );

                                error(err.message);
                            });
                    }
                }
            });

            variantFilePonds.set(imageKey, pond);

            // ----------------------------------------------------
            // ADD FILE
            // ----------------------------------------------------

            pond.on("addfile", function (error, fileItem) {
                if (error || !fileItem?.file) {
                    return;
                }

                const metadata = fileItem.getMetadata?.() || {};

                /*
                 * FilePond nạp ảnh local:
                 * Không được chuyển ảnh cũ thành ảnh upload mới.
                 */

                if (metadata.isExisting === true) {
                    return;
                }

                const group = ensureImageGroup(imageKey);

                if (!group) {
                    return;
                }

                const previousMediaId =
                    group.pendingMediaId ??
                    group.image?.id ??
                    null;

                group.image = {
                    id: previousMediaId,

                    url: null,

                    file: fileItem.file,

                    name:
                        fileItem.filename ??
                        fileItem.file.name ??
                        "",

                    size:
                        fileItem.fileSize ??
                        fileItem.file.size ??
                        0,

                    type:
                        fileItem.fileType ??
                        fileItem.file.type ??
                        "image/*",

                    serverId: null,

                    isExisting: false
                };

                group.pendingMediaId = null;

                syncVariantImagesFromImageGroup(imageKey);
            });

            // ----------------------------------------------------
            // REMOVE FILE
            // ----------------------------------------------------

            pond.on("removefile", function (error, fileItem) {
                if (error || !fileItem) {
                    return;
                }

                const group = variantImageGroups.get(imageKey);

                if (!group) {
                    return;
                }

                const metadata = fileItem.getMetadata?.() || {};

                const removedMediaId =
                    metadata.mediaId ??
                    group.image?.id ??
                    null;

                if (removedMediaId !== null) {
                    group.pendingMediaId = removedMediaId;
                }

                group.image = null;

                syncVariantImagesFromImageGroup(imageKey);
            });
        }
        // ========================================================
        // RESTORE VARIANT IMAGES
        // ========================================================

        async function restoreVariantImages(images = []) {
            if (!Array.isArray(images)) {
                return;
            }

            for (const item of images) {
                const imageKey =
                    item.key ??
                    item.Key ??
                    item.imageKey ??
                    item.ImageKey ??
                    "";

                const url =
                    item.url ??
                    item.Url ??
                    item.path ??
                    item.Path ??
                    "";

                if (!imageKey || !url) {
                    continue;
                }

                const image = {
                    id:
                        item.id ??
                        item.Id ??
                        null,

                    url,

                    file: null,

                    name:
                        item.name ??
                        item.Name ??
                        "",

                    size:
                        item.size ??
                        item.Size ??
                        0,

                    type:
                        item.type ??
                        item.Type ??
                        item.contentType ??
                        item.ContentType ??
                        "image/*",

                    serverId:
                        item.id ??
                        item.Id ??
                        null,

                    isExisting: true
                };

                const group = ensureImageGroup(imageKey);

                if (!group) {
                    continue;
                }

                group.image = image;
                group.pendingMediaId = null;
            }
        }

        // ========================================================
        // RESTORE VARIANTS
        // ========================================================

        function restoreVariants(variants = []) {
            if (!Array.isArray(variants)) {
                return;
            }

            productVariantState.variants = variants.map(variant => {
                const options =
                    variant.options ??
                    variant.Options ??
                    {};

                const imageKey = getImageKey(options);

                return {
                    key: getVariantKey(options),

                    id:
                        variant.id ??
                        variant.Id ??
                        null,

                    options,

                    imageKey,

                    price:
                        variant.price ??
                        variant.Price ??
                        "",

                    weight:
                        variant.weight ??
                        variant.Weight ??
                        "",

                    stock:
                        variant.stock ??
                        variant.Stock ??
                        variant.availableQuantity ??
                        variant.AvailableQuantity ??
                        "",

                    sku:
                        variant.sku ??
                        variant.SKU ??
                        "",

                    barcode:
                        variant.barcode ??
                        variant.Barcode ??
                        "",

                    image: getImageGroupImage(imageKey)
                };
            });
        }

        // ========================================================
        // RESTORE PRODUCT DATA
        // ========================================================

        async function restoreProductData(mode, data) {
            if (mode !== "update") return;

            await restoreOptions(data.options);
            const options = syncOptionsFromForm();
            console.log("RESTORE OPTIONS:", options);
            console.log("API VARIANTS:", data.variants);
            const variants = Array.isArray(data.variants)
                ? data.variants
                : [];

            const hasVariants = options.length > 0;

            if (!hasVariants) {
                const value = data.defaultVariant || {};

                if (elements.variantDefaultId)
                    $(elements.variantDefaultId).val(value.id ?? "");

                if (elements.variantDefaultSku)
                    $(elements.variantDefaultSku).val(value.sku ?? "");

                if (elements.variantDefaultPrice)
                    $(elements.variantDefaultPrice).val(value.price ?? "");

                if (elements.variantDefaultStock)
                    $(elements.variantDefaultStock).val(value.stock ?? 0);

                if (elements.variantDefaultWeight)
                    $(elements.variantDefaultWeight).val(value.weight ?? "");

                productVariantState.variants = [];

                destroyAllVariantFilePonds();
                variantImageGroups.clear();

                renderVariantTable([]);
            } else {
                if (elements.variantDefaultId)
                    $(elements.variantDefaultId).val("");

                if (elements.variantDefaultSku)
                    $(elements.variantDefaultSku).val("");

                if (elements.variantDefaultPrice)
                    $(elements.variantDefaultPrice).val("");

                if (elements.variantDefaultStock)
                    $(elements.variantDefaultStock).val("");

                if (elements.variantDefaultWeight)
                    $(elements.variantDefaultWeight).val("");

                // 1. Khôi phục dữ liệu variant trước
                restoreVariants(variants);

                // 2. Khôi phục ảnh sau khi variant đã tồn tại
                await restoreVariantImages(data.variantImages);

                // 3. Đồng bộ ảnh vào variant
                productVariantState.variants.forEach(variant => {
                    variant.image = getImageGroupImage(variant.imageKey);
                });

                // 4. Render lại bảng
                generateVariants();
            }

            if (quill) {
                setQuillHtml(data.description ?? "");
            }

            setSeoValues(data);
        }

        function setDefaultVariantFields(variant = {}) {
            const fields = [
                ["variantDefaultId", variant.id],
                ["variantDefaultSku", variant.sku],
                ["variantDefaultPrice", variant.price],
                ["variantDefaultStock", variant.stock],
                ["variantDefaultWeight", variant.weight]
            ];

            fields.forEach(([key, value]) => {
                if (elements[key]) {
                    $(elements[key]).val(value ?? "");
                }
            });
        }

        function clearDefaultVariantFields() {
            const keys = [
                "variantDefaultId",
                "variantDefaultSku",
                "variantDefaultPrice",
                "variantDefaultStock",
                "variantDefaultWeight"
            ];

            keys.forEach(key => {
                if (elements[key]) {
                    $(elements[key]).val("");
                }
            });
        }

        // ========================================================
        // GLOBAL EVENTS
        // ========================================================

        function initializeGlobalEvents() {
            const $form = $(elements.form);

            if (!$form.length) {
                return;
            }

            // ----------------------------------------------------
            // OPTION NAME
            // ----------------------------------------------------

            $form
                .off("change.productEditor", ".option-name")
                .on(
                    "change.productEditor",
                    ".option-name",
                    function () {
                        updateOptionNames();
                        updateApplyButton();

                        if (!isRestoringOptions) {
                            generateVariants();
                        }
                    }
                );

            // ----------------------------------------------------
            // VARIANT PRICE
            // ----------------------------------------------------

            $form
                .off("input.productEditor", ".variant-price")
                .on(
                    "input.productEditor",
                    ".variant-price",
                    function () {
                        const key = this.dataset.variantKey;

                        const variant = productVariantState.variants.find(
                            item => item.key === key
                        );

                        if (variant) {
                            variant.price = this.value;
                        }
                    }
                );

            // ----------------------------------------------------
            // VARIANT WEIGHT
            // ----------------------------------------------------

            $form
                .off("input.productEditor", ".variant-weight")
                .on(
                    "input.productEditor",
                    ".variant-weight",
                    function () {
                        const key = this.dataset.variantKey;

                        const variant = productVariantState.variants.find(
                            item => item.key === key
                        );

                        if (variant) {
                            variant.weight = this.value;
                        }
                    }
                );

            // ----------------------------------------------------
            // VARIANT STOCK
            // ----------------------------------------------------

            $form
                .off("input.productEditor", ".variant-stock")
                .on(
                    "input.productEditor",
                    ".variant-stock",
                    function () {
                        const key = this.dataset.variantKey;

                        const variant = productVariantState.variants.find(
                            item => item.key === key
                        );

                        if (variant) {
                            variant.stock = this.value;
                        }
                    }
                );

            // ----------------------------------------------------
            // VARIANT SKU
            // ----------------------------------------------------

            $form
                .off("input.productEditor", ".variant-sku")
                .on(
                    "input.productEditor",
                    ".variant-sku",
                    function () {
                        const key = this.dataset.variantKey;

                        const variant = productVariantState.variants.find(
                            item => item.key === key
                        );

                        if (variant) {
                            variant.sku = this.value;
                        }
                    }
                );

            // ----------------------------------------------------
            // APPLY DEFAULT VALUES TO ALL VARIANTS
            // ----------------------------------------------------

            $form
                .off("click.productEditor", "#btn-apply-all")
                .on(
                    "click.productEditor",
                    "#btn-apply-all",
                    function (event) {
                        event.preventDefault();

                        applyDefaultVariantValues();
                    }
                );
        }

        // ========================================================
        // APPLY DEFAULT VALUES
        // ========================================================

        function applyDefaultVariantValues() {
            const price = elements.variantDefaultPrice
                ? $(elements.variantDefaultPrice).val()
                : "";

            const stock = elements.variantDefaultStock
                ? $(elements.variantDefaultStock).val()
                : "";

            const weight = elements.variantDefaultWeight
                ? $(elements.variantDefaultWeight).val()
                : "";

            productVariantState.variants.forEach(variant => {
                variant.price = price;
                variant.stock = stock;
                variant.weight = weight;
            });

            const $form = $(elements.form);

            $form.find(".variant-price").each(function () {
                const variant = productVariantState.variants.find(
                    item => item.key === this.dataset.variantKey
                );

                if (variant) {
                    this.value = variant.price;
                }
            });

            $form.find(".variant-stock").each(function () {
                const variant = productVariantState.variants.find(
                    item => item.key === this.dataset.variantKey
                );

                if (variant) {
                    this.value = variant.stock;
                }
            });

            $form.find(".variant-weight").each(function () {
                const variant = productVariantState.variants.find(
                    item => item.key === this.dataset.variantKey
                );

                if (variant) {
                    this.value = variant.weight;
                }
            });
        }

        // ========================================================
        // GET STATE
        // ========================================================

        function getState() {
            syncProductImageOrder();
            syncOptionsFromForm();

            const defaultVariant = {
                id: elements.variantDefaultId
                    ? $(elements.variantDefaultId).val()
                    : "",

                sku: elements.variantDefaultSku
                    ? $(elements.variantDefaultSku).val()
                    : "",

                price: elements.variantDefaultPrice
                    ? $(elements.variantDefaultPrice).val()
                    : "",

                weight: elements.variantDefaultWeight
                    ? $(elements.variantDefaultWeight).val()
                    : "",

                stock: elements.variantDefaultStock
                    ? $(elements.variantDefaultStock).val()
                    : 0
            };

            const variantImages = Array.from(
                variantImageGroups.entries()
            ).map(([key, group]) => ({
                key,
                image: group.image
                    ? { ...group.image }
                    : null,

                pendingMediaId: group.pendingMediaId ?? null
            }));

            return {
                mode,

                productImages: getProductImages(),

                description: getQuillHtml(),

                tags: getTags(),

                defaultVariant,

                options: productVariantState.options.map(option => ({
                    name: option.name,
                    values: [...option.values]
                })),

                variants: productVariantState.variants.map(variant => ({
                    ...variant,

                    options: {
                        ...variant.options
                    },

                    image: variant.image
                        ? { ...variant.image }
                        : null
                })),

                variantImages,

                metaTitle: elements.metaTitle
                    ? $(elements.metaTitle).val()
                    : "",

                metaDescription: elements.metaDescription
                    ? $(elements.metaDescription).val()
                    : "",

                metaKeywords: elements.metaKeywords
                    ? $(elements.metaKeywords).val()
                    : "",

                canonicalUrl: elements.canonicalUrl
                    ? $(elements.canonicalUrl).val()
                    : "",

                noIndex: elements.noIndex
                    ? $(elements.noIndex).is(":checked")
                    : false
            };
        }

        // ========================================================
        // GETTERS
        // ========================================================

        function getOptions() {
            return syncOptionsFromForm();
        }

        function getVariants() {
            return productVariantState.variants;
        }

        function getVariantImageGroups() {
            return variantImageGroups;
        }

        function getVariantFilePonds() {
            return variantFilePonds;
        }

        function getQuill() {
            return quill;
        }

        // ========================================================
        // DESTROY ALL VARIANT FILEPONDS
        // ========================================================

        function destroyAllVariantFilePonds() {
            Array.from(variantFilePonds.keys()).forEach(imageKey => {
                destroyVariantFilePond(imageKey);
            });

            variantFilePonds.clear();
        }

        // ========================================================
        // DESTROY
        // ========================================================

        function destroy() {
            // ----------------------------------------------------
            // EVENTS
            // ----------------------------------------------------

            if (elements.form) {
                $(elements.form).off(".productEditor");
            }

            if (elements.saveCrop) {
                $(elements.saveCrop).off(".productEditor");
            }

            // ----------------------------------------------------
            // CROPPER
            // ----------------------------------------------------

            closeCropper();

            // ----------------------------------------------------
            // SORTABLE
            // ----------------------------------------------------

            if (productImageSortable) {
                try {
                    productImageSortable.destroy();
                } catch (error) {
                    console.warn(
                        "Destroy product image Sortable error:",
                        error
                    );
                }

                productImageSortable = null;
            }

            // ----------------------------------------------------
            // PRODUCT FILEPOND
            // ----------------------------------------------------

            if (productImagePond) {
                try {
                    productImagePond.destroy();
                } catch (error) {
                    console.warn(
                        "Destroy product FilePond error:",
                        error
                    );
                }

                productImagePond = null;
            }

            // ----------------------------------------------------
            // PRODUCT IMAGE PREVIEW URLS
            // ----------------------------------------------------

            revokeAllProductImagePreviewUrls();

            // ----------------------------------------------------
            // VARIANT FILEPONDS
            // ----------------------------------------------------

            destroyAllVariantFilePonds();

            // ----------------------------------------------------
            // OPTION ITEMS
            // ----------------------------------------------------

            getOptionList()
                .children("[data-repeater-item]")
                .each(function () {
                    destroyOptionItem($(this));
                });

            // ----------------------------------------------------
            // PRODUCT TAGIFY
            // ----------------------------------------------------

            if (productTags) {
                try {
                    productTags.destroy();
                } catch (error) {
                    console.warn(
                        "Destroy product Tagify error:",
                        error
                    );
                }

                productTags = null;
            }

            if (elements.tags) {
                elements.tags._productTagify = null;
            }

            // ----------------------------------------------------
            // SELECT2
            // ----------------------------------------------------

            destroyFormSelect2();

            // ----------------------------------------------------
            // DATATABLE
            // ----------------------------------------------------

            if (
                elements.variantsTable &&
                $.fn.DataTable &&
                $.fn.DataTable.isDataTable(elements.variantsTable)
            ) {
                $(elements.variantsTable)
                    .DataTable()
                    .clear()
                    .destroy();
            }

            variantDataTable = null;

            // ----------------------------------------------------
            // QUILL
            // ----------------------------------------------------

            if (quill) {
                try {
                    quill.disable();
                } catch (error) {
                    console.warn("Destroy Quill error:", error);
                }

                quill = null;
            }

            // ----------------------------------------------------
            // RESET STATE
            // ----------------------------------------------------

            productImages = [];

            productVariantState.options = [];
            productVariantState.variants = [];

            variantImageGroups.clear();
            variantFilePonds.clear();

            isRestoring = false;
            isRestoringOptions = false;
            isRestoringProductImages = false;
            isSavingCrop = false;

            initialized = false;
            mode = "create";
            elements = {};
        }

        // ========================================================
        // PUBLIC API
        // ========================================================

        const api = {
            init,
            restore,
            destroy,

            getState,
            getProductImages,
            getProductImagePond,

            getTags,
            getOptions,
            getVariants,

            getVariantImageGroups,
            getVariantFilePonds,

            getQuill,

            generateVariants,
            syncOptionsFromForm,
            updateOptionNames,
            updateApplyButton,

            loadProductCategories,
            loadAttributes
        };

        return api;

    })();

    window.ProductEditor = ProductEditor;

})(window, jQuery);