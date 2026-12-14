
'use strict';

(() => {
    const CheckoutAddress = {
        elements: {},

        state: {
            selectedAddressId: null,
            pendingAddressId: null,
            originalValues: null
        },

        init() {
            this.cacheElements();

            if (!this.elements.form) return;

            if (this.elements.selectedAddressId) {
                this.state.selectedAddressId =
                    this.elements.selectedAddressId.value;
            }

            this.bindEvents();
        },

        cacheElements() {
            const get = id => document.getElementById(id);

            this.elements = {
                form: get('checkoutForm'),
                savedAddress: get('checkoutSavedAddress'),
                addressForm: get('checkoutAddressForm'),

                selectedAddressId: get('SelectedShippingAddressId'),

                editButton: get('editCheckoutAddress'),
                cancelButton: get('cancelEditCheckoutAddress'),
                applyButton: get('applyEditCheckoutAddress'),

                changeButton: get('changeCheckoutAddress'),
                modal: get('checkoutAddressModal'),
                closeButton: get('closeCheckoutAddressModal'),
                closeFooterButton: get('closeCheckoutAddressModalFooter'),
                confirmButton: get('confirmCheckoutAddress'),

                addressOptions: document.querySelectorAll(
                    '.checkout-address-option'
                ),

                addressName: get('checkoutAddressName'),
                addressDefault: get('checkoutAddressDefault'),
                recipient: get('checkoutAddressRecipient'),
                phone: get('checkoutAddressPhone'),
                fullAddress: get('checkoutAddressFull'),

                recipientInput: get('ShippingAddress_RecipientName'),
                phoneInput: get('ShippingAddress_Phone'),
                emailInput: get('ShippingAddress_NotificationEmail'),
                addressLineInput: get('shippingAddress'),

                provinceInput: get('shippingProvinceSearch'),
                wardInput: get('shippingWardSearch'),

                provinceCode: get('ShippingAddress_ProvinceCode'),
                wardCode: get('ShippingAddress_WardCode'),
                provinceName: get('shippingProvinceName'),
                wardName: get('shippingWardName'),

                updateSaved: get('UpdateSavedShippingAddress')
            };
        },

        bindEvents() {
            const e = this.elements;

            e.editButton?.addEventListener('click', () => {
                this.openEditForm();
            });

            e.cancelButton?.addEventListener('click', () => {
                this.cancelEdit();
            });

            e.applyButton?.addEventListener('click', () => {
                this.applyEdit();
            });

            e.changeButton?.addEventListener('click', () => {
                this.openModal();
            });

            e.closeButton?.addEventListener('click', () => {
                this.closeModal();
            });

            e.closeFooterButton?.addEventListener('click', () => {
                this.closeModal();
            });

            e.confirmButton?.addEventListener('click', () => {
                this.confirmAddress();
            });

            e.addressOptions.forEach(option => {
                option.addEventListener('click', () => {
                    this.selectPendingAddress(option);
                });
            });

            e.modal?.addEventListener('click', event => {
                if (event.target === e.modal) {
                    this.closeModal();
                }
            });
        },
        async notifyAddressChanged() {
            const provinceCode = this.elements.provinceCode?.value?.trim();
            const wardCode = this.elements.wardCode?.value?.trim();

            // Chưa có địa chỉ hợp lệ thì không tính phí.
            if (!provinceCode || !wardCode) {
                if (window.Checkout) {
                    window.Checkout.state.pricing = null;
                    window.Checkout.updatePlaceOrderButton();
                }

                return;
            }

            if (
                window.Checkout &&
                typeof window.Checkout.calculatePricing === 'function'
            ) {
                await window.Checkout.calculatePricing();
            }
        },

        getAddressValues() {
            const e = this.elements;

            return {
                recipientName: e.recipientInput.value,
                phone: e.phoneInput.value,
                email: e.emailInput.value,
                addressLine: e.addressLineInput.value,
                provinceCode: e.provinceCode.value,
                wardCode: e.wardCode.value,
                province: e.provinceName.value,
                ward: e.wardName.value
            };
        },

        async setAddressValues(address) {
            const e = this.elements;

            e.recipientInput.value = address.recipientName || '';
            e.phoneInput.value = address.phone || '';
            e.addressLineInput.value = address.addressLine || '';

            const ready = await this.waitForAddressPicker();

            if (!ready) return false;

            const success = await window.setCheckoutAddress(
                address.provinceCode,
                address.wardCode
            );

            if (!success) {
                console.error('Không thể đồng bộ tỉnh/phường của địa chỉ.');
                return false;
            }

            return true;
        },

        async waitForAddressPicker() {
            for (let i = 0; i < 50; i++) {
                if (typeof window.setCheckoutAddress === 'function' &&
                    document.querySelector('#shippingProvinceSearch')?._addressPicker) {
                    return true;
                }

                await new Promise(resolve => requestAnimationFrame(resolve));
            }

            return false;
        },

        getAddressFromOption(option) {
            return {
                id: option.dataset.addressId,
                name: option.dataset.addressName,
                recipientName: option.dataset.recipient,
                phone: option.dataset.phone,
                addressLine: option.dataset.addressLine,
                provinceCode: option.dataset.provinceCode,
                wardCode: option.dataset.wardCode,
                province: option.dataset.province,
                ward: option.dataset.ward,
                isDefault: option.dataset.default === 'true'
            };
        },

        openEditForm() {
            this.state.originalValues = this.getAddressValues();

            this.elements.addressForm.classList.remove('hidden');

            this.elements.editButton.classList.add('hidden');

            this.elements.addressForm.scrollIntoView({
                behavior: 'smooth',
                block: 'nearest'
            });
        },

        async cancelEdit() {
            if (this.state.originalValues) {
                const success = await this.setAddressValues(
                    this.state.originalValues
                );

                if (!success) {
                    alert('Không thể khôi phục địa chỉ ban đầu.');
                    return;
                }

                await this.notifyAddressChanged();
            }

            if (this.elements.updateSaved) {
                this.elements.updateSaved.checked = false;
            }

            this.closeEditForm();
        },

        async applyEdit() {
            const e = this.elements;

            const fields = [
                e.recipientInput,
                e.phoneInput,
                e.emailInput,
                e.addressLineInput
            ];

            for (const field of fields) {
                if (!field.checkValidity()) {
                    field.reportValidity();
                    field.focus();
                    return;
                }
            }

            if (
                !e.provinceCode.value ||
                !e.wardCode.value ||
                !e.provinceName.value ||
                !e.wardName.value
            ) {
                alert('Vui lòng chọn tỉnh/thành phố và phường/xã.');
                return;
            }

            const address = this.getAddressValues();

            const editedInput = document.getElementById(
                'ShippingAddressEdited'
            );

            if (editedInput) {
                editedInput.value = 'true';
            }

            this.renderAddress({
                name: e.addressName.textContent.trim(),
                recipientName: address.recipientName,
                phone: address.phone,
                addressLine: address.addressLine,
                province: address.province,
                ward: address.ward,
                isDefault: false
            });

            // Tính lại giá sau khi địa chỉ đã được áp dụng.
            await this.notifyAddressChanged();
            this.closeEditForm();
        },

        closeEditForm() {
            this.elements.addressForm.classList.add('hidden');
            this.elements.editButton.classList.remove('hidden');
        },

        openModal() {
            this.state.pendingAddressId = this.state.selectedAddressId;

            this.updatePendingSelection();

            this.elements.modal.classList.remove('hidden');
            this.elements.modal.classList.add('flex');
        },

        closeModal() {
            this.elements.modal.classList.add('hidden');
            this.elements.modal.classList.remove('flex');
        },

        selectPendingAddress(option) {
            this.state.pendingAddressId = option.dataset.addressId;

            this.updatePendingSelection();
        },

        updatePendingSelection() {
            this.elements.addressOptions.forEach(option => {
                const selected =
                    option.dataset.addressId === this.state.pendingAddressId;

                option.classList.toggle('border-[#1F9345]', selected);
                option.classList.toggle('bg-[#f3faf0]', selected);
                option.classList.toggle('border-gray-200', !selected);
                option.classList.toggle('bg-white', !selected);
            });
        },

        async confirmAddress() {
            const option = Array.from(this.elements.addressOptions)
                .find(x =>
                    x.dataset.addressId === this.state.pendingAddressId
                );

            if (!option) return;

            const address = this.getAddressFromOption(option);

            const success = await this.setAddressValues(address);

            if (!success) {
                alert('Không thể cập nhật địa chỉ. Vui lòng thử lại.');
                return;
            }

            this.state.selectedAddressId = address.id;
            this.elements.selectedAddressId.value = address.id;

            // Địa chỉ được chọn lại từ sổ địa chỉ, chưa chỉnh sửa riêng.
            const editedInput = document.getElementById('ShippingAddressEdited');

            if (editedInput) {
                editedInput.value = 'false';
            }

            this.renderAddress(address);
            await this.notifyAddressChanged();
            if (this.elements.updateSaved) {
                this.elements.updateSaved.checked = false;
            }

            this.closeEditForm();
            this.closeModal();
        },

        renderAddress(address) {
            const e = this.elements;

            e.addressName.textContent = address.name || '';

            e.recipient.textContent = address.recipientName || '';
            e.phone.textContent = address.phone || '';

            e.fullAddress.textContent = [
                address.addressLine,
                address.ward,
                address.province
            ].filter(Boolean).join(', ');

            if (address.isDefault) {
                if (!e.addressDefault) {
                    const badge = document.createElement('span');
                    badge.id = 'checkoutAddressDefault';
                    badge.className = 'text-xs text-gray-500';
                    badge.textContent = 'Mặc định';

                    e.addressName.after(badge);
                }
            } else {
                e.addressDefault?.remove();
            }
        }
    };
    window.CheckoutAddress = CheckoutAddress;
    document.addEventListener('DOMContentLoaded', () => {
        CheckoutAddress.init();
    });
})();
