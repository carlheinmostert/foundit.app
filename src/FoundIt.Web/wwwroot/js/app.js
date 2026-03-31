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
// then callback to Blazor after delay to refresh activity feed
window.testTag = function (url, dotnetRef) {
    if (!confirm('Test this tag?\n\nThis will open the finder page in a new tab, simulating a real QR scan.\n\nA scan event will be recorded and appear in the Activity section.\n\nContinue?')) {
        return;
    }
    window.open(url, '_blank');
    // Wait for the finder page to load and create the scan event, then refresh
    setTimeout(function () {
        if (dotnetRef) {
            dotnetRef.invokeMethodAsync('ReloadActivity');
        }
    }, 4000);
};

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
