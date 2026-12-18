#!/usr/bin/env python3
"""Build Steam Workshop cover and preview images from raw screenshots in images/.

Usage: python3 scripts/build-workshop-images.py   (needs: pip install pillow)
Reads images/*.png, writes workshop/image.png and workshop/previews/*.png.
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
IMAGES = ROOT / "images"
OUT = ROOT / "workshop"
PREVIEWS = OUT / "previews"
FONT = "/System/Library/Fonts/Supplemental/Impact.ttf"

GOLD = (255, 200, 61)
DARK_GOLD = (176, 116, 28)
WHITE = (255, 255, 255)


def font(size):
    return ImageFont.truetype(FONT, size)


def cover_crop(img, w, h, cx=0.5, cy=0.5):
    """Resize img to cover wxh, centered on fractional point (cx, cy)."""
    scale = max(w / img.width, h / img.height)
    img = img.resize((round(img.width * scale), round(img.height * scale)), Image.LANCZOS)
    left = round((img.width - w) * cx)
    top = round((img.height - h) * cy)
    return img.crop((left, top, left + w, top + h))


def dim(img, alpha):
    overlay = Image.new("RGB", img.size, (0, 0, 0))
    return Image.blend(img, overlay, alpha)


def stroked_text(draw, xy, text, fnt, fill, anchor="mm", stroke=6):
    draw.text(xy, text, font=fnt, fill=fill, anchor=anchor,
              stroke_width=stroke, stroke_fill=(0, 0, 0))


def magnifier_lens(base, center, radius, zoom=1.7, rim=14, source=None):
    """Paste a zoomed circular region of `source` onto dimmed `base` with a gold rim and handle."""
    cx, cy = center
    source = source or base
    src_r = radius / zoom
    region = source.crop((round(cx - src_r), round(cy - src_r),
                          round(cx + src_r), round(cy + src_r)))
    region = region.resize((radius * 2, radius * 2), Image.LANCZOS)
    region = ImageEnhance.Color(region).enhance(1.15)
    mask = Image.new("L", (radius * 2, radius * 2), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, radius * 2, radius * 2), fill=255)
    out = base.copy()
    out.paste(region, (cx - radius, cy - radius), mask)

    draw = ImageDraw.Draw(out)
    # handle: thick line from rim edge at 45 deg, bottom-right
    import math
    ax = cx + (radius + 8) * math.cos(math.pi / 4)
    ay = cy + (radius + 8) * math.sin(math.pi / 4)
    bx = ax + radius * 0.85
    by = ay + radius * 0.85
    hw = max(10, radius // 6)
    draw.line((ax + 3, ay + 4, bx + 3, by + 4), fill=(0, 0, 0, 90), width=hw)  # shadow
    draw.line((ax, ay, bx, by), fill=(58, 84, 160), width=hw)
    draw.line((ax, ay, bx, by), fill=(92, 124, 214), width=max(4, hw // 2))
    # rim: outer dark, main gold, inner light edge
    box = (cx - radius, cy - radius, cx + radius, cy + radius)
    draw.ellipse(box, outline=(60, 40, 10), width=rim + 6)
    draw.ellipse(box, outline=DARK_GOLD, width=rim)
    inner = radius - rim + 2
    draw.ellipse((cx - inner, cy - inner, cx + inner, cy + inner), outline=(255, 231, 150), width=3)
    return out


def caption_bar(img, text, height_frac=0.085):
    """Translucent black strip at the bottom with centered white text."""
    w, h = img.size
    bar_h = round(h * height_frac)
    out = img.convert("RGBA")
    strip = Image.new("RGBA", (w, bar_h), (0, 0, 0, 168))
    out.alpha_composite(strip, (0, h - bar_h))
    draw = ImageDraw.Draw(out)
    size = round(bar_h * 0.62)
    stroked_text(draw, (w / 2, h - bar_h / 2), text.upper(), font(size), WHITE,
                 anchor="mm", stroke=max(3, size // 14))
    return out.convert("RGB")


def build_cover():
    src = Image.open(IMAGES / "image (2).png").convert("RGB")  # 'star' search
    # crop into the card grid: skip the left filter panel and top search row edge
    grid = src.crop((700, 330, 2000, 1118))
    base = cover_crop(grid, 1024, 621, cx=0.5, cy=0.45)
    base = ImageEnhance.Color(base).enhance(1.25)
    base = ImageEnhance.Contrast(base).enhance(1.05)
    dimmed = dim(base, 0.55)

    center, radius = (730, 455), 140
    img = magnifier_lens(dimmed, center, radius, zoom=1.7, source=base)

    draw = ImageDraw.Draw(img)
    stroked_text(draw, (512, 30), "SEARCH ALL CARDS", font(112), GOLD, anchor="ma", stroke=9)
    stroked_text(draw, (512, 146), "yes, even the locked ones", font(52), WHITE, anchor="ma", stroke=5)
    img.save(OUT / "image.png")
    print("wrote workshop/image.png")


def preview_size(img, w=1920):
    h = round(img.height * w / img.width)
    return img.resize((w, h), Image.LANCZOS)


def build_previews():
    PREVIEWS.mkdir(exist_ok=True)
    scale = 1920 / 3024  # screenshots are ~3024 wide

    # 1: combat, highlight the magnifier button with a ring and zoom bubble
    img = Image.open(IMAGES / "image.png").convert("RGB")
    img = preview_size(img)
    draw = ImageDraw.Draw(img)
    mx, my, r = round(2535 * scale), round(78 * scale), round(105 * scale)
    draw.ellipse((mx - r, my - r, mx + r, my + r), outline=GOLD, width=8)
    # zoom bubble: enlarged crop of the icon, bottom-left area
    src = Image.open(IMAGES / "image.png").convert("RGB")
    icon = src.crop((2462, 12, 2608, 158))
    bx, by, br = 250, 300, 150
    bubble = Image.new("RGB", (br * 2, br * 2), (20, 28, 38))
    iw = br * 2 - 32
    icon_small = icon.resize((iw, round(iw * icon.height / icon.width)), Image.LANCZOS)
    bubble.paste(icon_small, (12, (br * 2 - icon_small.height) // 2))
    mask = Image.new("L", (br * 2, br * 2), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, br * 2, br * 2), fill=255)
    img.paste(bubble, (bx - br, by - br), mask)
    draw = ImageDraw.Draw(img)
    draw.ellipse((bx - br, by - br, bx + br, by + br), outline=GOLD, width=10)
    # connecting line bubble -> ring
    draw.line((bx + br - 20, by - br + 40, mx - r + 30, my + r - 10), fill=GOLD, width=6)
    stroked_text(draw, (bx + br + 60, by - 40), "CLICK THE MAGNIFIER", font(64), GOLD, anchor="lm", stroke=6)
    stroked_text(draw, (bx + br + 60, by + 40), "search without leaving your run", font(40), WHITE, anchor="lm", stroke=4)
    img.save(PREVIEWS / "1-click-the-magnifier.png")
    print("wrote previews/1-click-the-magnifier.png")

    # 2: 'star' query results
    img = preview_size(Image.open(IMAGES / "image (2).png").convert("RGB"))
    img = caption_bar(img, "Search by name or rules text")
    img.save(PREVIEWS / "2-search-by-name-or-rules-text.png")
    print("wrote previews/2-search-by-name-or-rules-text.png")

    # 3: browse everything, 675 cards visible
    img = preview_size(Image.open(IMAGES / "image (3).png").convert("RGB"))
    img = caption_bar(img, "Every card, even locked ones")
    img.save(PREVIEWS / "3-every-card-even-locked-ones.png")
    print("wrote previews/3-every-card-even-locked-ones.png")

    # 4: pool filter with tooltip
    img = preview_size(Image.open(IMAGES / "image (5).png").convert("RGB"))
    img = caption_bar(img, "Filter by pool, type, rarity, cost")
    img.save(PREVIEWS / "4-filter-by-pool-type-rarity-cost.png")
    print("wrote previews/4-filter-by-pool-type-rarity-cost.png")


if __name__ == "__main__":
    build_cover()
    build_previews()
