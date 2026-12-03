# Diagrams

`architecture.html` is the source of the "How it works" diagram in the main README. It is a self-contained page (HTML, CSS and inline SVG) with a light and a dark colour scheme.

To update the diagram, edit `architecture.html`, then render both PNGs from the repo root:

```powershell
py -3 docs/diagrams/render.py
```

This writes `docs/images/architecture-light.png` and `docs/images/architecture-dark.png` at 1600 px wide (800 CSS px at 2x). The script needs Python 3 with Playwright (`pip install playwright`, then `python -m playwright install chromium`). Pillow is optional and makes the files smaller. The diagram uses Segoe UI, so render it on Windows to match the current images.

## Icon credit

The icons are from [Lucide](https://lucide.dev) (terminal, keyboard, save, sliders-horizontal, timer, layers and monitor), used under the ISC License:

```text
ISC License

Copyright (c) for portions of Lucide are held by Cole Bemis 2013-2022 as part of Feather (MIT). All other copyright (c) for Lucide are held by Lucide Contributors 2022.

Permission to use, copy, modify, and/or distribute this software for any
purpose with or without fee is hereby granted, provided that the above
copyright notice and this permission notice appear in all copies.

THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF
OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.
```
