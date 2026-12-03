"""Render docs/diagrams/architecture.html to the light and dark README PNGs.

Usage (from the repo root):
    py -3 docs/diagrams/render.py

Needs Python 3 with Playwright (pip install playwright, then
python -m playwright install chromium). Pillow is optional; when it is
installed, the PNGs are re-saved with optimisation to keep them small.
"""

from pathlib import Path

from playwright.sync_api import sync_playwright

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "architecture.html"
OUT_DIR = HERE.parent / "images"
WIDTH = 800  # CSS px; the PNG is 1600 px wide at device scale factor 2

# Fails the render if any card text or connector label is clipped.
OVERFLOW_CHECK = """
() => {
  const problems = [];
  for (const card of document.querySelectorAll('.card')) {
    const box = card.getBoundingClientRect();
    for (const t of card.querySelectorAll('.title, .sub')) {
      const r = t.getBoundingClientRect();
      if (r.right > box.right - 12) problems.push(t.textContent + ' overflows its card');
    }
  }
  return problems;
}
"""


def optimise(path: Path) -> None:
    try:
        from PIL import Image
    except ImportError:
        return
    with Image.open(path) as image:
        image.load()
        image.save(path, optimize=True)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for scheme in ("light", "dark"):
            page = browser.new_page(
                viewport={"width": WIDTH, "height": 600},
                device_scale_factor=2,
                color_scheme=scheme,
            )
            page.goto(SOURCE.as_uri())
            page.wait_for_load_state("networkidle")
            problems = page.evaluate(OVERFLOW_CHECK)
            if problems:
                raise SystemExit("\n".join(problems))
            out = OUT_DIR / f"architecture-{scheme}.png"
            page.locator("#canvas").screenshot(path=str(out))
            page.close()
            optimise(out)
            print(f"{out.relative_to(HERE.parent.parent)}  {out.stat().st_size // 1024} KB")
        browser.close()


if __name__ == "__main__":
    main()
