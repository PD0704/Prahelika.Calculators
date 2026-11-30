// After calculating, bring the result (or the error) into view and put keyboard and screen-reader focus on it.
(function () {
    "use strict";

    var target = document.getElementById("result-card") || document.querySelector(".alert-danger[role='alert']");
    if (target) {
        target.focus();   // scrolls it into view too; it has tabindex="-1" so a script may focus it
    }
})();