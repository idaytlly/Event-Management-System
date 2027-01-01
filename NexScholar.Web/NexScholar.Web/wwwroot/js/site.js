(() => {
    "use strict";

    // 1. Logo fallback
    document.querySelectorAll("img[data-fallback-id]").forEach((node) => {
        if (!(node instanceof HTMLImageElement)) return;

        const showFallback = () => {
            const fallbackId = node.getAttribute("data-fallback-id");
            if (!fallbackId) return;
            const fallbackEl = document.getElementById(fallbackId);
            const wrap = node.closest(".ns-brand-logo-wrap");
            if (wrap instanceof HTMLElement) {
                wrap.hidden = true;
            } else {
                node.hidden = true;
            }
            if (fallbackEl instanceof HTMLElement) {
                fallbackEl.hidden = false;
            }
        };

        node.addEventListener("error", showFallback);
        if (node.complete && node.naturalWidth === 0) {
            showFallback();
        }
    });

    // 2. Mobile sidebar drawer
    const sidebar = document.getElementById("nsSidebar");
    const sidebarBackdrop = document.getElementById("nsSidebarBackdrop");
    const sidebarOpenBtn = document.getElementById("nsSidebarToggle");
    const sidebarCloseBtn = document.getElementById("nsSidebarClose");

    const setSidebarOpen = (isOpen) => {
        if (!(sidebar instanceof HTMLElement)) return;
        sidebar.classList.toggle("is-open", isOpen);
        if (sidebarBackdrop instanceof HTMLElement) {
            sidebarBackdrop.classList.toggle("is-open", isOpen);
        }
        if (sidebarOpenBtn instanceof HTMLButtonElement) {
            sidebarOpenBtn.setAttribute("aria-expanded", String(isOpen));
        }
        if (document.body instanceof HTMLElement) {
            document.body.style.overflow = isOpen ? "hidden" : "";
        }
    };

    if (sidebarOpenBtn instanceof HTMLButtonElement) {
        sidebarOpenBtn.addEventListener("click", () => {
            const open = sidebar instanceof HTMLElement && sidebar.classList.contains("is-open");
            setSidebarOpen(!open);
        });
    }
    if (sidebarCloseBtn instanceof HTMLButtonElement) {
        sidebarCloseBtn.addEventListener("click", () => setSidebarOpen(false));
    }
    if (sidebarBackdrop instanceof HTMLElement) {
        sidebarBackdrop.addEventListener("click", () => setSidebarOpen(false));
    }

    // 3. Topbar user dropdown
    const closeAllDropdowns = () => {
        document.querySelectorAll(".ns-dropdown-menu.is-open").forEach((menu) => {
            menu.classList.remove("is-open");
        });
        document.querySelectorAll(".ns-dropdown-trigger[aria-expanded='true']").forEach((trigger) => {
            trigger.setAttribute("aria-expanded", "false");
        });
    };

    document.querySelectorAll("[data-ns-dropdown]").forEach((wrapper) => {
        const trigger = wrapper.querySelector(".ns-dropdown-trigger");
        const menu = wrapper.querySelector(".ns-dropdown-menu");
        if (!(trigger instanceof HTMLButtonElement) || !(menu instanceof HTMLElement)) return;

        trigger.addEventListener("click", (event) => {
            event.stopPropagation();
            const willOpen = !menu.classList.contains("is-open");
            closeAllDropdowns();
            if (willOpen) {
                menu.classList.add("is-open");
                trigger.setAttribute("aria-expanded", "true");
            }
        });
    });

    document.addEventListener("click", (event) => {
        const target = event.target;
        if (target instanceof Element && !target.closest("[data-ns-dropdown]")) {
            closeAllDropdowns();
        }
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape") {
            closeAllDropdowns();
            setSidebarOpen(false);
        }
    });

    // 4. Auth helpers (safe no-ops if not present on the current page)
    document.querySelectorAll("[data-toggle-password]").forEach((btn) => {
        if (!(btn instanceof HTMLButtonElement)) return;
        const targetId = btn.getAttribute("data-toggle-password");
        if (!targetId) return;

        btn.addEventListener("click", () => {
            const input = document.getElementById(targetId);
            if (!(input instanceof HTMLInputElement)) return;
            const show = input.type === "password";
            input.type = show ? "text" : "password";
            btn.setAttribute("aria-label", show ? "Hide password" : "Show password");
            btn.setAttribute("aria-pressed", String(show));
            const icon = btn.querySelector("i");
            if (icon instanceof HTMLElement) {
                icon.className = show ? "bi bi-eye-slash" : "bi bi-eye";
            }
        });
    });

    const termsCheckbox = document.getElementById("agreeTerms");
    const registerBtn = document.getElementById("registerSubmitBtn");
    const termsHint = document.getElementById("termsHint");
    if (termsCheckbox instanceof HTMLInputElement && registerBtn instanceof HTMLButtonElement) {
        const syncTermsGate = () => {
            const accepted = termsCheckbox.checked;
            registerBtn.disabled = !accepted;
            if (termsHint instanceof HTMLElement) {
                termsHint.hidden = accepted;
            }
        };
        termsCheckbox.addEventListener("change", syncTermsGate);
        syncTermsGate();
    }
})();