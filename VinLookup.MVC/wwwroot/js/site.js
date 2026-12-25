// VIN inputs: upper case, no spaces or dashes. The length and the I/O/Q rule are in the pattern attribute.
document.querySelectorAll('.vin-input').forEach(input => {
    const clean = text => text.replace(/[\s-]/g, '').toUpperCase();

    input.addEventListener('input', () => {
        const caret = clean(input.value.slice(0, input.selectionStart)).length;
        input.value = clean(input.value);
        input.setSelectionRange(caret, caret);
    });
});

// Loading state of a button or link: disabled, with a spinner in front of the text.
function startLoading(element, text) {
    if (element.dataset.originalText !== undefined) return;
    element.dataset.originalText = element.textContent;

    const spinner = document.createElement('span');
    spinner.className = 'spinner-border spinner-border-sm me-2';
    spinner.setAttribute('aria-hidden', 'true');
    element.replaceChildren(spinner, text);

    // A link has no disabled property; Bootstrap styles the class and ignores further clicks.
    if (element instanceof HTMLButtonElement) element.disabled = true;
    else element.classList.add('disabled');
}

function stopLoading(element) {
    if (element.dataset.originalText === undefined) return;
    element.textContent = element.dataset.originalText;
    delete element.dataset.originalText;
    if (element instanceof HTMLButtonElement) element.disabled = false;
    else element.classList.remove('disabled');
}

document.querySelectorAll('form.needs-validation').forEach(form => {
    form.addEventListener('submit', event => {
        form.classList.add('was-validated');
        if (!form.checkValidity()) {
            event.preventDefault();
            return;
        }

        const button = form.querySelector('[data-loading-text]');
        if (button) startLoading(button, button.dataset.loadingText);
        form.querySelector('[data-loading-note]')?.classList.remove('d-none');
    });
});

// A download does not leave the page, so nothing reports its end; the link comes back after 5 seconds.
document.querySelectorAll('[data-loading-link]').forEach(link => {
    link.addEventListener('click', () => {
        startLoading(link, link.textContent);
        setTimeout(() => stopLoading(link), 5000);
    });
});

// The browser can restore the page as it was left when the user navigates back.
window.addEventListener('pageshow', () => {
    document.querySelectorAll('[data-loading-text], [data-loading-link]').forEach(stopLoading);
    document.querySelectorAll('[data-loading-note]').forEach(note => note.classList.add('d-none'));
});

// Parts that are slow to load: the page shows a placeholder, which is replaced by the HTML of the given URL.
document.querySelectorAll('[data-fragment-url]').forEach(async element => {
    try {
        const response = await fetch(element.dataset.fragmentUrl);
        if (!response.ok) throw new Error(`Status ${response.status}`);
        element.innerHTML = await response.text();
    } catch {
        element.textContent = element.dataset.fragmentError;
    }
});
