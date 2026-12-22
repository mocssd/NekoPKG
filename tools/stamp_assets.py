#!/usr/bin/env python3
# NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
"""为 Assets 下的原创 PNG 添加可见水印与 PNG 底层时间戳/版权元数据，并重建 app.ico。"""
from __future__ import annotations

import binascii
import struct
import sys
import zlib
from datetime import datetime, timezone
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "src" / "NekoPKG" / "Assets"

SIGNATURE = b"\x89PNG\r\n\x1a\n"
KEEP_CHUNKS = {b"IHDR", b"PLTE", b"IDAT", b"IEND", b"tRNS"}

AUTHOR = "mocssd"
COPYRIGHT = "Copyright (c) 2026 mocssd. Licensed under CC BY-NC 4.0."
LICENSE = "CC BY-NC 4.0"
LICENSE_URL = "https://creativecommons.org/licenses/by-nc/4.0/"
SOURCE = "https://github.com/mocssd/NekoPKG"
WATERMARK = "mocssd"


def png_chunk(kind: bytes, data: bytes) -> bytes:
    crc = binascii.crc32(kind + data) & 0xFFFFFFFF
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", crc)


def text_chunk(keyword: str, value: str) -> bytes:
    keyword.encode("latin-1")
    return png_chunk(b"tEXt", keyword.encode("latin-1") + b"\x00" + value.encode("latin-1"))


def tIME_chunk(dt: datetime) -> bytes:
    u = dt.astimezone(timezone.utc)
    data = struct.pack(">HBBBBB", u.year, u.month, u.day, u.hour, u.minute, u.second)
    return png_chunk(b"tIME", data)


def split_png(raw: bytes):
    if raw[:8] != SIGNATURE:
        raise ValueError("not a PNG file")
    pos = 8
    chunks = []
    while pos < len(raw):
        length = struct.unpack(">I", raw[pos:pos + 4])[0]
        kind = raw[pos + 4:pos + 8]
        data = raw[pos + 8:pos + 8 + length]
        crc = struct.unpack(">I", raw[pos + 8 + length:pos + 12 + length])[0]
        if binascii.crc32(kind + data) & 0xFFFFFFFF != crc:
            raise ValueError(f"bad CRC in {kind!r}")
        chunks.append((kind, data, raw[pos:pos + 12 + length]))
        pos += 12 + length
    if not chunks or chunks[0][0] != b"IHDR":
        raise ValueError("IHDR must be first")
    return chunks


def load_font(size: int):
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf",
        r"C:\Windows\Fonts\arialbd.ttf",
        r"C:\Windows\Fonts\msyhbd.ttc",
    ]
    for c in candidates:
        try:
            return ImageFont.truetype(c, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def stamp_visible(img: Image.Image, name: str) -> Image.Image:
    base = img.convert("RGBA")
    w, h = base.size
    font_size = max(20, int(min(w, h) * 0.042))
    font = load_font(font_size)
    text = "@mocssd"
    # 透明叠加层，避免直接修改原像素的 alpha 边缘
    overlay = Image.new("RGBA", base.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    bbox = draw.textbbox((0, 0), text, font=font, stroke_width=0)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    margin_x = int(w * 0.035)
    margin_y = int(h * 0.03)
    x = w - tw - margin_x
    y = h - th - margin_y - bbox[1]
    stroke = max(2, font_size // 14)
    # 阴影 + 深紫描边 + 白色半透明字，浅色/深色背景均可读
    shadow = (28, 14, 52, 170)
    draw.text((x + 2, y + 3), text, font=font, fill=shadow, stroke_width=stroke, stroke_fill=shadow)
    draw.text((x, y), text, font=font, fill=(255, 255, 255, 230), stroke_width=stroke, stroke_fill=(91, 33, 182, 210))
    out = Image.alpha_composite(base, overlay)
    print(f"  visible watermark: {name} {w}x{h} font={font_size} at ({x},{y})")
    return out


def write_stamped_png(src: Path, creation: datetime) -> None:
    img = Image.open(src)
    stamped = stamp_visible(img, src.name)
    # 重新编码为干净 PNG，随后重建所有块（彻底清除旧元数据）
    import io
    buf = io.BytesIO()
    stamped.save(buf, format="PNG", optimize=False, compress_level=6)
    chunks = split_png(buf.getvalue())
    ihdr = chunks[0][2]
    rest = [raw for kind, _data, raw in chunks[1:] if kind in KEEP_CHUNKS]
    created_iso = creation.isoformat(timespec="seconds")
    meta = [
        tIME_chunk(creation),
        text_chunk("Author", AUTHOR),
        text_chunk("Copyright", COPYRIGHT),
        text_chunk("Creation Time", created_iso),
        text_chunk("License", LICENSE),
        text_chunk("License URL", LICENSE_URL),
        text_chunk("Source", SOURCE),
        text_chunk("Watermark", WATERMARK),
        text_chunk("Software", "NekoPKG 1.1.0"),
    ]
    out = SIGNATURE + ihdr + b"".join(meta) + b"".join(rest)
    # 校验：文件头之后第一个块应为 tIME，且位于 0x21
    parsed = split_png(out)
    assert parsed[1][0] == b"tIME", parsed[1][0]
    assert len(SIGNATURE + ihdr) == 0x21, len(SIGNATURE + ihdr)
    src.write_bytes(out)
    print(f"  wrote {src.name}: {len(out)} bytes; first metadata at 0x21 -> {parsed[1][0].decode()}")


def build_ico(src: Path, dst: Path) -> None:
    img = Image.open(src).convert("RGBA")
    sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
    img.save(dst, format="ICO", sizes=sizes)
    print(f"  wrote {dst.name}: {dst.stat().st_size} bytes, sizes={sizes}")


def main() -> int:
    files = ["app_icon.png", "neko_mascot.png", "neko_search.png", "neko_box.png", "neko_banner.png"]
    creation = datetime.now().astimezone()
    for f in files:
        write_stamped_png(ASSETS / f, creation)
    build_ico(ASSETS / "app_icon.png", ASSETS / "app.ico")
    return 0


if __name__ == "__main__":
    sys.exit(main())