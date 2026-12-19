# Turmerik Utility (Blazor Server app)

## Keyboard shortcuts

On Windows, **Ctrl+Alt** also works as **AltGr**: with layouts that type characters with AltGr (e.g. Romanian), Ctrl+Alt+T would normally type `ț`. The Ctrl+Alt shortcuts below are recognised by the physical key and stop that character from being typed, so they work with any keyboard layout. Right Alt (AltGr) counts as Ctrl+Alt for them.

### Anywhere in the app

| Shortcut | Action |
|---|---|
| Ctrl+Shift+Alt+1 … 5 | Switch to tab 1 … 5 (Text Utils, Text Transform, Open Multiple Links, Fetch Multiple Links, Generate Clnbl Types) |

### Fetch Multiple Links

These work wherever the focus is, as long as this tab is open and its links are loaded.

**Links list (left panel)**

| Shortcut | Action |
|---|---|
| Ctrl+Up / Ctrl+Down | Previous / next link |
| Alt+Up / Alt+Down | Scroll the list up / down by a quarter of its height |
| Alt+C | Scroll the list so the current link is centered |

**Current link**

| Shortcut | Action |
|---|---|
| Alt+U | Focus the URL box and select its text |
| Alt+T | Focus the Title box and select its text |
| Alt+R | Focus the Redirected Title box and select its text |
| Alt+L | Focus the Redirected URL box and select its text |
| Ctrl+Alt+Enter | Open the URL in Chrome |
| Ctrl+Alt+T | Get the title from the open Chrome tab |
| Ctrl+Alt+R | Regenerate the script outputs |
| Ctrl+Alt+0 … 9 | Focus and select the script output numbered 0 … 9 (the `[n]` label). Pressing the same digit again moves to the next output with that digit, e.g. 0 → 10 → 0 |

Alt+T, Alt+R and Alt+L do nothing until a title has been fetched, because those boxes only appear then.

### Text Transform

| Where | Shortcut | Action |
|---|---|---|
| Anywhere in the tab | Ctrl+Alt+Enter | Run the selected transformation and copy the result |

### Text Utils

**Fetch Web Resource**

| Where | Shortcut | Action |
|---|---|---|
| URL box | Enter | Fetch |
| URL box | Shift+Enter | Refresh the markdown link only (no fetch) |
| URL box | Ctrl+Enter | Turn on markdown-link auto-copy, then fetch |
| URL box | Ctrl+Shift+Enter | Turn off markdown-link auto-copy, then fetch |
| Title box | Enter | Refresh the markdown link, and auto-copy if it's on |
| Title box | Ctrl+Enter | Turn on title auto-copy |
| Title box | Ctrl+Shift+Enter | Turn off title auto-copy |
| Markdown-link box | Enter | Refresh the markdown link, and auto-copy if it's on |
| Markdown-link box | Ctrl+Enter | Turn on markdown-link auto-copy |
| Markdown-link box | Ctrl+Shift+Enter | Turn off markdown-link auto-copy |

**Text to Markdown**

| Where | Shortcut | Action |
|---|---|---|
| Anywhere in the tab | Ctrl+Alt+M | Convert Source Text to a markdown table |
| Source Text | Ctrl+Q | Add a markdown quote level |
| Source Text | Ctrl+Shift+Q | HTML-encode the source (keeping `>` quotes) |
| Result Text | Ctrl+Q | Remove a markdown quote level |
| Result Text | Ctrl+Shift+Q | HTML-decode the result |

**Name to Identifier Converter**

| Where | Shortcut | Action |
|---|---|---|
| Name box | Enter | Convert, and auto-copy if it's on |
| Name box | Ctrl+Enter | Turn on auto-copy, then convert |
| Name box | Ctrl+Shift+Enter | Turn off auto-copy, then convert |
| Identifier box | Enter | Turn on auto-copy |
| Identifier box | Ctrl+Enter | Turn off auto-copy |

**Path Converter**

| Where | Shortcut | Action |
|---|---|---|
| Any path box | Enter | Convert from that box |
| Windows path box | Ctrl+Enter / Ctrl+Shift+Enter | Auto-copy the escaped Windows path / the Unix path, then convert |
| Escaped Windows path box | Ctrl+Enter / Ctrl+Shift+Enter | Auto-copy the Windows path / the Unix path, then convert |
| Unix path box | Ctrl+Enter / Ctrl+Shift+Enter | Auto-copy the Windows path / the escaped Windows path, then convert |

Open Multiple Links and Generate Clnbl Types have no shortcuts.
