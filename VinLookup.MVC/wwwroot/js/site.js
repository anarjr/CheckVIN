// VIN inputs: upper case, no spaces or dashes. The length and the I/O/Q rule are in the pattern attribute.
document.querySelectorAll('.vin-input').forEach(input => {
    const clean = text => text.replace(/[\s-]/g, '').toUpperCase();

    input.addEventListener('input', () => {
        const caret = clean(input.value.slice(0, input.selectionStart)).length;
        input.value = clean(input.value);
        input.setSelectionRange(caret, caret);
    });
});

document.querySelectorAll('form.needs-validation').forEach(form => {
    form.addEventListener('submit', event => {
        if (!form.checkValidity()) event.preventDefault();
        form.classList.add('was-validated');
    });
});
