
/// Checkout Address Picker - Vietnam Administrative API v2
(function () {
    'use strict';

    const API_PROVINCES = 'https://provinces.open-api.vn/api/v2/p/';

    let provinces = [];
    const wardsCache = new Map();
    let provincesPromise = null;

    function initAddressPicker(container = document) {
        const provinceSearch = container.querySelector('#shippingProvinceSearch');
        const provinceDropdown = container.querySelector('#shippingProvinceDropdown');
        const provinceOptions = container.querySelector('#shippingProvinceOptions');

        const wardSearch = container.querySelector('#shippingWardSearch');
        const wardDropdown = container.querySelector('#shippingWardDropdown');
        const wardOptions = container.querySelector('#shippingWardOptions');

        const provinceCodeInput = container.querySelector('#ShippingAddress_ProvinceCode');
        const wardCodeInput = container.querySelector('#ShippingAddress_WardCode');

        const provinceNameInput = container.querySelector('#shippingProvinceName');
        const wardNameInput = container.querySelector('#shippingWardName');

        if (
            !provinceSearch ||
            !provinceDropdown ||
            !provinceOptions ||
            !wardSearch ||
            !wardDropdown ||
            !wardOptions ||
            !provinceCodeInput ||
            !wardCodeInput ||
            !provinceNameInput ||
            !wardNameInput
        ) {
            return;
        }

        if (provinceSearch.dataset.initialized === 'true') {
            return;
        }

        provinceSearch.dataset.initialized = 'true';

        let selectedProvince = null;
        let selectedWard = null;

        let provinceRequestVersion = 0;
        let wardRequestVersion = 0;

        let activeProvinceIndex = -1;
        let activeWardIndex = -1;

        let filteredProvinces = [];
        let filteredWards = [];
        let restorePromise = null;

        function normalize(value = '') {
            return String(value)
                .normalize('NFD')
                .replace(/[\u0300-\u036f]/g, '')
                .replace(/đ/g, 'd')
                .replace(/Đ/g, 'd')
                .toLowerCase()
                .trim();
        }

        function escapeHtml(value) {
            return String(value ?? '').replace(/[&<>"']/g, char => ({
                '&': '&amp;',
                '<': '&lt;',
                '>': '&gt;',
                '"': '&quot;',
                "'": '&#39;'
            })[char]);
        }

        function fetchJson(url) {
            return fetch(url, {
                method: 'GET',
                headers: {
                    Accept: 'application/json'
                }
            }).then(response => {
                if (!response.ok) {
                    throw new Error(`API trả về HTTP ${response.status}`);
                }

                return response.json();
            });
        }

        async function loadProvinces(forceReload = false) {
            if (provinces.length && !forceReload) {
                return provinces;
            }

            if (provincesPromise && !forceReload) {
                return provincesPromise;
            }

            provincesPromise = (async () => {
                const data = await fetchJson(API_PROVINCES);

                if (!Array.isArray(data)) {
                    throw new Error('Dữ liệu tỉnh/thành không hợp lệ.');
                }

                provinces = data
                    .filter(x => x.code != null && x.name)
                    .map(x => ({
                        code: String(x.code),
                        name: x.name
                    }))
                    .sort((a, b) => a.name.localeCompare(b.name, 'vi'));

                return provinces;
            })();

            try {
                return await provincesPromise;
            } catch (error) {
                provincesPromise = null;
                throw error;
            }
        }

        async function loadWards(provinceCode, forceReload = false) {
            const code = String(provinceCode);

            if (wardsCache.has(code) && !forceReload) {
                return wardsCache.get(code);
            }

            const data = await fetchJson(
                `${API_PROVINCES}${encodeURIComponent(code)}?depth=2`
            );

            const wards = Array.isArray(data)
                ? data
                : data?.wards;

            if (!Array.isArray(wards)) {
                throw new Error('Dữ liệu phường/xã không hợp lệ.');
            }

            const result = wards
                .filter(x => x.code != null && x.name)
                .map(x => ({
                    code: String(x.code),
                    name: x.name
                }))
                .sort((a, b) => a.name.localeCompare(b.name, 'vi'));

            wardsCache.set(code, result);

            return result;
        }

        function openDropdown(dropdown, input) {
            dropdown.classList.remove('hidden');
            input.setAttribute('aria-expanded', 'true');
        }

        function closeDropdown(dropdown, input) {
            dropdown.classList.add('hidden');
            input.setAttribute('aria-expanded', 'false');
        }

        function closeAll() {
            closeDropdown(provinceDropdown, provinceSearch);
            closeDropdown(wardDropdown, wardSearch);
        }

        function setMessage(container, message, retry = null) {
            container.replaceChildren();

            const wrapper = document.createElement('div');
            wrapper.className = 'px-3 py-4 text-center text-sm text-gray-500';
            wrapper.textContent = message;

            container.appendChild(wrapper);

            if (retry) {
                const button = document.createElement('button');
                button.type = 'button';
                button.className =
                    'mt-2 w-full rounded-lg px-3 py-2 text-sm font-semibold text-[#1F9345] hover:bg-green-50';
                button.textContent = 'Thử tải lại';
                button.addEventListener('click', retry);

                container.appendChild(button);
            }
        }

        function renderOptions(container, items, selectedCode, onSelect) {
            container.replaceChildren();

            if (!items.length) {
                setMessage(container, 'Không tìm thấy kết quả.');
                return;
            }

            items.forEach((item, index) => {
                const button = document.createElement('button');

                button.type = 'button';
                button.role = 'option';
                button.dataset.index = String(index);
                button.setAttribute(
                    'aria-selected',
                    item.code === selectedCode ? 'true' : 'false'
                );

                button.className = [
                    'flex w-full items-center justify-between gap-3 rounded-lg px-3 py-3 text-left text-sm transition',
                    item.code === selectedCode
                        ? 'bg-[#edf7e9] font-semibold text-[#1F9345]'
                        : 'text-gray-700 hover:bg-green-50 hover:text-[#1F9345]'
                ].join(' ');

                const name = document.createElement('span');
                name.textContent = item.name;

                button.appendChild(name);

                if (item.code === selectedCode) {
                    const icon = document.createElement('i');
                    icon.className = 'ph ph-check text-lg text-[#1F9345]';
                    button.appendChild(icon);
                }

                button.addEventListener('click', () => {
                    onSelect(item);
                });

                container.appendChild(button);
            });
        }

        function updateAddressHiddenFields() {
            const provinceCode = selectedProvince?.code;

            provinceCodeInput.value = provinceCode
                ? String(provinceCode).padStart(2, '0')
                : '';

            wardCodeInput.value = selectedWard?.code
                ? String(selectedWard.code).padStart(5, '0')
                : '';

            provinceNameInput.value = selectedProvince?.name ?? '';
            wardNameInput.value = selectedWard?.name ?? '';
        }
        function notifyCheckoutAddressChanged() {
            const isCheckout = container === document
                ? !!document.querySelector('#checkoutForm')
                : !!container.closest?.('#checkoutForm');

            if (!isCheckout) return;

            document.dispatchEvent(new CustomEvent('checkout:address-changed', {
                detail: {
                    provinceCode: provinceCodeInput.value,
                    wardCode: wardCodeInput.value
                }
            }));
        }
        function resetWard() {
            selectedWard = null;

            wardSearch.value = '';
            wardSearch.disabled = !selectedProvince;

            wardSearch.placeholder = selectedProvince
                ? 'Chọn phường/xã'
                : 'Vui lòng chọn tỉnh/thành phố';

            wardSearch.classList.toggle('bg-gray-50', !selectedProvince);
            wardSearch.classList.toggle('bg-white', !!selectedProvince);

            wardOptions.replaceChildren();

            closeDropdown(wardDropdown, wardSearch);
        }

        function renderProvinces(keyword = '') {
            const query = normalize(keyword);

            filteredProvinces = provinces.filter(item =>
                normalize(item.name).includes(query)
            );

            activeProvinceIndex = -1;

            renderOptions(
                provinceOptions,
                filteredProvinces,
                selectedProvince?.code,
                selectProvince
            );
        }

        function renderWards(keyword = '') {
            const query = normalize(keyword);

            filteredWards = (wardsCache.get(selectedProvince?.code) ?? [])
                .filter(item => normalize(item.name).includes(query));

            activeWardIndex = -1;

            renderOptions(
                wardOptions,
                filteredWards,
                selectedWard?.code,
                selectWard
            );
        }

        async function openProvinceDropdown() {
            closeDropdown(wardDropdown, wardSearch);

            openDropdown(provinceDropdown, provinceSearch);

            if (!provinces.length) {
                setMessage(provinceOptions, 'Đang tải tỉnh/thành phố...');

                try {
                    await loadProvinces();
                    renderProvinces(provinceSearch.value);
                } catch (error) {
                    console.error(error);

                    setMessage(
                        provinceOptions,
                        'Không thể tải tỉnh/thành phố.',
                        async () => {
                            try {
                                await loadProvinces(true);
                                renderProvinces(provinceSearch.value);
                            } catch (retryError) {
                                console.error(retryError);
                            }
                        }
                    );
                }

                return;
            }

            renderProvinces(provinceSearch.value);
        }

        async function openWardDropdown() {
            if (!selectedProvince) {
                openProvinceDropdown();
                return;
            }

            closeDropdown(provinceDropdown, provinceSearch);

            openDropdown(wardDropdown, wardSearch);

            const version = ++wardRequestVersion;
            const provinceCode = selectedProvince.code;

            setMessage(wardOptions, 'Đang tải phường/xã...');

            try {
                await loadWards(provinceCode);

                if (
                    version !== wardRequestVersion ||
                    selectedProvince?.code !== provinceCode
                ) {
                    return;
                }

                renderWards(wardSearch.value);
            } catch (error) {
                console.error(error);

                if (version !== wardRequestVersion) return;

                setMessage(
                    wardOptions,
                    'Không thể tải phường/xã.',
                    async () => {
                        try {
                            await loadWards(provinceCode, true);

                            if (selectedProvince?.code === provinceCode) {
                                renderWards(wardSearch.value);
                            }
                        } catch (retryError) {
                            console.error(retryError);
                        }
                    }
                );
            }
        }

        function selectProvince(province) {
            const previousProvinceCode = selectedProvince?.code;

            selectedProvince = province;
            provinceSearch.value = province.name;

            // Tỉnh thay đổi thì xóa phường cũ.
            resetWard();

            // Cập nhật hidden inputs trước khi tính phí.
            updateAddressHiddenFields();

            closeDropdown(provinceDropdown, provinceSearch);

            // Chỉ tính lại khi mã tỉnh thực sự thay đổi.
            if (previousProvinceCode !== province.code) {
                notifyCheckoutAddressChanged();
            }

            // Tải danh sách phường để người dùng chọn tiếp.
            openWardDropdown();
        }

        function selectWard(ward) {
            selectedWard = ward;

            wardSearch.value = ward.name;

            updateAddressHiddenFields();

            closeDropdown(wardDropdown, wardSearch);
        }

        function setActiveOption(container, index, maxIndex) {
            if (maxIndex < 0) return -1;

            index = Math.max(0, Math.min(index, maxIndex));

            const buttons = container.querySelectorAll('button[data-index]');

            buttons.forEach(button => {
                button.classList.remove('bg-green-50', 'text-[#1F9345]');

                if (Number(button.dataset.index) === index) {
                    button.classList.add('bg-green-50', 'text-[#1F9345]');
                    button.scrollIntoView({ block: 'nearest' });
                }
            });

            return index;
        }

        function handleKeyboard(event, type) {
            const isProvince = type === 'province';

            const input = isProvince ? provinceSearch : wardSearch;
            const dropdown = isProvince ? provinceDropdown : wardDropdown;
            const container = isProvince ? provinceOptions : wardOptions;

            const items = isProvince ? filteredProvinces : filteredWards;

            let activeIndex = isProvince
                ? activeProvinceIndex
                : activeWardIndex;

            if (event.key === 'ArrowDown') {
                event.preventDefault();

                if (dropdown.classList.contains('hidden')) {
                    if (isProvince) openProvinceDropdown();
                    else openWardDropdown();

                    return;
                }

                activeIndex = setActiveOption(
                    container,
                    activeIndex + 1,
                    items.length - 1
                );
            } else if (event.key === 'ArrowUp') {
                event.preventDefault();

                activeIndex = setActiveOption(
                    container,
                    activeIndex - 1,
                    items.length - 1
                );
            } else if (event.key === 'Enter') {
                if (!dropdown.classList.contains('hidden') && activeIndex >= 0) {
                    event.preventDefault();

                    if (isProvince) {
                        selectProvince(items[activeIndex]);
                    } else {
                        selectWard(items[activeIndex]);
                    }
                }
            } else if (event.key === 'Escape') {
                closeDropdown(dropdown, input);
            }

            if (isProvince) activeProvinceIndex = activeIndex;
            else activeWardIndex = activeIndex;
        }

        // Province events.
        provinceSearch.addEventListener('focus', openProvinceDropdown);

        provinceSearch.addEventListener('input', () => {
            if (selectedProvince &&
                normalize(provinceSearch.value) !== normalize(selectedProvince.name)) {
                selectedProvince = null;

                resetWard();
                updateAddressHiddenFields();
            }

            openDropdown(provinceDropdown, provinceSearch);

            if (provinces.length) {
                renderProvinces(provinceSearch.value);
            } else {
                openProvinceDropdown();
            }
        });

        provinceSearch.addEventListener('keydown', event => {
            handleKeyboard(event, 'province');
        });

        // Ward events.
        wardSearch.addEventListener('focus', () => {
            if (!wardSearch.disabled) {
                openWardDropdown();
            }
        });

        wardSearch.addEventListener('input', () => {
            if (
                selectedWard &&
                normalize(wardSearch.value) !== normalize(selectedWard.name)
            ) {
                selectedWard = null;
                updateAddressHiddenFields();
            }

            if (selectedProvince && wardsCache.has(selectedProvince.code)) {
                openDropdown(wardDropdown, wardSearch);
                renderWards(wardSearch.value);
            } else {
                openWardDropdown();
            }
        });

        wardSearch.addEventListener('keydown', event => {
            handleKeyboard(event, 'ward');
        });

        // Click ngoài dropdown thì đóng.
        document.addEventListener('click', event => {
            if (
                !provinceDropdown.contains(event.target) &&
                event.target !== provinceSearch
            ) {
                closeDropdown(provinceDropdown, provinceSearch);
            }

            if (
                !wardDropdown.contains(event.target) &&
                event.target !== wardSearch
            ) {
                closeDropdown(wardDropdown, wardSearch);
            }
        });

        // Khôi phục địa chỉ khi server trả lại Model.
        async function restoreAddress() {
            const provinceCode = provinceCodeInput.value;
            const wardCode = wardCodeInput.value;

            if (!provinceCode) return;

            try {
                await loadProvinces();

                selectedProvince = provinces.find(
                    x => x.code === String(provinceCode)
                ) ?? null;

                if (!selectedProvince) {
                    updateAddressHiddenFields();
                    return;
                }

                provinceSearch.value = selectedProvince.name;

                wardSearch.disabled = false;
                wardSearch.classList.remove('bg-gray-50');
                wardSearch.classList.add('bg-white');

                await loadWards(selectedProvince.code);

                if (wardCode) {
                    selectedWard = (
                        wardsCache.get(selectedProvince.code) ?? []
                    ).find(x => x.code === String(wardCode)) ?? null;
                }

                wardSearch.value = selectedWard?.name ?? '';

                updateAddressHiddenFields();

            } catch (error) {
                console.error('Không thể khôi phục địa chỉ:', error);
            }
        }

        async function setAddress(provinceCode, wardCode) {
            try {
                const provinceValue = String(provinceCode ?? '').trim();
                const wardValue = String(wardCode ?? '').trim();

                if (!provinceValue || !wardValue) {
                    console.error('Thiếu mã tỉnh hoặc phường:', {
                        provinceCode,
                        wardCode
                    });

                    return false;
                }

                // Đợi quá trình khôi phục dữ liệu ban đầu hoàn tất.
                if (restorePromise) {
                    await restorePromise;
                }

                const provinceList = await loadProvinces();

                const province = provinceList.find(
                    x => String(x.code) === provinceValue
                );

                if (!province) {
                    console.error('Không tìm thấy tỉnh:', {
                        provinceValue,
                        provinces: provinceList
                    });

                    return false;
                }

                const wardList = await loadWards(province.code);

                const ward = wardList.find(
                    x => String(x.code) === wardValue
                );

                if (!ward) {
                    console.error('Không tìm thấy phường thuộc tỉnh:', {
                        provinceCode: province.code,
                        wardValue,
                        wards: wardList
                    });

                    return false;
                }

                selectedProvince = province;
                selectedWard = ward;

                provinceSearch.value = province.name;
                wardSearch.value = ward.name;

                wardSearch.disabled = false;
                wardSearch.placeholder = 'Chọn phường/xã';

                wardSearch.classList.remove('bg-gray-50');
                wardSearch.classList.add('bg-white');

                updateAddressHiddenFields();
                closeAll();

                notifyCheckoutAddressChanged();

                return true;

            } catch (error) {
                console.error('Lỗi thiết lập địa chỉ:', error);
                return false;
            }
        }

        // Chỉ công khai API trên input đã được khởi tạo.
        provinceSearch._addressPicker = {
            setAddress
        };

        restorePromise = restoreAddress();
    }

    window.initAddressPicker = initAddressPicker;
    window.setCheckoutAddress = async function (provinceCode, wardCode) {
        const provinceSearch = document.querySelector(
            '#shippingProvinceSearch'
        );

        const picker = provinceSearch?._addressPicker;

        if (!picker) return false;

        return await picker.setAddress(provinceCode, wardCode);
    };

    document.addEventListener('DOMContentLoaded', () => {
        initAddressPicker(document);
    });

})();
