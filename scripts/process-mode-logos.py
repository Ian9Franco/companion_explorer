#!/usr/bin/env python3
"""Bake rounded-corner PNGs and multi-size ICOs from source logo JPEGs."""

from __future__ import annotations

import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw

REPO = Path(__file__).resolve().parent.parent
SRC_MANUAL = Path(
    "/home/ubuntu/.cursor/projects/agent-repos-companion-explorer/assets/"
    "93ad5cd2a1441ee94ed1a9c96b52b1af07b255c232562cee22755c9579022911.jpg"
)
SRC_BRAIN = Path(
    "/home/ubuntu/.cursor/projects/agent-repos-companion-explorer/assets/"
    "97e9a6cc8859dfb464f456888477465c489c9b7e53d67b47089315c23ba68963.jpg"
)
OUT_DIR = REPO / "brands" / "companion"

PNG_SIZE = 512
CORNER_RX = 112  # ~22% of 512, matches legacy logo.svg rx=28 @ 128px
ICO_SIZES = (16, 24, 32, 48, 64, 128, 256)


def square_crop(img: Image.Image) -> Image.Image:
    w, h = img.size
    side = min(w, h)
    left = (w - side) // 2
    top = (h - side) // 2
    return img.crop((left, top, left + side, top + side))


def rounded_square(img: Image.Image, size: int, radius: int) -> Image.Image:
    img = square_crop(img).resize((size, size), Image.Resampling.LANCZOS)
    if img.mode != "RGBA":
        img = img.convert("RGBA")
    mask = Image.new("L", (size, size), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle((0, 0, size - 1, size - 1), radius=radius, fill=255)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return out


def save_ico(images: list[Image.Image], path: Path) -> None:
    """Write a Windows .ico with embedded PNG payloads (Vista+)."""
    path.parent.mkdir(parents=True, exist_ok=True)
    entries: list[tuple[int, bytes]] = []
    for im in images:
        w, h = im.size
        from io import BytesIO

        buf = BytesIO()
        im.save(buf, format="PNG")
        entries.append((w, buf.getvalue()))

    header = struct.pack("<HHH", 0, 1, len(entries))
    offset = 6 + 16 * len(entries)
    dir_bytes = b""
    data_chunks: list[bytes] = []
    for size, png in entries:
        w = size if size < 256 else 0
        h = size if size < 256 else 0
        dir_bytes += struct.pack("<BBBBHHII", w, h, 0, 0, 1, 32, len(png), offset)
        data_chunks.append(png)
        offset += len(png)
    with path.open("wb") as f:
        f.write(header + dir_bytes + b"".join(data_chunks))


def build(name: str, src: Path, png_name: str, ico_name: str) -> None:
    if not src.is_file():
        raise SystemExit(f"Missing source image: {src}")
    master = rounded_square(Image.open(src), PNG_SIZE, CORNER_RX)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    master.save(OUT_DIR / png_name, optimize=True)
    ico_images = [rounded_square(Image.open(src), s, max(4, round(s * CORNER_RX / PNG_SIZE))) for s in ICO_SIZES]
    save_ico(ico_images, OUT_DIR / ico_name)
    print(f"wrote {png_name}, {ico_name}")


def main() -> None:
    build("manual", SRC_MANUAL, "logo-manual.png", "app-icon-manual.ico")
    build("brain", SRC_BRAIN, "logo-brain.png", "app-icon-brain.ico")


if __name__ == "__main__":
    main()