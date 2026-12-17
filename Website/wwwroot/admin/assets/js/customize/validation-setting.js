window.handleValidationErrors = function (xhr, form) {
    if (!form) return;

    const response = xhr.responseJSON;

    if (!response?.errors) {
        Toast.error(
            response?.detail ||
            response?.title ||
            "An error occurred."
        );
        return;
    }

    // Xóa validation cũ trước khi hiển thị lỗi mới
    clearValidationErrors(form);

    const summary = form.querySelector("[data-validation-summary]");
    const summaryMessages = [];

    Object.entries(response.errors).forEach(([field, errors]) => {
        const messages = Array.isArray(errors)
            ? errors
            : [String(errors)];

        if (!messages.length) return;

        summaryMessages.push(...messages);

        // Model-level error: không có field cụ thể
        if (!field) return;

        // FilePond
        const filePond = Array.from(
            form.querySelectorAll(".filepond--root[data-filepond-field]")
        ).find(el => el.dataset.filepondField === field);

        if (filePond) {
            filePond.classList.add("is-invalid");
            return;
        }

        // Repeater / Variant Weight
        if (showRepeaterValidationError(form, field, messages)) {
            return;
        }

        // Input / Select / Textarea thông thường
        const input = Array.from(form.elements)
            .find(el => el.name === field);

        if (input) {
            input.classList.add("is-invalid");

            // Select2: hiển thị viền đỏ trên giao diện thực tế
            if ($(input).hasClass("select2-hidden-accessible")) {
                $(input)
                    .next(".select2-container")
                    .find(".select2-selection")
                    .addClass("is-invalid");
            }

            const validationMessage = Array.from(
                form.querySelectorAll("[data-valmsg-for]")
            ).find(el => el.dataset.valmsgFor === field);

            if (validationMessage) {
                validationMessage.textContent = messages.join(" ");
                validationMessage.classList.remove("field-validation-valid");
                validationMessage.classList.add("field-validation-error");
            }
        }
    });

    // Validation summary
    if (summary && summaryMessages.length > 0) {
        const ul = document.createElement("ul");

        summaryMessages.forEach(message => {
            const li = document.createElement("li");
            li.textContent = message;
            ul.appendChild(li);
        });

        summary.appendChild(ul);
        summary.classList.remove("d-none");
    }

    // Nếu không có summary thì vẫn thông báo lỗi model-level
    if (!summary && response.errors[""]) {
        Toast.error(response.errors[""].join(" "));
    }
};

function clearValidationErrors(form) {
    if (!form) return;

    form.querySelectorAll(".is-invalid").forEach(element => {
        element.classList.remove("is-invalid");
    });

    // Xóa trạng thái lỗi trên giao diện Select2
    form.querySelectorAll(".select2-container .select2-selection")
        .forEach(element => {
            element.classList.remove("is-invalid");
        });

    form.querySelectorAll("[data-valmsg-for]").forEach(element => {
        element.textContent = "";
        element.classList.remove("field-validation-error");
        element.classList.add("field-validation-valid");
    });

    // Xóa summary
    const summary = form.querySelector("[data-validation-summary]");

    if (summary) {
        summary.innerHTML = "";
        summary.classList.add("d-none");
    }
}

function showRepeaterValidationError(form, field, messages) {
    // Ví dụ:
    // Options[0].Name
    // Attributes[2].Value
    // Variants[0].Weight

    const match = field.match(
        /^(.+)\[(\d+)\]\.([^.]+)$/
    );

    if (!match) {
        return false;
    }

    const repeaterName = match[1];
    const index = Number(match[2]);
    const property = match[3];

    let item = null;

    // Ưu tiên tìm dòng variant theo index
    if (repeaterName === "Variants") {
        item = form.querySelector(
            `[data-variant-index="${index}"]`
        );
    }

    // Hỗ trợ repeater thông thường
    if (!item) {
        const repeater = Array.from(
            form.querySelectorAll("[data-repeater-list]")
        ).find(el => el.dataset.repeaterList === repeaterName);

        if (repeater) {
            const items = repeater.querySelectorAll(
                ":scope > [data-repeater-item]"
            );

            item = items[index];
        }
    }

    if (!item) {
        return false;
    }

    // Tìm input theo tên property hoặc tên đầy đủ
    const input = Array.from(
        item.querySelectorAll("input, select, textarea")
    ).find(el =>
        el.name === property ||
        el.name === field
    );

    if (input) {
        input.classList.add("is-invalid");
    }

    const validationMessage = Array.from(
        item.querySelectorAll("[data-valmsg-for]")
    ).find(el =>
        el.dataset.valmsgFor === property ||
        el.dataset.valmsgFor === field
    );

    if (validationMessage) {
        validationMessage.textContent = messages.join(" ");
        validationMessage.classList.remove("field-validation-valid");
        validationMessage.classList.add("field-validation-error");
    }

    return !!input || !!validationMessage;
}