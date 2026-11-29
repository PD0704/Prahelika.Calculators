// Phone-style keypad for the Basic calculator. It only drives the real form fields; the form works without it.
(function () {
    "use strict";

    var keypad = document.getElementById("keypad");
    var form = document.getElementById("basic-form");
    var operation = document.getElementById("Operation");
    var boxA = document.getElementById("A");
    var boxB = document.getElementById("B");
    if (!keypad || !form || !operation || !boxA || !boxB) {
        return;
    }

    var MAX_LENGTH = 30;
    var OPERATIONS = { add: "Add", subtract: "Subtract", multiply: "Multiply", divide: "Divide" };

    // What a key does to the text of a box. Pure: text in, text out.
    function editBuffer(buffer, key) {
        if (/^\d$/.test(key)) {
            if (buffer === "0") { return key; }
            if (buffer === "-0") { return "-" + key; }
            return buffer.length >= MAX_LENGTH ? buffer : buffer + key;
        }
        if (key === ".") {
            if (buffer.indexOf(".") >= 0) { return buffer; }
            return (buffer === "" || buffer === "-") ? buffer + "0." : buffer + ".";
        }
        if (key === "negate") {
            return buffer.charAt(0) === "-" ? buffer.slice(1) : "-" + buffer;
        }
        if (key === "backspace") {
            return buffer.slice(0, -1);
        }
        return buffer;
    }

    // A number box would throw away a half-typed "5." and pop up the phone's own keyboard.
    // The server still parses and validates the text exactly as before.
    [boxA, boxB].forEach(function (box) {
        box.type = "text";
        box.inputMode = "none";
        box.autocomplete = "off";
    });

    var active = boxA;

    function setActive(box) {
        active = box;
        boxA.classList.toggle("keypad-active", box === boxA);
        boxB.classList.toggle("keypad-active", box === boxB);
    }

    function showOperation() {
        var selected = operation.options[operation.selectedIndex].text.trim();
        keypad.querySelectorAll("[data-key]").forEach(function (button) {
            var name = OPERATIONS[button.dataset.key];
            if (name) {
                var on = name === selected;
                button.classList.toggle("active", on);
                button.setAttribute("aria-pressed", on ? "true" : "false");
            }
        });
    }

    function chooseOperation(name) {
        for (var i = 0; i < operation.options.length; i++) {
            if (operation.options[i].text.trim() === name) {
                operation.selectedIndex = i;
            }
        }
        showOperation();
        setActive(boxB);   // like a phone: after "+", the next digits are the second number
    }

    function calculate() {
        if (form.requestSubmit) {
            form.requestSubmit();
        } else {
            form.submit();
        }
    }

    keypad.addEventListener("click", function (event) {
        var button = event.target.closest("button[data-key]");
        if (!button) {
            return;
        }

        var key = button.dataset.key;
        if (OPERATIONS[key]) {
            chooseOperation(OPERATIONS[key]);
        } else if (key === "equals") {
            calculate();
        } else if (key === "clear") {
            boxA.value = "";
            boxB.value = "";
            setActive(boxA);
        } else {
            active.value = editBuffer(active.value, key);
        }
    });

    // Tapping or tabbing into a box makes it the one the keypad types into.
    boxA.addEventListener("focus", function () { setActive(boxA); });
    boxB.addEventListener("focus", function () { setActive(boxB); });
    boxA.addEventListener("click", function () { setActive(boxA); });
    boxB.addEventListener("click", function () { setActive(boxB); });
    operation.addEventListener("change", showOperation);

    // Show the keypad, hide the now-redundant Calculate button (the "=" key does the same).
    keypad.hidden = false;
    var calculateButton = document.getElementById("calculate");
    if (calculateButton) {
        calculateButton.hidden = true;
    }

    showOperation();
    setActive(boxB.value !== "" && boxA.value !== "" ? boxB : boxA);
})();