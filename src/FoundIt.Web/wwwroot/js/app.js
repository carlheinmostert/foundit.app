// FoundIt Web - JS Interop helpers

// Copy to clipboard — called directly from onclick (preserves user gesture for Safari)
window.copyAndNotify = function(text, dotnetRef) {
    // execCommand must be synchronous within user gesture
    var ta = document.createElement('textarea');
    ta.value = text;
    ta.setAttribute('readonly', '');
    ta.style.cssText = 'position:fixed;left:0;top:0;opacity:0;width:1px;height:1px;';
    document.body.appendChild(ta);
    ta.select();
    ta.setSelectionRange(0, text.length);
    var ok = document.execCommand('copy');
    document.body.removeChild(ta);

    if (ok) {
        if (dotnetRef) dotnetRef.invokeMethodAsync('OnCopySuccess');
    } else {
        // Try async Clipboard API as fallback
        if (navigator.clipboard) {
            navigator.clipboard.writeText(text).then(function() {
                if (dotnetRef) dotnetRef.invokeMethodAsync('OnCopySuccess');
            }).catch(function() {
                if (dotnetRef) dotnetRef.invokeMethodAsync('OnCopyFail', text);
            });
        } else {
            if (dotnetRef) dotnetRef.invokeMethodAsync('OnCopyFail', text);
        }
    }
};

// Copy + show toast entirely from JS (preserves Safari user gesture)
window.doCopy = function(text) {
    var ta = document.createElement('textarea');
    ta.value = text;
    ta.setAttribute('readonly', '');
    ta.style.cssText = 'position:fixed;left:0;top:0;opacity:0;width:1px;height:1px;';
    document.body.appendChild(ta);
    ta.select();
    ta.setSelectionRange(0, text.length);
    var ok = document.execCommand('copy');
    document.body.removeChild(ta);

    // Show a JS-managed toast
    var toast = document.createElement('div');
    toast.textContent = ok ? '✓ Link copied to clipboard' : '✕ Could not copy';
    toast.style.cssText = 'position:fixed;top:30px;left:50%;transform:translateX(-50%);background:#7fff4f;color:#0d1f3c;padding:12px 24px;border-radius:10px;font-family:DM Sans,sans-serif;font-size:13px;font-weight:600;box-shadow:0 4px 20px rgba(0,0,0,0.3);z-index:100000;animation:toastSlideUp 0.3s ease;pointer-events:none;';
    document.body.appendChild(toast);
    setTimeout(function() { toast.remove(); }, 2500);
};

// Legacy wrapper
window.copyToClipboard = function(text) {
    window.doCopy(text);
    return true;
};

// Escape key listener for modals
window.registerEscapeHandler = function(dotnetRef) {
    var handler = function(e) {
        if (e.key === 'Escape') {
            dotnetRef.invokeMethodAsync('OnEscapePressed');
        }
    };
    document.addEventListener('keydown', handler);
    // Store handler reference for cleanup
    window._escapeHandler = handler;
    // Return a reference the caller can use
    return handler;
};

window.unregisterEscapeHandler = function(handler) {
    if (window._escapeHandler) {
        document.removeEventListener('keydown', window._escapeHandler);
        window._escapeHandler = null;
    }
};

// Store DotNetObjectReference for native onclick handlers
window.setItemModalRef = function (ref) {
    window._itemModalRef = ref;
};

// Test the Tag — native confirm + window.open to avoid popup blocker,
// then poll Blazor to refresh activity feed every 4s for 60s
window.testTag = function (url, dotnetRef) {
    if (!confirm('Test this tag?\n\nThis will open the finder page in a new tab, simulating a real QR scan.\n\nA scan event will be recorded and appear in the Activity section.\n\nContinue?')) {
        return;
    }
    window.open(url, '_blank');
    // Clear any existing poll from a previous test
    if (window._testTagPoll) clearInterval(window._testTagPoll);
    // Pulse the eye icon during polling
    var eyeBtn = document.querySelector('[title="Test the tag"]');
    if (eyeBtn) eyeBtn.classList.add('test-tag-polling');
    var elapsed = 0;
    window._testTagPoll = setInterval(function () {
        elapsed += 4000;
        if (dotnetRef) {
            dotnetRef.invokeMethodAsync('ReloadActivity');
        }
        if (elapsed >= 60000) {
            clearInterval(window._testTagPoll);
            window._testTagPoll = null;
            if (eyeBtn) eyeBtn.classList.remove('test-tag-polling');
        }
    }, 4000);
};

