#!/usr/bin/env python3
"""Render the PNG icons from the vector marks. Needs rsvg-convert (librsvg2-bin)."""

import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HICOLOR = ROOT / "packaging" / "icons" / "hicolor"
FULL = HICOLOR / "scalable" / "apps" / "gesher.svg"
SMALL = ROOT / "branding" / "gesher-small.svg"
SIZES = {16: SMALL, 24: SMALL, 32: SMALL, 48: FULL, 64: FULL, 128: FULL, 256: FULL, 512: FULL}


def main() -> None:
    if shutil.which("rsvg-convert") is None:
        raise SystemExit("Need rsvg-convert: sudo apt install librsvg2-bin")

    for size, source in SIZES.items():
        out = HICOLOR / f"{size}x{size}" / "apps" / "gesher.png"
        out.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(
            ["rsvg-convert", "-w", str(size), "-h", str(size), "-o", str(out), str(source)], check=True)
        print(out.relative_to(ROOT))


if __name__ == "__main__":
    main()
