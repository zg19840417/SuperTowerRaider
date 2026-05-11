from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
OUTPUT_ROOT = ROOT / "Assets" / "Resources" / "UI" / "Effects"
SIZE = 128
ATTACK_FRAMES = 10
HEAL_FRAMES = 14


def put_pixel(draw: ImageDraw.ImageDraw, x: float, y: float, color, size: int = 1) -> None:
    ix = int(round(x))
    iy = int(round(y))
    if size <= 1:
        draw.point((ix, iy), fill=color)
        return

    half = size // 2
    draw.rectangle((ix - half, iy - half, ix + half, iy + half), fill=color)


def draw_thin_line(draw: ImageDraw.ImageDraw, x0: float, y0: float, x1: float, y1: float, color, width: int = 1) -> None:
    draw.line((int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))), fill=color, width=width)


def draw_arc_pixels(
    draw: ImageDraw.ImageDraw,
    cx: float,
    cy: float,
    rx: float,
    ry: float,
    start_deg: float,
    end_deg: float,
    color,
    step_deg: float = 3.0,
    size: int = 1,
) -> None:
    step = step_deg if end_deg >= start_deg else -step_deg
    angle = start_deg
    while (step > 0 and angle <= end_deg) or (step < 0 and angle >= end_deg):
        rad = math.radians(angle)
        put_pixel(draw, cx + math.cos(rad) * rx, cy + math.sin(rad) * ry, color, size)
        angle += step


def draw_attack_frame(frame: int) -> Image.Image:
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image, "RGBA")
    t = frame / max(1, ATTACK_FRAMES - 1)
    fade = max(0.0, 1.0 - t)

    alpha = int(245 * max(0.0, 1.0 - t * 0.74))
    head = min(1.0, t * 1.45)
    tail = max(0.0, head - 0.72)
    start_x = 32 + (86 - 32) * tail
    start_y = 92 + (38 - 92) * tail
    end_x = 32 + (86 - 32) * head
    end_y = 92 + (38 - 92) * head

    # One readable diagonal scar: compact, sharp, and not screen-filling.
    if head > 0:
        draw_thin_line(draw, start_x, start_y, end_x, end_y, (255, 255, 224, alpha), 3)
        draw_thin_line(draw, start_x + 2, start_y + 3, end_x + 2, end_y + 3, (255, 142, 38, int(alpha * 0.78)), 2)
        draw_thin_line(draw, start_x - 3, start_y - 2, end_x - 3, end_y - 2, (255, 226, 104, int(alpha * 0.48)), 1)

    # A short afterimage, only near the cut.
    ghost_alpha = int(130 * fade)
    if ghost_alpha > 0 and t > 0.18:
        draw_thin_line(draw, start_x - 7, start_y - 5, end_x - 8, end_y - 6, (255, 210, 96, ghost_alpha), 1)
        draw_thin_line(draw, start_x + 7, start_y + 6, end_x + 7, end_y + 6, (190, 40, 22, int(ghost_alpha * 0.7)), 1)

    # Tiny sparks on the blade path, not a radial explosion.
    for index in range(14):
        local = ((index * 7) % 14) / 13.0
        if local < tail or local > head:
            continue
        x = 32 + (86 - 32) * local + ((index % 3) - 1) * 4
        y = 92 + (38 - 92) * local + ((index % 5) - 2) * 2
        spark_alpha = int(alpha * (0.45 + (index % 3) * 0.18))
        put_pixel(draw, x, y, (255, 190, 52, spark_alpha), 1 if index % 4 else 2)

    return image