// ===== Tooltip system (follows mouse, position:fixed) =====
(function () {
    var tip = null;
    var timer = null;
    var activeEl = null;

    function removeTip() {
        if (timer) { clearTimeout(timer); timer = null; }
        if (tip) { tip.remove(); tip = null; }
        activeEl = null;
    }

    document.addEventListener('mousemove', function (e) {
        var el = e.target.closest('[data-tooltip]');

        // Left the tooltip element
        if (activeEl && el !== activeEl) {
            removeTip();
        }

        if (!el) return;
        var text = el.getAttribute('data-tooltip');
        if (!text) return;

        // Update position if tip is already showing
        if (tip && el === activeEl) {
            var tipW = tip.offsetWidth;
            var left = e.clientX - tipW / 2;
            if (left < 8) left = 8;
            if (left + tipW > window.innerWidth - 8) left = window.innerWidth - 8 - tipW;
            tip.style.left = left + 'px';
            tip.style.top = (e.clientY + 20) + 'px';
            return;
        }

        // New element — start delay
        if (el !== activeEl) {
            removeTip();
            activeEl = el;
            var mx = e.clientX;
            var my = e.clientY;

            timer = setTimeout(function () {
                tip = document.createElement('div');
                tip.className = 'js-tooltip';
                tip.textContent = text;
                document.body.appendChild(tip);

                var tipW = tip.offsetWidth;
                var left = mx - tipW / 2;
                if (left < 8) left = 8;
                if (left + tipW > window.innerWidth - 8) left = window.innerWidth - 8 - tipW;
                tip.style.left = left + 'px';
                tip.style.top = (my + 20) + 'px';

                requestAnimationFrame(function () {
                    if (tip) tip.classList.add('visible');
                });
            }, 200);
        }
    });

    // Catch mouse leaving the window entirely
    document.addEventListener('mouseleave', function () {
        removeTip();
    });
})();

// Convert a base64-encoded SVG to PNG and download
window.exportSvgToPng = function (svgBase64, fileName, scale) {
    scale = scale || 2;
    var svgStr = atob(svgBase64);
    var parser = new DOMParser();
    var doc = parser.parseFromString(svgStr, 'image/svg+xml');
    var svgEl = doc.documentElement;
    var w = parseInt(svgEl.getAttribute('width')) || 400;
    var h = parseInt(svgEl.getAttribute('height')) || 400;
    var blob = new Blob([svgStr], { type: 'image/svg+xml;charset=utf-8' });
    var url = URL.createObjectURL(blob);
    var img = new Image();
    img.onload = function () {
        var canvas = document.createElement('canvas');
        canvas.width = w * scale;
        canvas.height = h * scale;
        var ctx = canvas.getContext('2d');
        ctx.scale(scale, scale);
        ctx.drawImage(img, 0, 0, w, h);
        URL.revokeObjectURL(url);
        canvas.toBlob(function (pngBlob) {
            var pngUrl = URL.createObjectURL(pngBlob);
            var a = document.createElement('a');
            a.href = pngUrl;
            a.download = fileName;
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            URL.revokeObjectURL(pngUrl);
        }, 'image/png');
    };
    img.onerror = function () { URL.revokeObjectURL(url); };
    img.src = url;
};

// Open external URLs in a new tab. Uses a delegated click listener on
// [data-external-url] elements, registered BEFORE Blazor's event system
// loads, so the click fires as a synchronous user gesture (Safari requires
// this for window.open to not be blocked).
document.addEventListener('click', function(e) {
    var btn = e.target.closest('[data-external-url]');
    if (btn) {
        e.preventDefault();
        e.stopPropagation();
        e.stopImmediatePropagation();
        window.open(btn.getAttribute('data-external-url'), '_blank');
    }
}, true); // capture phase — fires before Blazor's listener

window.downloadFileFromBase64 = function (base64, fileName, mimeType) {
    const byteCharacters = atob(base64);
    const byteArrays = [];
    for (let offset = 0; offset < byteCharacters.length; offset += 512) {
        const slice = byteCharacters.slice(offset, offset + 512);
        const byteNumbers = new Array(slice.length);
        for (let i = 0; i < slice.length; i++) {
            byteNumbers[i] = slice.charCodeAt(i);
        }
        byteArrays.push(new Uint8Array(byteNumbers));
    }
    const blob = new Blob(byteArrays, { type: mimeType });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);
};

