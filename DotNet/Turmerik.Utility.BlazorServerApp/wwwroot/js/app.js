// On Windows, Ctrl+Alt is treated as AltGr. When the active keyboard layout
// (e.g. Romanian) has an AltGr character on the key, Chrome reports the event
// with ctrlKey = altKey = false and the "AltGraph" modifier set instead, and
// e.key is that character (or "Dead"). So Ctrl+Alt shortcuts must:
//   - accept AltGraph as Ctrl+Alt,
//   - match on e.code (the physical key), not e.key,
//   - preventDefault, so the character / dead key isn't typed.
// Blazor's KeyboardEventArgs has no AltGraph, so these are handled here.
window.TrmrkKeys = {
    isCtrlAlt: function (e) {
        if (e.metaKey) return false;
        return (e.ctrlKey && e.altKey)
            || (typeof e.getModifierState === 'function' && e.getModifierState('AltGraph'));
    }
};

window.AppInterop = {
    registerGlobalShortcuts: function (dotnetRef) {
        if (window._trmrkKbHandler) {
            document.removeEventListener('keydown', window._trmrkKbHandler, true);
        }
        window._trmrkKbDotnet = dotnetRef;
        window._trmrkKbHandler = function (e) {
            // Ctrl+Shift+Alt+1..5 → switch tab
            if (e.shiftKey && TrmrkKeys.isCtrlAlt(e)) {
                const m = /^Digit([1-5])$/.exec(e.code || '');
                if (m) {
                    e.preventDefault();
                    e.stopPropagation();
                    dotnetRef.invokeMethodAsync('SwitchTab', parseInt(m[1]) - 1);
                }
            }
        };
        document.addEventListener('keydown', window._trmrkKbHandler, true);
    },

    unregisterGlobalShortcuts: function () {
        if (window._trmrkKbHandler) {
            document.removeEventListener('keydown', window._trmrkKbHandler, true);
            window._trmrkKbHandler = null;
            window._trmrkKbDotnet = null;
        }
    },

    // Ctrl+Alt+<key> shortcuts (without Shift) scoped to an element: while focus
    // is inside `element` and one of `codes` (e.g. "KeyT", "Digit1", "Enter") is
    // pressed with Ctrl+Alt / AltGr, the default action is blocked and
    // dotnetRef.HandleCtrlAltShortcut(code) is invoked.
    _ctrlAltScopes: [],

    registerCtrlAltShortcuts: function (element, dotnetRef, codes) {
        if (!element) return;
        AppInterop.unregisterCtrlAltShortcuts(element);
        AppInterop._ctrlAltScopes.push({ element: element, dotnetRef: dotnetRef, codes: new Set(codes) });
    },

    unregisterCtrlAltShortcuts: function (element) {
        AppInterop._ctrlAltScopes = AppInterop._ctrlAltScopes.filter(s => s.element !== element);
    },

    // While focus is inside `scopeEl`:
    //   Alt+Up / Alt+Down → scroll `scrollEl` by a quarter of its visible height
    //   Alt+C             → center the element matching `selectedSelector` inside `scrollEl`
    // Handled entirely in JS (no server round trip), and the keys' default
    // action in the focused field is blocked.
    _altScrollScopes: [],

    registerAltScrollShortcuts: function (scopeEl, scrollEl, selectedSelector) {
        if (!scopeEl || !scrollEl) return;
        AppInterop.unregisterAltScrollShortcuts(scopeEl);
        AppInterop._altScrollScopes.push({ scopeEl: scopeEl, scrollEl: scrollEl, selectedSelector: selectedSelector });
    },

    unregisterAltScrollShortcuts: function (scopeEl) {
        AppInterop._altScrollScopes = AppInterop._altScrollScopes.filter(s => s.scopeEl !== scopeEl);
    },

    // Alt+<key> focus shortcuts: while focus is inside `scopeEl`, Alt + a key whose
    // KeyboardEvent.code is in `codeToSelector` (e.g. { KeyU: '[data-alt-focus="url"]' })
    // focuses the first matching element inside `scopeEl` and selects its text.
    // The key is always consumed, even if that element isn't rendered right now.
    _altFocusScopes: [],

    registerAltFocusShortcuts: function (scopeEl, codeToSelector) {
        if (!scopeEl || !codeToSelector) return;
        AppInterop.unregisterAltFocusShortcuts(scopeEl);
        AppInterop._altFocusScopes.push({ scopeEl: scopeEl, codeToSelector: codeToSelector });
    },

    unregisterAltFocusShortcuts: function (scopeEl) {
        AppInterop._altFocusScopes = AppInterop._altFocusScopes.filter(s => s.scopeEl !== scopeEl);
    },

    focusAndSelect: function (element) {
        if (!element?.focus) return;
        element.focus();
        if (element.tagName === 'TEXTAREA' || element.tagName === 'INPUT') {
            element.select();
        } else {
            try {
                const range = document.createRange();
                range.selectNodeContents(element);
                const sel = window.getSelection();
                sel.removeAllRanges();
                sel.addRange(range);
            } catch (ex) { /* non-critical */ }
        }
    },

    // Focuses the next script-output block with the given data-script-mod value.
    // Pressing the same digit repeatedly cycles through all matching blocks
    // (e.g. digit 0 → index 0, then index 10, then back to 0, …).
    focusScriptByMod: function (mod) {
        const els = Array.from(document.querySelectorAll('[data-script-mod="' + mod + '"]'));
        if (els.length === 0) return;

        // Find which one (if any) currently holds focus
        const currentIdx = els.indexOf(document.activeElement);

        // Advance by one, wrapping around — if none focused, currentIdx is -1 so we start at 0
        const nextIdx = (currentIdx + 1) % els.length;
        const el = els[nextIdx];

        el.focus();
        try {
            const range = document.createRange();
            range.selectNodeContents(el);
            const sel = window.getSelection();
            sel.removeAllRanges();
            sel.addRange(range);
        } catch (e) { /* non-critical */ }
    },

    copyToClipboard: async function (text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch (e) {
            // fallback for older browsers
            try {
                const ta = document.createElement('textarea');
                ta.value = text;
                ta.style.position = 'fixed';
                ta.style.opacity = '0';
                document.body.appendChild(ta);
                ta.focus();
                ta.select();
                document.execCommand('copy');
                document.body.removeChild(ta);
                return true;
            } catch (e2) {
                return false;
            }
        }
    },

    readFromClipboard: async function () {
        try {
            return await navigator.clipboard.readText();
        } catch {
            return null;
        }
    },

    openUrl: function (url) {
        window.open(url, '_blank');
    },

    setTheme: function (theme) {
        document.documentElement.setAttribute('data-theme', theme);
        localStorage.setItem('trmrk-theme', theme);
    },

    getTheme: function () {
        return localStorage.getItem('trmrk-theme') || 'auto';
    },

    applyStoredTheme: function () {
        const theme = localStorage.getItem('trmrk-theme');
        if (theme && theme !== 'auto') {
            document.documentElement.setAttribute('data-theme', theme);
        }
    }
};