def draw_heal_frame(frame: int) -> Image.Image:
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image, "RGBA")
    t = frame / max(1, HEAL_FRAMES - 1)

    cx = 64
    cy = 72 - t * 18
    bloom = math.sin(t * math.pi)
    ring_alpha = int(185 * bloom)
    mote_alpha = int(230 * max(0.0, 1.0 - t * 0.58))
    core_alpha = int(225 * max(0.0, 1.0 - abs(t - 0.34) * 1.65))

    # Three thin ellipses, no filled blocks.
    for radius, yscale, alpha_scale in [(22 + t * 20, 0.52, 1.0), (15 + t * 13, 0.46, 0.55), (31 + t * 17, 0.56, 0.38)]:
        for step in range(0, 360, 5):
            if (step + frame * 9) % 15 == 0:
                continue
            rad = math.radians(step + t * 24)
            alpha = int(ring_alpha * alpha_scale)
            put_pixel(draw, cx + math.cos(rad) * radius, cy + math.sin(rad) * radius * yscale, (128, 255, 148, alpha), 1)

    # Delicate rising particles and hairline trails.
    for index in range(36):
        lane = (index % 9) - 4
        speed = 26 + (index % 5) * 8
        phase = ((index * 13) % 31) / 31.0
        local = (t + phase) % 1.0
        x = cx + lane * 6 + math.sin((local + index) * math.tau) * (3 + index % 3)
        y = 100 - local * speed - (index % 4) * 4
        alpha = int(mote_alpha * (1.0 - local * 0.45))
        color = (112, 255, 135, alpha) if index % 3 else (232, 255, 144, alpha)
        put_pixel(draw, x, y, color, 1 if index % 7 else 2)
        if index % 4 == 0:
            draw_thin_line(draw, x, y + 3, x, y + 9, (92, 255, 120, int(alpha * 0.28)), 1)

    # Clear healing crosses: several readable plus signs with pixel-level strokes.
    if core_alpha > 0:
        for px, py, scale, phase in [
            (cx, cy, 1.0, 0.00),
            (cx - 25, cy + 7, 0.62, 0.12),
            (cx + 25, cy + 5, 0.62, 0.18),
            (cx - 16, cy - 20, 0.48, 0.28),
            (cx + 17, cy - 22, 0.48, 0.34),
        ]:
            pulse = max(0.0, 1.0 - abs(t - phase - 0.30) * 2.4)
            plus_alpha = int(core_alpha * max(0.46, pulse) * scale)
            arm = int(13 * scale)
            width = 2 if scale >= 0.6 else 1
            draw_thin_line(draw, px, py - arm, px, py + arm, (220, 255, 210, plus_alpha), width)
            draw_thin_line(draw, px - arm, py, px + arm, py, (220, 255, 210, plus_alpha), width)
            draw_thin_line(draw, px, py - max(4, arm - 5), px, py + max(4, arm - 5), (255, 255, 232, min(255, plus_alpha + 35)), 1)
            draw_thin_line(draw, px - max(4, arm - 5), py, px + max(4, arm - 5), py, (255, 255, 232, min(255, plus_alpha + 35)), 1)

    # Small star glints.
    for index, (gx, gy) in enumerate([(42, 45), (87, 48), (50, 82), (82, 89), (64, 37)]):
        local = max(0.0, 1.0 - abs(t - (0.18 + index * 0.11)) * 5.2)
        alpha = int(190 * local)
        if alpha <= 0:
            continue
        draw_thin_line(draw, gx - 3, gy, gx + 3, gy, (218, 255, 156, alpha), 1)
        draw_thin_line(draw, gx, gy - 3, gx, gy + 3, (218, 255, 156, alpha), 1)

    return image


def save_frames(prefix: str, count: int, builder) -> None:
    OUTPUT_ROOT.mkdir(parents=True, exist_ok=True)
    for old in OUTPUT_ROOT.glob(prefix + "_*.png"):
        old.unlink()

    for frame in range(count):
        builder(frame).save(OUTPUT_ROOT / f"{prefix}_{frame:02d}.png")


def main() -> None:
    save_frames("fx_attack", ATTACK_FRAMES, draw_attack_frame)
    save_frames("fx_heal", HEAL_FRAMES, draw_heal_frame)
    print(f"Generated {ATTACK_FRAMES + HEAL_FRAMES} refined frames in {OUTPUT_ROOT}")


if __name__ == "__main__":
    main()
