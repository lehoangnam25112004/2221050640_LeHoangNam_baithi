(() => {
    const toastElement = document.getElementById("app-toast");

    function showToast(message, succeeded) {
        if (!toastElement) {
            return;
        }

        toastElement.classList.remove("text-bg-success", "text-bg-danger");
        toastElement.classList.add(succeeded ? "text-bg-success" : "text-bg-danger");
        toastElement.querySelector(".toast-body").textContent = message;
        bootstrap.Toast.getOrCreateInstance(toastElement).show();
    }

    function getCurrentPage(section) {
        const pageElement = section.querySelector("[data-current-page]");
        return Number(pageElement?.dataset.currentPage || 1);
    }

    async function loadTable(section, page) {
        const target = section.querySelector(".table-container");
        const searchForm = section.querySelector(".ajax-search-form");
        const parameters = new URLSearchParams(new FormData(searchForm));
        parameters.set("page", String(page));

        try {
            const response = await fetch(`${section.dataset.tableUrl}?${parameters}`, {
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            if (!response.ok) {
                throw new Error("Không thể tải danh sách. Vui lòng thử lại.");
            }
            target.innerHTML = await response.text();
        } catch (error) {
            showToast(error.message || "Không thể tải danh sách.", false);
        }
    }

    function showValidationErrors(form, payload) {
        const summary = form.querySelector(".ajax-validation-summary");
        const errorMap = payload.errors || {};
        const messages = [];

        form.querySelectorAll("[data-valmsg-for]").forEach(element => {
            element.textContent = "";
            element.classList.remove("field-validation-error");
            element.classList.add("field-validation-valid");
        });
        form.querySelectorAll(".is-invalid").forEach(element => element.classList.remove("is-invalid"));

        Object.entries(errorMap).forEach(([field, errors]) => {
            const fieldErrors = Array.isArray(errors) ? errors : [errors];
            messages.push(...fieldErrors);
            if (!field) {
                return;
            }

            const input = form.querySelector(`[name="${CSS.escape(field)}"]`);
            const validationMessage = form.querySelector(`[data-valmsg-for="${CSS.escape(field)}"]`);
            input?.classList.add("is-invalid");
            if (validationMessage) {
                validationMessage.textContent = fieldErrors.join(" ");
                validationMessage.classList.remove("field-validation-valid");
                validationMessage.classList.add("field-validation-error");
            }
        });

        if (summary) {
            summary.textContent = messages.length ? messages.join(" ") : payload.message;
            summary.classList.remove("d-none");
        }
    }

    document.addEventListener("click", async event => {
        const modalLink = event.target.closest("[data-modal-url]");
        if (modalLink) {
            event.preventDefault();
            const section = modalLink.closest(".ajax-crud-section");
            const placeholder = section.querySelector("#modal-placeholder");
            try {
                const response = await fetch(modalLink.dataset.modalUrl, {
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });
                if (!response.ok) {
                    throw new Error("Không thể mở biểu mẫu. Vui lòng thử lại.");
                }
                placeholder.innerHTML = await response.text();
                const modalElement = placeholder.querySelector(".modal");
                modalElement.addEventListener("hidden.bs.modal", () => {
                    placeholder.replaceChildren();
                }, { once: true });
                bootstrap.Modal.getOrCreateInstance(modalElement).show();
                const form = modalElement.querySelector("form");
                if (form && window.jQuery?.validator?.unobtrusive) {
                    window.jQuery.validator.unobtrusive.parse(form);
                }
            } catch (error) {
                showToast(error.message || "Không thể mở biểu mẫu.", false);
            }
            return;
        }

        const pageLink = event.target.closest(".pagination [data-page]");
        if (pageLink) {
            event.preventDefault();
            const section = pageLink.closest(".ajax-crud-section");
            if (!pageLink.closest(".page-item").classList.contains("disabled")) {
                await loadTable(section, Number(pageLink.dataset.page));
            }
        }
    });

    document.addEventListener("submit", async event => {
        const searchForm = event.target.closest(".ajax-search-form");
        if (searchForm) {
            event.preventDefault();
            await loadTable(searchForm.closest(".ajax-crud-section"), 1);
            return;
        }

        const form = event.target.closest(".ajax-crud-form");
        if (!form) {
            return;
        }
        event.preventDefault();
        if (window.jQuery && !window.jQuery(form).valid()) {
            return;
        }

        const submitButton = form.querySelector('[type="submit"]');
        if (submitButton) {
            submitButton.disabled = true;
        }

        try {
            const response = await fetch(form.action, {
                method: form.method,
                body: new FormData(form),
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            const payload = await response.json();
            if (!response.ok) {
                showValidationErrors(form, payload);
                return;
            }

            const section = form.closest(".ajax-crud-section");
            const modal = bootstrap.Modal.getInstance(form.closest(".modal"));
            modal?.hide();
            showToast(payload.message || "Đã lưu dữ liệu.", true);
            await loadTable(section, getCurrentPage(section));
        } catch {
            showToast("Không thể lưu dữ liệu do lỗi kết nối. Vui lòng thử lại.", false);
        } finally {
            if (submitButton) {
                submitButton.disabled = false;
            }
        }
    });
})();
