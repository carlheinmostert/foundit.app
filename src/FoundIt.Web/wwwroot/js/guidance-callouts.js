window.guidanceCallouts = (function () {
    // Targets can be combined into a single attribute with space-separated
    // values (e.g. data-guidance="item-card-first trial-item-card"). We use
    // the [attr~="value"] selector to match a single value within the list.
    function find(targetId) {
        return document.querySelector(`[data-guidance~="${targetId}"]`);
    }

    function locate(targetId) {
        const el = find(targetId);
        if (!el) return null;
        const rect = el.getBoundingClientRect();
        return {
            top: rect.top + window.scrollY,
            left: rect.left + window.scrollX,
            width: rect.width,
            height: rect.height,
            inViewport: rect.top >= 0 && rect.bottom <= window.innerHeight
        };
    }

    function scrollIntoView(targetId) {
        const el = find(targetId);
        if (el) el.scrollIntoView({ behavior: "smooth", block: "center" });
    }

    function printCurrent() {
        // Prints the current document. The page should set up a @media print
        // stylesheet that hides everything except the printable region.
        window.print();
    }

    return { locate, scrollIntoView, printCurrent };
})();
