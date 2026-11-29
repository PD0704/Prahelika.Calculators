// Tools for the result box: a Copy button, and a choice of how digits are grouped (Indian, international or none).
(function () {
    "use strict";

    var card = document.getElementById("result-card");
    var tools = document.getElementById("result-tools");
    if (!card || !tools) {
        return;
    }

    tools.hidden = false;   // the buttons start hidden and work only with JavaScript

    // ---- Digit grouping ----

    var GROUPING_KEY = "number-grouping";   // "indian", "international" or "none"
    var STYLES = ["indian", "international", "none"];

    function savedStyle() {
        try {
            var value = localStorage.getItem(GROUPING_KEY);
            return STYLES.indexOf(value) >= 0 ? value : "indian";
        } catch (error) {
            return "indian";
        }
    }

    // Works on the digits as text, never as a number: a decimal can have 28 digits, more than a JavaScript number keeps.
    function groupDigits(digits, style) {
        if (style === "none" || digits.length <= 3) {
            return digits;
        }

        if (style === "international") {
            return digits.replace(/\B(?=(\d{3})+(?!\d))/g, ",");               // 106,618
        }

        // Indian: the last three digits, then pairs. 1,06,618
        var lastThree = digits.slice(-3);
        var rest = digits.slice(0, -3);
        return rest.replace(/\B(?=(\d{2})+(?!\d))/g, ",") + "," + lastThree;
    }

    // Only an amount with two decimals is changed: "1,06,618.53" or "8884.88". Months, octal digits and so on are left alone.
    function regroup(text, style) {
        var match = /^(-?)(\d[\d,]*)(\.\d{2})$/.exec(text.trim());
        if (!match) {
            return text;
        }

        return match[1] + groupDigits(match[2].replace(/,/g, ""), style) + match[3];
    }

    function applyGrouping(style) {
        card.querySelectorAll(".display-6, dd, td").forEach(function (element) {
            if (element.children.length === 0) {
                element.textContent = regroup(element.textContent, style);
            }
        });
    }

    var select = document.getElementById("grouping-select");
    if (select && card.dataset.money === "true") {
        var style = savedStyle();
        select.value = style;
        applyGrouping(style);

        select.addEventListener("change", function () {
            try {
                localStorage.setItem(GROUPING_KEY, select.value);
            } catch (error) {
                // The choice still applies to this page.
            }
            applyGrouping(select.value);
        });
    }

    // ---- Copy ----

    // The result as plain text: a single value, "Label: value" lines, and tables as tab-separated rows (pastes into Excel as columns).
    function resultText() {
        var lines = [];

        var summary = card.querySelector(".display-6");
        if (summary) {
            lines.push(summary.textContent.trim());
        }

        card.querySelectorAll("dl dt").forEach(function (term) {
            var definition = term.nextElementSibling;
            lines.push(term.textContent.trim() + ": " + (definition ? definition.textContent.trim() : ""));
        });

        card.querySelectorAll("table tr").forEach(function (row) {
            lines.push(Array.prototype.map.call(row.children, function (cell) {
                return cell.textContent.trim();
            }).join("\t"));
        });

        return lines.join("\n");
    }

    function copyText(text) {
        // The modern way works only on https pages (and localhost).
        if (navigator.clipboard && window.isSecureContext) {
            return navigator.clipboard.writeText(text);
        }

        // The older way, for http pages and old browsers: select text in a hidden box and copy it.
        return new Promise(function (resolve, reject) {
            var area = document.createElement("textarea");
            area.value = text;
            area.setAttribute("readonly", "");
            area.style.position = "fixed";
            area.style.opacity = "0";
            document.body.appendChild(area);
            area.select();

            try {
                if (document.execCommand("copy")) {
                    resolve();
                } else {
                    reject(new Error("The browser refused to copy."));
                }
            } catch (error) {
                reject(error);
            } finally {
                document.body.removeChild(area);
            }
        });
    }

    var button = document.getElementById("copy-result");
    var status = document.getElementById("copy-status");
    var resetTimer = null;

    function tell(buttonText, message) {
        button.textContent = buttonText;
        status.textContent = message;               // read out by screen readers
        clearTimeout(resetTimer);
        resetTimer = setTimeout(function () {
            button.textContent = "Copy";
            status.textContent = "";
        }, 2000);
    }

    button.addEventListener("click", function () {
        copyText(resultText()).then(
            function () { tell("Copied!", "Result copied."); },
            function () { tell("Not copied", "The browser did not allow copying. Select the result and copy it by hand."); });
    });
})();