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
    },

    // The pressed combination: modifiers in the order Ctrl, Shift, Alt, then
    // e.code, e.g. "Ctrl+Alt+KeyT". Numpad Enter counts as Enter.
    comboOf: function (e) {
        const ctrlAlt = TrmrkKeys.isCtrlAlt(e);
        return (e.metaKey ? 'Meta+' : '')
            + (ctrlAlt || e.ctrlKey ? 'Ctrl+' : '')
            + (e.shiftKey ? 'Shift+' : '')
            + (ctrlAlt || e.altKey ? 'Alt+' : '')
            + (e.code === 'NumpadEnter' ? 'Enter' : e.code);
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

    // Shortcuts active in the whole viewport, wherever the focus is, until they
    // are unregistered (see ShortcutRegistration.cs). Keys are written as in
    // TrmrkKeys.comboOf. `shortcuts` can contain:
    //   invoke: ["Ctrl+Alt+KeyT", ...]       → dotnetRef.HandleShortcut(keys)
    //   focus:  { "Alt+KeyU": selector }     → focus the element, select its text
    //   scroll: { "Alt+ArrowUp": -0.25 }     → scroll `list` by that part of its height
    //   center: { "Alt+KeyC": selector }     → center that element within `list`
    //   list:   selector of the element that scroll / center act on
    // focus, scroll and center run without a server round trip. The key's default
    // action is always blocked, even if the element isn't rendered right now.
    _shortcuts: new Map(),

    registerShortcuts: function (id, dotnetRef, shortcuts) {
        AppInterop._shortcuts.set(id, { dotnetRef: dotnetRef, shortcuts: shortcuts });
    },

    unregisterShortcuts: function (id) {
        AppInterop._shortcuts.delete(id);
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

// Dispatcher for registerShortcuts. Capture phase on the document runs before the
// focused textbox handles the key; stopPropagation keeps Blazor's own key
// handlers from seeing (and double-handling) the shortcut.
(function () {
    // The text field edited since its last 'change' event, if any
    let editedField = null;
    document.addEventListener('input', e => { editedField = e.target; }, true);
    document.addEventListener('change', () => { editedField = null; }, true);

    // Blazor's @bind only syncs on 'change' (blur), so while typing the server still
    // has the old text: fire 'change' before invoking a .NET handler. It's handled
    // first, as both go over the same connection.
    function syncEditedField() {
        if (editedField && editedField === document.activeElement) {
            editedField.dispatchEvent(new Event('change', { bubbles: true }));
        }
    }

    function run(keys, dotnetRef, s) {
        if (s.invoke?.includes(keys)) {
            syncEditedField();
            dotnetRef.invokeMethodAsync('HandleShortcut', keys);
            return true;
        }

        if (s.focus && keys in s.focus) {
            const el = document.querySelector(s.focus[keys]);
            if (el) AppInterop.focusAndSelect(el);
            return true;
        }

        const list = s.list ? document.querySelector(s.list) : null;

        if (s.scroll && keys in s.scroll) {
            list?.scrollBy({ top: list.clientHeight * s.scroll[keys] });
            return true;
        }

        if (s.center && keys in s.center) {
            const item = list?.querySelector(s.center[keys]);
            if (item) {
                // Scroll only the list (scrollIntoView would also scroll the page)
                const listRect = list.getBoundingClientRect();
                const itemRect = item.getBoundingClientRect();
                list.scrollBy({
                    top: (itemRect.top + itemRect.height / 2)
                        - (listRect.top + list.clientTop + list.clientHeight / 2)
                });
            }
            return true;
        }

        return false;
    }

    document.addEventListener('keydown', function (e) {
        const keys = TrmrkKeys.comboOf(e);

        for (const { dotnetRef, shortcuts } of AppInterop._shortcuts.values()) {
            if (run(keys, dotnetRef, shortcuts)) {
                e.preventDefault();
                e.stopPropagation();
                return;
            }
        }
    }, true);
})();

// Apply stored theme on load
document.addEventListener('DOMContentLoaded', function () {
    window.AppInterop.applyStoredTheme();
});
