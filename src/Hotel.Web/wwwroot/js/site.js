// Cohérence des dates : la date de départ est toujours au moins le lendemain de l'arrivée.
document.addEventListener('DOMContentLoaded', () => {
    const pairs = [
        ['input[name="CheckIn"]', 'input[name="CheckOut"]'],
        ['input[name="checkIn"]', 'input[name="checkOut"]']
    ];
    for (const [inSel, outSel] of pairs) {
        document.querySelectorAll(inSel).forEach(checkIn => {
            const form = checkIn.form;
            const checkOut = form && form.querySelector(outSel);
            if (!checkOut) return;
            const sync = () => {
                if (!checkIn.value) return;
                const next = new Date(checkIn.value);
                next.setDate(next.getDate() + 1);
                const min = next.toISOString().slice(0, 10);
                checkOut.min = min;
                if (!checkOut.value || checkOut.value < min) checkOut.value = min;
            };
            checkIn.addEventListener('change', sync);
            sync();
        });
    }
});
