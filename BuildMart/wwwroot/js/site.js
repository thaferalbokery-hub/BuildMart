// BuildMart client-side helpers
(function () {
    'use strict';

    // Auto-dismiss alerts after 6 seconds.
    document.addEventListener('DOMContentLoaded', function () {
        setTimeout(function () {
            document.querySelectorAll('.alert-dismissible').forEach(function (alert) {
                alert.classList.remove('show');
                setTimeout(function () { alert.remove(); }, 300);
            });
        }, 6000);

        // Interactive star rating control on the product details page.
        document.querySelectorAll('.rating-input').forEach(function (group) {
            var labels = group.querySelectorAll('label');

            function paint(value) {
                labels.forEach(function (label) {
                    var labelValue = parseInt(label.getAttribute('data-value'), 10);
                    label.classList.toggle('active', labelValue <= value);
                });
            }

            labels.forEach(function (label) {
                label.addEventListener('click', function () {
                    var value = parseInt(label.getAttribute('data-value'), 10);
                    var input = group.querySelector('input[type="radio"][value="' + value + '"]');
                    if (input) {
                        input.checked = true;
                    }
                    paint(value);
                });
            });

            var checked = group.querySelector('input[type="radio"]:checked');
            paint(checked ? parseInt(checked.value, 10) : 0);
        });

        // Confirm destructive actions.
        document.querySelectorAll('[data-confirm]').forEach(function (element) {
            element.addEventListener('submit', function (event) {
                if (!window.confirm(element.getAttribute('data-confirm'))) {
                    event.preventDefault();
                }
            });
        });

        // Quantity stepper controls in the shopping cart.
        document.querySelectorAll('[data-qty-step]').forEach(function (button) {
            button.addEventListener('click', function () {
                var targetId = button.getAttribute('data-target');
                var input = document.getElementById(targetId);
                if (!input) {
                    return;
                }

                var step = parseInt(button.getAttribute('data-qty-step'), 10);
                var max = parseInt(input.getAttribute('max'), 10) || 9999;
                var next = (parseInt(input.value, 10) || 1) + step;

                if (next < 1) { next = 1; }
                if (next > max) { next = max; }

                input.value = next;
            });
        });
    });
})();