// Self-print preference persistence. The page calls savePrefs after every
// state change with a JSON blob; loadPrefs returns whatever's stored or
// "" if nothing's saved yet. Per-browser, not per-account - "same household
// prints the same layout repeatedly" was the use case.
window.foundly = window.foundly || {};
window.foundly.selfPrintPrefs = {
    KEY: 'foundly.selfPrint.prefs.v1',
    save: function(json) {
        try { localStorage.setItem(this.KEY, json); } catch (e) { /* quota or private mode */ }
    },
    load: function() {
        try { return localStorage.getItem(this.KEY) || ''; } catch (e) { return ''; }
    },
    clear: function() {
        try { localStorage.removeItem(this.KEY); } catch (e) { }
    }
};

// "Return to self-print after top-up" intent.
//
// When the user is on step 4 of the self-print wizard with insufficient
// credits, they click "Top up print credits" which navigates to /credits.
// Before leaving, the page stashes this intent with the current item ID
// and a timestamp. After the PayFast round-trip lands on /payment/success,
// the success page reads the intent and redirects back to the self-print
// page. The self-print page then consumes the intent (clears it and auto-
// advances to the Print step via its existing localStorage prefs load).
//
// Stale intents (older than 30 min) are ignored so a dormant browser tab
// doesn't hijack an unrelated payment.
window.foundly.selfPrintReturn = {
    KEY: 'foundly.selfPrint.returnTo.v1',
    MAX_AGE_MS: 30 * 60 * 1000,
    set: function(itemId) {
        try {
            localStorage.setItem(this.KEY, JSON.stringify({ itemId: itemId, ts: Date.now() }));
        } catch (e) { /* ignore */ }
    },
    get: function() {
        try {
            const raw = localStorage.getItem(this.KEY);
            if (!raw) return '';
            const parsed = JSON.parse(raw);
            if (!parsed || !parsed.itemId) return '';
            if (Date.now() - (parsed.ts || 0) > this.MAX_AGE_MS) {
                localStorage.removeItem(this.KEY);
                return '';
            }
            return parsed.itemId;
        } catch (e) { return ''; }
    },
    clear: function() {
        try { localStorage.removeItem(this.KEY); } catch (e) { }
    }
};

// Self-print hero flow: activates print CSS, calls window.print(), and
// reports back to Blazor via onafterprint so the refund strip can render.
// Browsers do NOT expose whether the user confirmed or cancelled the OS
// dialog, so the inline confirm/refund strip is the only honest UX.
window.foundly = window.foundly || {};
window.foundly.selfPrint = {
    _dotNetRef: null,
    _pending: false,

    trigger: function(dotNetRef, sessionId, watermarkToken) {
        if (this._pending) return;
        this._pending = true;
        this._dotNetRef = dotNetRef;

        // Embed the watermark into any cells that opted into it. Phase 4
        // will render this visibly; for now it's just wired for traceability.
        try {
            const marks = document.querySelectorAll('[data-self-print-watermark]');
            marks.forEach(function(el) { el.textContent = watermarkToken || ''; });
        } catch (e) { /* ignore */ }

        document.documentElement.setAttribute('data-self-print', '1');
        document.documentElement.setAttribute('data-self-print-session', sessionId || '');

        const self = this;
        const cleanup = function() {
            window.removeEventListener('afterprint', onAfter);
            document.documentElement.removeAttribute('data-self-print');
            document.documentElement.removeAttribute('data-self-print-session');
            self._pending = false;
            if (self._dotNetRef) {
                try {
                    self._dotNetRef.invokeMethodAsync('OnAfterPrintAsync');
                } catch (e) { /* dotnet ref may be disposed */ }
            }
            self._dotNetRef = null;
        };

        const onAfter = function() { setTimeout(cleanup, 100); };
        window.addEventListener('afterprint', onAfter);

        // Give the browser a tick to apply the print CSS before opening the dialog.
        setTimeout(function() {
            try {
                window.print();
            } catch (e) {
                cleanup();
            }
        }, 50);
    }
};

// Admin batch print: same print-isolation CSS as self-print, but no credit
// flow, no session id, no refund strip. Used by the pre-print batch print
// page to produce in-house promotional runs.
window.foundly.adminPrint = {
    trigger: function() {
        document.documentElement.setAttribute('data-self-print', '1');
        const cleanup = function() {
            window.removeEventListener('afterprint', onAfter);
            document.documentElement.removeAttribute('data-self-print');
        };
        const onAfter = function() { setTimeout(cleanup, 100); };
        window.addEventListener('afterprint', onAfter);
        setTimeout(function() {
            try { window.print(); } catch (e) { cleanup(); }
        }, 50);
    }
};
