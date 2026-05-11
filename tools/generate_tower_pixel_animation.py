from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
OUTPUT_ROOT = ROOT / "Assets" / "Resources" / "UI" / "Tower"
WIDTH = 320
HEIGHT = 180
FPS = 8
DURATION_SECONDS = 3
FRAME_COUNT = FPS * DURATION_SECONDS


PALETTE = {
    "void": (14, 10, 8, 255),
    "wall_far": (35, 26, 20, 255),
    "wall_mid": (57, 41, 29, 255),
    "wall_near": (92, 65, 42, 255),
    "floor": (72, 51, 34, 255),
    "edge": (156, 105, 52, 255),
    "gold": (231, 170, 64, 255),
    "red": (128, 27, 18, 255),
    "shadow": (7, 5, 4, 255),
    "torch": (255, 190, 66, 255),
    "mist": (172, 151, 120, 58),
}


def rect_at_depth(depth: float) -> tuple[int, int, int, int]:
    depth = max(0.0, min(1.0, depth))
    left = int(12 + depth * 126)
    right = WIDTH - left
    top = int(10 + depth * 58)
    bottom = HEIGHT - int(10 + depth * 36)
    return left, top, right, bottom


def mix(a: tuple[int, int, int, int], b: tuple[int, int, int, int], t: float) -> tuple[int, int, int, int]:
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(4))


def draw_background(draw: ImageDraw.ImageDraw) -> None:
    for y in range(HEIGHT):
        t = y / max(1, HEIGHT - 1)
        draw.line((0, y, WIDTH, y), fill=mix((28, 20, 15, 255), (9, 7, 7, 255), t))

    glow = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))
    glow_draw = ImageDraw.Draw(glow, "RGBA")
    glow_draw.ellipse((88, 28, 232, 154), fill=(105, 64, 24, 42))
    glow_draw.ellipse((118, 58, 202, 132), fill=(236, 150, 52, 38))
    return glow


def draw_corridor_frame(draw: ImageDraw.ImageDraw, depth: float, color: tuple[int, int, int, int]) -> None:
    l, t, r, b = rect_at_depth(depth)
    nl, nt, nr, nb = rect_at_depth(min(depth + 0.16, 0.98))
    draw.polygon(((l, t), (nl, nt), (nl, nb), (l, b)), fill=mix(color, PALETTE["shadow"], 0.18))
    draw.polygon(((r, t), (nr, nt), (nr, nb), (r, b)), fill=mix(color, PALETTE["edge"], 0.10))
    draw.polygon(((l, t), (r, t), (nr, nt), (nl, nt)), fill=mix(color, PALETTE["edge"], 0.22))
    draw.polygon(((l, b), (r, b), (nr, nb), (nl, nb)), fill=mix(color, PALETTE["shadow"], 0.28))
    draw.rectangle((l, t, r, t + 2), fill=PALETTE["edge"])
    draw.rectangle((l, b - 3, r, b), fill=PALETTE["shadow"])
    draw.rectangle((l, t, l + 2, b), fill=mix(PALETTE["shadow"], color, 0.20))
    draw.rectangle((r - 2, t, r, b), fill=mix(PALETTE["edge"], color, 0.15))