// Dispatcher for registerCtrlAltShortcuts. Capture phase on the document runs
// before the focused textbox handles the key; stopPropagation keeps Blazor's
// own @onkeydown handlers from seeing (and double-handling) the shortcut.
document.addEventListener('keydown', function (e) {
    if (e.shiftKey || !TrmrkKeys.isCtrlAlt(e)) return;
    const target = e.target instanceof Node ? e.target : null;
    if (!target) return;

    for (const scope of AppInterop._ctrlAltScopes) {
        if (scope.codes.has(e.code) && scope.element.contains(target)) {
            e.preventDefault();
            e.stopPropagation();
            // Blazor's @bind on inputs/textareas only syncs on 'change' (blur), so the
            // server would still see the old text: fire 'change' first. Blazor handles
            // it before the invocation below, as both go over the same connection.
            if (target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement) {
                target.dispatchEvent(new Event('change', { bubbles: true }));
            }
            scope.dotnetRef.invokeMethodAsync('HandleCtrlAltShortcut', e.code);
            return;
        }
    }
}, true);

// Dispatcher for registerAltScrollShortcuts
document.addEventListener('keydown', function (e) {
    if (!e.altKey || e.ctrlKey || e.shiftKey || e.metaKey) return;
    if (e.code !== 'ArrowUp' && e.code !== 'ArrowDown' && e.code !== 'KeyC') return;
    const target = e.target instanceof Node ? e.target : null;
    if (!target) return;

    for (const scope of AppInterop._altScrollScopes) {
        if (!scope.scopeEl.contains(target)) continue;

        const scrollEl = scope.scrollEl;

        if (e.code === 'KeyC') {
            if (!scope.selectedSelector) continue;
            e.preventDefault();
            e.stopPropagation();
            const selected = scrollEl.querySelector(scope.selectedSelector);
            if (selected) {
                // Scroll only scrollEl (scrollIntoView would also scroll the page)
                const listRect = scrollEl.getBoundingClientRect();
                const itemRect = selected.getBoundingClientRect();
                const delta = (itemRect.top + itemRect.height / 2)
                    - (listRect.top + scrollEl.clientTop + scrollEl.clientHeight / 2);
                scrollEl.scrollBy({ top: delta });
            }
            return;
        }

        e.preventDefault();
        e.stopPropagation();
        const step = scrollEl.clientHeight / 4;
        scrollEl.scrollBy({ top: e.code === 'ArrowUp' ? -step : step });
        return;
    }
}, true);

// Dispatcher for registerAltFocusShortcuts
document.addEventListener('keydown', function (e) {
    if (!e.altKey || e.ctrlKey || e.shiftKey || e.metaKey) return;
    const target = e.target instanceof Node ? e.target : null;
    if (!target) return;

    for (const scope of AppInterop._altFocusScopes) {
        const selector = scope.codeToSelector[e.code];
        if (!selector || !scope.scopeEl.contains(target)) continue;

        e.preventDefault();
        e.stopPropagation();
        const el = scope.scopeEl.querySelector(selector);
        if (el) AppInterop.focusAndSelect(el);
        return;
    }
}, true);

// Apply stored theme on load
document.addEventListener('DOMContentLoaded', function () {
    window.AppInterop.applyStoredTheme();
});
