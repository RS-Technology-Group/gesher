#!/usr/bin/env python3
from __future__ import annotations

import base64
import io
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SVG = ROOT / "packaging" / "icons" / "hicolor" / "scalable" / "apps" / "gesher.svg"
MASTER = ROOT / "branding" / "gesher-mark.png"
REF_JPG = ROOT / "branding" / "gesher-mark-7c-reference.jpg"
HICOLOR = ROOT / "packaging" / "icons" / "hicolor"
SIZES = (16, 24, 32, 48, 64, 128, 256, 512)
TEAL = (15, 42, 50, 255)


def prepare_master() -> Path:
    try:
        from PIL import Image
    except ImportError as exc:
        raise SystemExit("Need pillow: pip install pillow") from exc

    if MASTER.is_file():
        src = Image.open(MASTER).convert("RGBA")
    elif REF_JPG.is_file():
        src = Image.open(REF_JPG).convert("RGBA")
    else:
        raise SystemExit(f"missing {MASTER} or {REF_JPG}")

    pix = src.load()
    w, h = src.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = pix[x, y]
            if a == 0:
                continue
            if r >= 245 and g >= 245 and b >= 245:
                pix[x, y] = (0, 0, 0, 0)
                continue
            is_gold = (r + g) > 220 and r > 140 and b < 140
            if not is_gold and r < 60 and g < 110 and b < 120:
                pix[x, y] = (
                    int(r * 0.25 + TEAL[0] * 0.75),
                    int(g * 0.25 + TEAL[1] * 0.75),
                    int(b * 0.25 + TEAL[2] * 0.75),
                    255,
                )

    MASTER.parent.mkdir(parents=True, exist_ok=True)
    src.save(MASTER, optimize=True)
    return MASTER


def render_from_master(master: Path) -> None:
    from PIL import Image

    im = Image.open(master).convert("RGBA")
    for size in SIZES:
        out_dir = HICOLOR / f"{size}x{size}" / "apps"
        out_dir.mkdir(parents=True, exist_ok=True)
        out = out_dir / "gesher.png"
        im.resize((size, size), Image.Resampling.LANCZOS).save(out, optimize=True)
        print(out.relative_to(ROOT))

    buf = io.BytesIO()
    im.resize((256, 256), Image.Resampling.LANCZOS).save(buf, format="PNG", optimize=True)
    b64 = base64.b64encode(buf.getvalue()).decode("ascii")
    svg = (
        '<?xml version="1.0" encoding="UTF-8"?>\n'
        '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
        'viewBox="0 0 128 128" width="128" height="128" role="img" aria-label="Gesher">\n'
        f'  <image width="128" height="128" href="data:image/png;base64,{b64}" '
        f'xlink:href="data:image/png;base64,{b64}"/>\n'
        "</svg>\n"
    )
    SVG.parent.mkdir(parents=True, exist_ok=True)
    SVG.write_text(svg)
    print(SVG.relative_to(ROOT))


def render_with_cairosvg() -> bool:
    try:
        import cairosvg
    except ImportError:
        return False

    for size in SIZES:
        out_dir = HICOLOR / f"{size}x{size}" / "apps"
        out_dir.mkdir(parents=True, exist_ok=True)
        out = out_dir / "gesher.png"
        cairosvg.svg2png(url=str(SVG), write_to=str(out), output_width=size, output_height=size)
        print(out.relative_to(ROOT))
    return True


def render_with_rsvg() -> bool:
    tool = shutil.which("rsvg-convert")
    if tool is None:
        return False

    for size in SIZES:
        out_dir = HICOLOR / f"{size}x{size}" / "apps"
        out_dir.mkdir(parents=True, exist_ok=True)
        out = out_dir / "gesher.png"
        subprocess.run(
            [tool, "-w", str(size), "-h", str(size), "-o", str(out), str(SVG)],
            check=True,
        )
        print(out.relative_to(ROOT))
    return True


def main() -> None:
    if REF_JPG.is_file() or MASTER.is_file():
        render_from_master(prepare_master())
        return
    if not SVG.is_file():
        raise SystemExit(f"missing {SVG}")
    if render_with_cairosvg() or render_with_rsvg():
        return
    raise SystemExit("Need branding mark, cairosvg, or rsvg-convert")


if __name__ == "__main__":
    main()
