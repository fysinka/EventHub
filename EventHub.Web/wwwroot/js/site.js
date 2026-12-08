
"use strict";

/* =========================================
   EVENTHUB CLIENT-SIDE INTERACTIONS
   ========================================= */



document.addEventListener("DOMContentLoaded", function () {
    const initializers = [
        initializeHeader,
        initializeRevealAnimations,
        initializeTooltips,
        initializeImageFallbacks,
        initializeEventForm,
        initializePasswordToggles,
        initializePasswordRequirements
    ];

    initializers.forEach(function (initialize) {
        try {
            initialize();
        } catch (error) {
            console.error(`EventHub: ${initialize.name}`, error);
        }
    });
}, { once: true });



/* =========================================
   STICKY HEADER
   ========================================= */

function initializeHeader() {

    const header = document.getElementById("eh-header");

    if (!header) {
        return;
    }

    function updateHeader() {

        header.classList.toggle(
            "is-scrolled",
            window.scrollY > 10
        );

    }

    window.addEventListener(
        "scroll",
        updateHeader,
        { passive: true }
    );

    updateHeader();

}

/* =========================================
   REVEAL ANIMATIONS
   ========================================= */

function initializeRevealAnimations() {

    const elements =
        document.querySelectorAll(".eh-reveal");

    if (elements.length === 0) {
        return;
    }

    const reducedMotion = window.matchMedia(
        "(prefers-reduced-motion: reduce)"
    ).matches;

    if (
        reducedMotion ||
        !("IntersectionObserver" in window)
    ) {
        return;
    }

    const observer = new IntersectionObserver(
        function (entries) {

            entries.forEach(function (entry) {

                if (entry.isIntersecting) {

                    entry.target.classList.add(
                        "eh-visible"
                    );

                    observer.unobserve(entry.target);

                }

            });

        },
        {
            threshold: 0.1
        }
    );

    elements.forEach(function (element) {

        element.classList.add("eh-awaiting-reveal");

        observer.observe(element);

    });

}

/* =========================================
   BOOTSTRAP TOOLTIPS
   ========================================= */

function initializeTooltips() {

    if (
        typeof bootstrap === "undefined" ||
        typeof bootstrap.Tooltip === "undefined"
    ) {
        return;
    }

    const elements = document.querySelectorAll(
        '[data-bs-toggle="tooltip"]'
    );

    elements.forEach(function (element) {

        bootstrap.Tooltip.getOrCreateInstance(element);

    });
}


/* =========================================
   IMAGE FALLBACKS
   ========================================= */
function initializeImageFallbacks() {

    const images = document.querySelectorAll(
        ".eh-fallback-image"
    );

    images.forEach(function (image) {

        function hideBrokenImage() {

            image.hidden = true;

        }

        image.addEventListener(
            "error",
            hideBrokenImage,
            { once: true }
        );

        if (
            image.complete &&
            image.naturalWidth === 0
        ) {

            hideBrokenImage();

        }

    });

}


/* =========================================
   EVENT FORM INTERACTIONS
   ========================================= */
function initializeEventForm() {

    const form =
        document.querySelector(".eh-event-form");

    if (!form) {
        return;
    }

    const titleInput =
        form.querySelector('[name="Title"]');

    const descriptionInput =
        form.querySelector('[name="Description"]');

    const imageInput =
        form.querySelector('[name="ImageUrl"]');

    const titleCounter =
        document.getElementById("eh-title-count");

    const descriptionCounter =
        document.getElementById("eh-description-count");

    const imagePreview =
        document.getElementById("eh-image-preview");

    const imageStatus =
        document.getElementById("eh-image-status");

    /* CHARACTER COUNTERS */

    function initializeCounter(input, counter) {

        if (!input || !counter) {
            return;
        }

        const maximum = input.maxLength;

        function updateCounter() {

            const length = input.value.length;

            counter.textContent =
                `${length} / ${maximum}`;

            counter.classList.toggle(
                "text-danger",
                length > maximum
            );

        }

        input.addEventListener(
            "input",
            updateCounter
        );

        updateCounter();

    }

    initializeCounter(titleInput, titleCounter);

    initializeCounter(descriptionInput, descriptionCounter);

    /* IMAGE PREVIEW */

    if (!imageInput || !imagePreview || !imageStatus) {
        return;
    }

    let previewVersion = 0;

    function updateImagePreview() {

        const currentVersion = ++previewVersion;

        const value = imageInput.value.trim();

        imagePreview.hidden = true;

        imagePreview.removeAttribute("src");

        imageStatus.textContent = "";
        imageStatus.className = "small mt-2 mb-0";

        if (!value) {
            return;
        }

        let imageUrl;

        try {

            imageUrl = value === imageInput.dataset.demoImagePath
                ? new URL(imageInput.dataset.demoImageUrl, window.location.origin)
                : new URL(value);

            if (
                (imageUrl.protocol !== "http:" &&
                    imageUrl.protocol !== "https:") ||
                imageUrl.username || imageUrl.password
            ) {

                throw new Error("Invalid protocol");

            }

        } catch {

            imageStatus.textContent =
                "Въведете валиден HTTP или HTTPS адрес без потребителско име и парола.";

            imageStatus.classList.add("text-danger");

            return;

        }

        imageStatus.textContent =
            "Зареждане на изображението...";

        imageStatus.classList.add("text-muted");

        const testImage = new Image();

        testImage.referrerPolicy = "no-referrer";

        testImage.onload = function () {

            if (currentVersion !== previewVersion) {
                return;
            }

            imagePreview.referrerPolicy = "no-referrer";

            imagePreview.src = imageUrl.href;

            imagePreview.hidden = false;

            imageStatus.textContent =
                "Изображението е заредено успешно.";

            imageStatus.className =
                "small mt-2 mb-0 text-success";

        };

        testImage.onerror = function () {

            if (currentVersion !== previewVersion) {
                return;
            }

            imagePreview.hidden = true;

            imageStatus.textContent =
                "Изображението не може да бъде заредено.";

            imageStatus.className =
                "small mt-2 mb-0 text-danger";

        };

        testImage.src = imageUrl.href;

    }

    imageInput.addEventListener(
        "change",
        updateImagePreview
    );

    imagePreview.addEventListener("error", function () {
        if (imagePreview.hidden) {
            return;
        }

        imagePreview.hidden = true;

        imageStatus.textContent =
            "Изображението не може да бъде заредено.";

        imageStatus.className =
            "small mt-2 mb-0 text-danger";

    });

    updateImagePreview();
}


