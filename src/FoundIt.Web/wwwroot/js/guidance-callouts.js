window.guidanceCallouts = (function () {
    function locate(targetId) {
        const el = document.querySelector(`[data-guidance="${targetId}"]`);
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
        const el = document.querySelector(`[data-guidance="${targetId}"]`);
        if (el) el.scrollIntoView({ behavior: "smooth", block: "center" });
    }

    return { locate, scrollIntoView };
})();
