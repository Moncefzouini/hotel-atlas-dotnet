document.addEventListener('DOMContentLoaded', function () {
    const arrivee = document.querySelector('input[name="DateArrivee"]');
    const depart = document.querySelector('input[name="DateDepart"]');
    if (!arrivee || !depart) return;

    arrivee.min = new Date().toISOString().slice(0, 10);
    arrivee.addEventListener('change', function () {
        const lendemain = new Date(arrivee.value);
        lendemain.setDate(lendemain.getDate() + 1);
        depart.min = lendemain.toISOString().slice(0, 10);
        if (depart.value < depart.min) depart.value = depart.min;
    });
});
