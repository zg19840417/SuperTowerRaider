from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
OUTPUT_ROOT = ROOT / "Assets" / "Resources" / "UI" / "Pixel"
SIZE = 48

ELEMENTS = {
    "water": {"fill": (34, 154, 238, 255), "rim": (8, 54, 116, 255), "shine": (184, 238, 255, 255)},
    "fire": {"fill": (232, 58, 28, 255), "rim": (116, 20, 12, 255), "shine": (255, 198, 66, 255)},
    "wind": {"fill": (48, 176, 78, 255), "rim": (18, 88, 38, 255), "shine": (204, 242, 98, 255)},
    "light": {"fill": (238, 192, 54, 255), "rim": (126, 82, 10, 255), "shine": (255, 254, 214, 255)},
    "dark": {"fill": (118, 58, 192, 255), "rim": (42, 24, 86, 255), "shine": (222, 168, 255, 255)},
}

PROFESSIONS = ("attack", "defense", "support")
INK = (22, 14, 10, 255)
WHITE = (255, 248, 222, 255)


def draw_base(draw: ImageDraw.ImageDraw, element: str) -> None:
    colors = ELEMENTS[element]
    # Strong, simple circular badge. It reads better than the old detailed diamond at 30px.
    draw.ellipse((2, 2, 45, 45), fill=colors["rim"])
    draw.ellipse((6, 6, 41, 41), fill=colors["fill"])
    draw.arc((10, 8, 36, 34), 190, 292, fill=colors["shine"], width=4)
    draw.rectangle((9, 35, 38, 39), fill=(0, 0, 0, 42))


def draw_attack(draw: ImageDraw.ImageDraw) -> None:
    # Chunky sword, intentionally oversized for card-top readability.
    draw.line((15, 35, 35, 15), fill=INK, width=11)
    draw.line((16, 34, 36, 14), fill=WHITE, width=7)
    draw.rectangle((10, 34, 22, 40), fill=INK)
    draw.rectangle((13, 31, 21, 37), fill=WHITE)
    draw.rectangle((31, 10, 39, 18), fill=WHITE)
    draw.rectangle((35, 9, 39, 13), fill=(255, 220, 92, 255))


def draw_defense(draw: ImageDraw.ImageDraw) -> None:
    # Large shield silhouette with a single vertical highlight.
    draw.polygon([(24, 8), (38, 14), (35, 31), (24, 41), (13, 31), (10, 14)], fill=INK)
    draw.polygon([(24, 12), (34, 17), (32, 29), (24, 36), (16, 29), (14, 17)], fill=WHITE)
    draw.rectangle((22, 14, 26, 35), fill=(112, 206, 255, 255))
    draw.rectangle((17, 21, 31, 25), fill=(112, 206, 255, 255))


def draw_support(draw: ImageDraw.ImageDraw) -> None:
    # Bold plus sign, no extra sparkles. Small UI needs this bluntness.
    draw.rectangle((18, 8, 30, 40), fill=INK)
    draw.rectangle((8, 18, 40, 30), fill=INK)
    draw.rectangle((21, 10, 27, 38), fill=WHITE)
    draw.rectangle((10, 21, 38, 27), fill=WHITE)
    draw.rectangle((22, 17, 26, 31), fill=(118, 255, 138, 255))
    draw.rectangle((17, 22, 31, 26), fill=(118, 255, 138, 255))


def build_icon(element: str, profession: str) -> Image.Image:
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image, "RGBA")
    draw_base(draw, element)
    if profession == "attack":
        draw_attack(draw)
    elif profession == "defense":
        draw_defense(draw)
    else:
        draw_support(draw)
    return image


def main() -> None:
    OUTPUT_ROOT.mkdir(parents=True, exist_ok=True)
    for element in ELEMENTS:
        for profession in PROFESSIONS:
            build_icon(element, profession).save(OUTPUT_ROOT / f"icon_role_{element}_{profession}.png")
    print(f"Generated {len(ELEMENTS) * len(PROFESSIONS)} icons in {OUTPUT_ROOT}")


if __name__ == "__main__":
    main()