/* =========================================
   PASSWORD VISIBILITY
   ========================================= */
function initializePasswordToggles() {

    const buttons =
        document.querySelectorAll(
            "[data-password-toggle]"
        );

    buttons.forEach(function (button) {

        const inputId =
            button.dataset.passwordToggle;

        const input =
            document.getElementById(inputId);

        if (!input) {
            return;
        }

        button.addEventListener("click", function () {

            const isVisible =
                input.type === "text";

            input.type =
                isVisible
                    ? "password"
                    : "text";

            button.textContent =
                isVisible
                    ? "Покажи"
                    : "Скрий";

            button.setAttribute(
                "aria-pressed",
                String(!isVisible)
            );

        });

    });

}


/* =========================================
   PASSWORD REQUIREMENTS
   ========================================= */
function initializePasswordRequirements() {

    const registerForm =
        document.getElementById("registerForm");

    if (!registerForm) {
        return;
    }

    const password =
        document.getElementById("Input_Password");

    const confirmation =
        document.getElementById("Input_ConfirmPassword");

    const progress =
        document.getElementById("eh-password-progress");

    const counter =
        document.getElementById("eh-password-count");

    const matchMessage =
        document.getElementById("eh-password-match");

    const ruleElements =
        registerForm.querySelectorAll(
            "[data-password-rule]"
        );

    if (!password || !confirmation ||
        !progress || !counter || !matchMessage) {

        return;

    }

    function updatePasswordMatch() {

        if (!confirmation.value) {

            matchMessage.textContent = "";
            matchMessage.className = "small mt-2";

            return;

        }

        const matches =
            password.value === confirmation.value;

        matchMessage.textContent =
            matches
                ? "Паролите съвпадат."
                : "Паролите не съвпадат.";

        matchMessage.className =
            matches
                ? "small mt-2 text-success"
                : "small mt-2 text-danger";

    }

    function updateRequirements() {

        const value = password.value;
        const minimumLength = Number(password.dataset.valLengthMin);

        const rules = {

            length:
                value.length >= minimumLength,

            uppercase:
                /[A-Z]/.test(value),

            lowercase:
                /[a-z]/.test(value),

            number:
                /[0-9]/.test(value),

            special:
                /[^a-zA-Z0-9]/.test(value)

        };

        let passed = 0;

        ruleElements.forEach(function (element) {

            const rule =
                element.dataset.passwordRule;

            const isValid =
                rules[rule] === true;

            element.classList.toggle(
                "is-valid",
                isValid
            );

            const icon =
                element.querySelector("span");

            if (icon) {

                icon.textContent =
                    isValid ? "✓" : "○";

            }

            if (isValid) {
                passed++;
            }

        });

        const total = ruleElements.length;
        progress.value = passed;

        counter.textContent =
            `${passed} / ${total}`;

        progress.classList.toggle(
            "is-medium",
            passed >= 3 && passed < total
        );

        progress.classList.toggle(
            "is-complete",
            passed === total
        );

        updatePasswordMatch();

    }

    password.addEventListener(
        "input",
        updateRequirements
    );

    confirmation.addEventListener(
        "input",
        updatePasswordMatch
    );

    updateRequirements();
}
