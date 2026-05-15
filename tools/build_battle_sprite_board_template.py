from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "generated" / "battle-sprites" / "templates"

SAFE_SIZE = 384
GAP = 96
COLUMNS = 5
ROWS = 4
BACKGROUND = (255, 0, 255, 255)
SAFE_FILL = (255, 0, 255, 255)
SAFE_OUTLINE = (0, 255, 255, 255)
INNER_GUIDE = (255, 255, 0, 255)
TEXT = (255, 255, 255, 255)


def load_font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def safe_box_rect(row, column):
    x = GAP + column * (SAFE_SIZE + GAP)
    y = GAP + row * (SAFE_SIZE + GAP)
    return (x, y, x + SAFE_SIZE - 1, y + SAFE_SIZE - 1)


def draw_template(with_labels):
    width = COLUMNS * SAFE_SIZE + (COLUMNS + 1) * GAP
    height = ROWS * SAFE_SIZE + (ROWS + 1) * GAP
    image = Image.new("RGBA", (width, height), BACKGROUND)
    draw = ImageDraw.Draw(image)
    title_font = load_font(28)
    label_font = load_font(20)
    small_font = load_font(16)

    for row in range(ROWS):
        for column in range(COLUMNS):
            x0, y0, x1, y1 = safe_box_rect(row, column)
            draw.rectangle([x0, y0, x1, y1], fill=SAFE_FILL, outline=SAFE_OUTLINE, width=4)
            draw.rectangle([x0 + 18, y0 + 18, x1 - 18, y1 - 18], outline=INNER_GUIDE, width=2)
            if with_labels:
                element = ["Water", "Fire", "Wind", "Light", "Dark"][column]
                draw.text((x0 + 12, y0 + 10), f"Row {row + 1} / {element}", fill=TEXT, font=label_font)
                draw.text((x0 + 12, y1 - 58), "384x384 safe box", fill=TEXT, font=small_font)
                draw.text((x0 + 12, y1 - 34), "keep all pixels inside yellow guide", fill=TEXT, font=small_font)

    if with_labels:
        draw.text((GAP, 24), "Battle sprite board template: 5 columns x 4 rows", fill=TEXT, font=title_font)
        draw.text((GAP, 58), "One family per row. Columns: Water / Fire / Wind / Light / Dark. Magenta gaps are forbidden drawing zones.", fill=TEXT, font=small_font)

    return image


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    clean = draw_template(False)
    labeled = draw_template(True)
    clean_path = OUT_DIR / "battle_sprite_board_5x4_384_clean.png"
    labeled_path = OUT_DIR / "battle_sprite_board_5x4_384_labeled.png"
    clean.save(clean_path)
    labeled.save(labeled_path)
    print(clean_path)
    print(labeled_path)
    print(f"canvas={clean.size[0]}x{clean.size[1]}, safe={SAFE_SIZE}x{SAFE_SIZE}, gap={GAP}, grid={COLUMNS}x{ROWS}")


if __name__ == "__main__":
    main()
