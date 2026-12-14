// Shows the consumption and cost while the caretaker types the meter readings
(function () {
    function value(id) {
        var input = document.getElementById(id);
        return input ? parseFloat(input.value) || 0 : 0;
    }

    function peso(amount) {
        return '₱' + amount.toLocaleString('en-PH', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function update() {
        var kwh = value('ElectricCurrent') - value('ElectricPrevious');
        var cum = value('WaterCurrent') - value('WaterPrevious');
        var electric = document.getElementById('electricResult');
        var water = document.getElementById('waterResult');

        if (electric) {
            electric.textContent = kwh < 0
                ? 'The current reading is lower than the previous reading.'
                : 'Consumption: ' + kwh.toLocaleString() + ' kWh  ·  Cost: ' + peso(kwh * value('ElectricRate'));
        }
        if (water) {
            water.textContent = cum < 0
                ? 'The current reading is lower than the previous reading.'
                : 'Consumption: ' + cum.toLocaleString() + ' cu. m.  ·  Cost: ' + peso(cum * value('WaterRate'));
        }
    }

    document.querySelectorAll('.calc').forEach(function (input) {
        input.addEventListener('input', update);
    });
    update();
})();