def draw_floor(draw: ImageDraw.ImageDraw, frame: int, stairs: bool) -> None:
    horizon = 76 if not stairs else 64
    vanishing = (WIDTH // 2, horizon)
    draw.polygon(((20, HEIGHT), (300, HEIGHT), (198, horizon), (122, horizon)), fill=PALETTE["floor"])
    draw.line((0, HEIGHT - 1, WIDTH, HEIGHT - 1), fill=(188, 126, 59, 255), width=2)

    for side in (-1, 1):
        for i in range(5):
            x = WIDTH // 2 + side * (18 + i * 31)
            draw.line((x, HEIGHT, vanishing[0] + side * (7 + i * 4), horizon), fill=(33, 24, 18, 120), width=1)

    for i in range(9):
        y = int(horizon + ((i * 19 + frame * (5 if stairs else 7)) % (HEIGHT - horizon + 26)))
        p = (y - horizon) / max(1, HEIGHT - horizon)
        half = int(26 + 146 * p)
        shade = 0.14 + p * 0.22
        draw.line((WIDTH // 2 - half, y, WIDTH // 2 + half, y), fill=mix(PALETTE["edge"], PALETTE["shadow"], shade), width=2 if p > 0.62 else 1)

    for i in range(28):
        x = (i * 37 + frame * 3) % WIDTH
        y = horizon + 16 + ((i * 23 + frame * 6) % (HEIGHT - horizon - 18))
        p = (y - horizon) / max(1, HEIGHT - horizon)
        if abs(x - WIDTH // 2) < 18 + p * 120:
            draw.point((x, y), fill=(182, 128, 71, 90))


def draw_side_pillars(draw: ImageDraw.ImageDraw, frame: int) -> None:
    for i in range(3):
        depth = ((i / 3.0) + frame / FRAME_COUNT) % 1.0
        y_top = int(8 + depth * 74)
        y_bottom = HEIGHT
        pillar_w = int(7 + depth * 17)
        inset = int(66 + depth * 92)
        color = mix(PALETTE["wall_far"], PALETTE["wall_near"], depth)
        for side in (-1, 1):
            x = WIDTH // 2 + side * inset
            x0 = x - pillar_w if side > 0 else x
            x1 = x if side > 0 else x + pillar_w
            draw.rectangle((x0, y_top, x1, y_bottom), fill=color)
            draw.rectangle((x0, y_top, x1, y_top + 3), fill=PALETTE["edge"])
            draw.rectangle((x0, y_top, x0 + 2, y_bottom), fill=PALETTE["shadow"])
            draw.rectangle((x1 - 2, y_top, x1, y_bottom), fill=mix(PALETTE["edge"], color, 0.25))


def draw_far_gate(draw: ImageDraw.ImageDraw, frame: int) -> None:
    pulse = (frame % 8) / 7.0
    cx = WIDTH // 2
    top = 56
    bottom = 123
    half = 26
    draw.rectangle((cx - half - 5, top - 4, cx + half + 5, bottom + 5), fill=(31, 21, 17, 255))
    draw.rectangle((cx - half, top, cx + half, bottom), fill=(91, 28, 20, 255))
    draw.rectangle((cx - half, top, cx + half, top + 4), fill=(183, 57, 31, 255))
    draw.rectangle((cx - 2, top + 8, cx + 2, bottom - 8), fill=(45, 18, 15, 255))
    draw.rectangle((cx - half + 7, top + 12, cx - half + 12, bottom - 12), fill=(54, 22, 17, 255))
    draw.rectangle((cx + half - 12, top + 12, cx + half - 7, bottom - 12), fill=(54, 22, 17, 255))
    draw.rectangle((cx - 4, 88, cx + 4, 96), fill=mix(PALETTE["gold"], (255, 240, 150, 255), pulse * 0.45))


def draw_wall_detail(draw: ImageDraw.ImageDraw, frame: int) -> None:
    for side in (-1, 1):
        base_x = 40 if side < 0 else WIDTH - 40
        for i in range(4):
            y = 34 + i * 29 + (frame % 3)
            length = 18 + (i % 2) * 9
            x0 = base_x - length if side > 0 else base_x
            x1 = base_x if side > 0 else base_x + length
            draw.line((x0, y, x1, y - 4), fill=(29, 22, 17, 150), width=2)
            draw.line((x0, y + 1, x1, y - 3), fill=(127, 88, 45, 70), width=1)


def draw_torch_flicker(draw: ImageDraw.ImageDraw, frame: int) -> None:
    flicker = (frame % 6) / 5.0
    for sx in (1, -1):
        x = WIDTH // 2 + sx * 104
        y = 64 + int(flicker * 3)
        draw.ellipse((x - 18, y - 22, x + 18, y + 20), fill=(255, 126, 30, 28))
        draw.rectangle((x - 3, y, x + 3, y + 16), fill=(64, 38, 18, 255))
        draw.polygon(((x, y - 15), (x - 7, y - 2), (x + 6, y + 1)), fill=(255, 109, 29, 255))
        draw.polygon(((x + 1, y - 11), (x - 3, y - 1), (x + 4, y)), fill=(255, 232, 110, 255))


def draw_dust(draw: ImageDraw.ImageDraw, frame: int) -> None:
    for i in range(36):
        x = (i * 47 + frame * (2 + i % 3)) % WIDTH
        y = 22 + ((i * 31 + frame * (1 + i % 4)) % 116)
        alpha = 22 + (i % 4) * 9
        draw.rectangle((x, y, x + 1, y + 1), fill=(225, 184, 117, alpha))


def draw_walk_frame(frame: int) -> Image.Image:
    image = Image.new("RGBA", (WIDTH, HEIGHT), PALETTE["void"])
    draw = ImageDraw.Draw(image, "RGBA")
    phase = frame / FRAME_COUNT

    image.alpha_composite(draw_background(draw))
    colors = [PALETTE["wall_far"], PALETTE["wall_mid"], PALETTE["wall_near"]]
    for index in range(3):
        depth = ((index / 3.0) + phase * 0.92) % 1.0
        color = mix(colors[0], colors[-1], depth)
        draw_corridor_frame(draw, depth, color)

    draw_floor(draw, frame, False)
    draw_far_gate(draw, frame)
    draw_wall_detail(draw, frame)
    draw_side_pillars(draw, frame)
    draw_torch_flicker(draw, frame)
    draw_dust(draw, frame)
    return image


def draw_stairs_frame(frame: int) -> Image.Image:
    image = Image.new("RGBA", (WIDTH, HEIGHT), PALETTE["void"])
    draw = ImageDraw.Draw(image, "RGBA")
    phase = frame / FRAME_COUNT

    image.alpha_composite(draw_background(draw))
    for index in range(3):
        depth = ((index / 3.0) + phase * 0.74) % 1.0
        color = mix(PALETTE["wall_far"], PALETTE["wall_near"], depth)
        draw_corridor_frame(draw, depth, color)

    draw_floor(draw, frame, True)
    for index in range(7):
        y = int(46 + ((index * 22 + frame * 5) % 134))
        width = int(44 + y * 1.24)
        x0 = (WIDTH - width) // 2
        x1 = (WIDTH + width) // 2
        draw.rectangle((x0, y, x1, y + 7), fill=PALETTE["wall_near"])
        draw.rectangle((x0, y, x1, y + 2), fill=PALETTE["gold"])
        draw.rectangle((x0, y + 7, x1, y + 10), fill=PALETTE["shadow"])

    draw_side_pillars(draw, frame)
    draw_torch_flicker(draw, frame)
    draw_dust(draw, frame)
    return image


def save_frames(prefix: str, builder) -> None:
    OUTPUT_ROOT.mkdir(parents=True, exist_ok=True)
    for frame in range(FRAME_COUNT):
        image = builder(frame)
        image.save(OUTPUT_ROOT / f"{prefix}_{frame:02d}.png")


def main() -> None:
    save_frames("tower_walk", draw_walk_frame)
    save_frames("tower_stairs", draw_stairs_frame)
    print(f"Generated {FRAME_COUNT * 2} frames in {OUTPUT_ROOT}")


if __name__ == "__main__":
    main()
