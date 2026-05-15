import argparse
import json
import shutil
import time
import urllib.parse
import urllib.request
from pathlib import Path
from uuid import uuid4

from collections import deque

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
WORKFLOW_PATH = ROOT / "ZIT-0429.json"
SOURCE_DIR = ROOT / "generated" / "battle-sprites" / "source"
SLICE_DIR = ROOT / "generated" / "battle-sprites" / "slices"
PREVIEW_DIR = ROOT / "generated" / "battle-sprites" / "preview"
UNITY_DIR = ROOT / "Assets" / "Resources" / "UI" / "BattleSprites"
COMFY_URL = "http://127.0.0.1:8188"


DEPRECATION_NOTICE = """
This script is a historical ComfyUI workflow runner and is not the default approved
pipeline for replacing battle sprites.

Project rule:
- Read AGENTS.md, docs/AI_CONTEXT.md, docs/美术资源/战斗像素立绘生成规范.md,
  and docs/美术资源/缺失战斗立绘参考清单.md first.
- Build image2 prompts with tools/build_battle_sprite_image2_prompts.py.
- Generate a single preview sample and validate against existing project sprite style
  before replacing any Assets/Resources/UI/BattleSprites file.

Do not use this script for final replacement unless the project owner explicitly
approves the local ComfyUI workflow for this batch.
""".strip()


ELEMENT_TEXT = {
    "Water": ("water", "cool cyan, blue, silver-white", "crystal water beads, blue trim, soft wave ribbons"),
    "Fire": ("fire", "red, orange, gold, dark bronze", "ember sparks, warm metal, flame-shaped trim"),
    "Wind": ("wind", "green, teal, pale gold", "leaf-like cloth tabs, wind ribbons, green gems"),
    "Light": ("light", "white, gold, pale blue", "holy light trim, white-gold metal, pale blue gems"),
    "Dark": ("dark", "black-purple, deep blue, cold silver, crimson glow", "shadow mist, dark gems, violet edge light"),
}


SPRITES = [
    {
        "id": "char_sw_water_horus",
        "family": "Horus",
        "original": "Qebehsenuef",
        "element": "Water",
        "profession": "Support",
        "description": "falcon-headed Egyptian desert guardian mage with a tall beaked bird mask, narrow staff, shoulder mantle, waist cloth, anklets, talisman plates, and sand-wind magic",
        "pose": "raised staff casting a defensive desert wind spell, calm and tactical",
    },
    {
        "id": "char_sw_fire_horus",
        "family": "Horus",
        "original": "Duamutef",
        "element": "Fire",
        "profession": "Defense",
        "description": "falcon-headed Egyptian desert guardian with a tall beaked bird mask, broad shield-like mantle, short staff, golden talisman plates, waist cloth, anklets, and desert armor",
        "pose": "braced defensive stance with the staff forward and one arm guarding the team",
    },
    {
        "id": "char_sw_wind_horus",
        "family": "Horus",
        "original": "Imesety",
        "element": "Wind",
        "profession": "Support",
        "description": "falcon-headed Egyptian desert guardian mage with a tall beaked bird mask, narrow staff, shoulder mantle, waist cloth, anklets, talisman plates, and sand-wind magic",
        "pose": "swift support casting pose, staff sweeping a spiral of desert wind",
    },
    {
        "id": "char_sw_light_horus",
        "family": "Horus",
        "original": "Wedjat",
        "element": "Light",
        "profession": "Defense",
        "description": "falcon-headed Egyptian desert guardian with a tall beaked bird mask, ornate golden mantle, short staff, white talisman plates, waist cloth, anklets, and protective sun sigils",
        "pose": "upright guardian pose with luminous shield sigils around the staff",
    },
    {
        "id": "char_sw_dark_horus",
        "family": "Horus",
        "original": "Amduat",
        "element": "Dark",
        "profession": "Support",
        "description": "falcon-headed Egyptian underworld guardian mage with a tall beaked bird mask, dark shoulder mantle, narrow staff, waist cloth, anklets, talisman plates, and shadow-sand magic",
        "pose": "mysterious support casting pose, staff drawing dark sand around the feet",
    },
    {
        "id": "char_sw_dark_vampire_lord",
        "family": "Vampire Lord",
        "original": "Eirgar",
        "element": "Dark",
        "profession": "Attack",
        "description": "elegant vampire lord with swept hair, noble high-collar coat, cape, clawed gloves, bat motif, sharp fangs, jeweled brooch, and a commanding aristocratic silhouette",
        "pose": "one hand releasing vampire bats, cape flaring, predatory attack stance",
    },
    {
        "id": "char_sw_fire_shadow_claw",
        "family": "Shadow Claw",
        "original": "Bernadotte",
        "element": "Fire",
        "profession": "Attack",
        "description": "lean assassin fighter with claw blades on both hands, short tactical armor, scarf, sharp hair, speed-line silhouette, and aggressive martial stance",
        "pose": "low rushing slash pose with twin claws crossing forward",
    },
    {
        "id": "char_sw_wind_lollipop_warrior",
        "family": "Lollipop Warrior",
        "original": "Thomas",
        "element": "Wind",
        "profession": "Attack",
        "description": "playful candy warrior with oversized lollipop hammer, candy armor, round sweets, ribbon details, cheeky expression, and compact fighter silhouette",
        "pose": "swinging a giant lollipop hammer in a lively attack pose",
    },
    {
        "id": "char_sw_light_dual_blade",
        "family": "Dual Blade",
        "original": "Frederic",
        "element": "Light",
        "profession": "Attack",
        "description": "swift dual-blade swordsman with two curved blades, light armor, long scarf, crisp heroic silhouette, blade crests, and radiant trims",
        "pose": "crossed dual-blade ambush stance, one blade high and one blade low",
    },
]


def request_json(method, url, payload=None):
    data = None if payload is None else json.dumps(payload, ensure_ascii=False).encode("utf-8")
    request = urllib.request.Request(url, data=data, method=method)
    if data is not None:
        request.add_header("Content-Type", "application/json; charset=utf-8")
    with urllib.request.urlopen(request, timeout=30) as response:
        return json.loads(response.read().decode("utf-8"))


def download(url, destination):
    with urllib.request.urlopen(url, timeout=180) as response:
        destination.write_bytes(response.read())


def build_prompt(sprite):
    element_name, colors, motifs = ELEMENT_TEXT[sprite["element"]]
    family_note = ""
    if sprite["family"] == "Horus":
        family_note = (
            "All Horus variants must share the same family identity: falcon head and beak mask, Egyptian guardian silhouette, "
            "shoulder mantle, waist cloth, anklets, talisman plates, staff, compact readable proportions. "
        )

    return f"""
Create one complete full-body pixel-art battle standee for a mobile RPG.

Subject: Summoners War inspired {sprite['element']} {sprite['family']} ({sprite['original']}), {sprite['profession']} role.
Reference basis: preserve the original monster identity through visible family cues, not a generic name-only design. {family_note}
Core design: {sprite['description']}.
Element treatment: {element_name} palette using {colors}; local details include {motifs}. Element color is an accent, not a simple recolor.
Pose: {sprite['pose']}. Keep 3/4 front-side view, facing right/front-right, full body, unified invisible foot baseline.

Style: polished mobile RPG pixel art, high-detail pixel character sprite, 2D pixel-art battle standee, crisp readable silhouette, clean pixel clusters, hand-painted pixel shading, limited anti-aliasing, sharp transparent-ready edges.
Proportions: compact large-head battle standee, about 2.4 to 2.7 heads tall; head, face, mask, eyes, beak or expression must remain readable at small mobile battle size.
Canvas: one single character centered with generous padding, no cropping, no overlap, no text, no labels, no watermark.
Final use: this will be cut into a 256x256 transparent PNG. The visible character should fill most of the height, with the feet or hover baseline near the bottom.
Background: perfectly flat solid chroma-key background only, preferably pure #ff00ff. No shadow, no floor, no gradient, no texture, no lighting variation. Keep the subject fully separated from the background.
Avoid: realistic long-body proportions, tiny face, card illustration, black background, simple recolor, unrelated same-family variants, cropped weapons, cropped headpiece, cropped cape.
""".strip()


def build_workflow(template, sprite, seed):
    workflow = json.loads(json.dumps(template, ensure_ascii=False))
    workflow["57:27"]["inputs"]["text"] = build_prompt(sprite)
    workflow["57:13"]["inputs"]["width"] = 1024
    workflow["57:13"]["inputs"]["height"] = 1024
    workflow["57:13"]["inputs"]["batch_size"] = 1
    workflow["57:3"]["inputs"]["seed"] = seed
    workflow["9"]["inputs"]["filename_prefix"] = "battle_sprite_" + sprite["id"]
    return workflow


def generate_source(template, sprite, seed, client_id):
    workflow = build_workflow(template, sprite, seed)
    queued = request_json("POST", f"{COMFY_URL}/prompt", {"prompt": workflow, "client_id": client_id})
    prompt_id = queued["prompt_id"]
    for _ in range(360):
        time.sleep(2)
        history = request_json("GET", f"{COMFY_URL}/history/{prompt_id}")
        entry = history.get(prompt_id)
        if not entry:
            continue
        images = entry.get("outputs", {}).get("9", {}).get("images") or []
        if not images:
            continue
        image = images[0]
        query = urllib.parse.urlencode({
            "filename": image["filename"],
            "subfolder": image.get("subfolder", ""),
            "type": image.get("type", "output"),
        })
        output_path = SOURCE_DIR / f"{sprite['id']}.png"
        download(f"{COMFY_URL}/view?{query}", output_path)
        return output_path
    raise TimeoutError(sprite["id"])


def sample_border_keys(image):
    width, height = image.size
    samples = []
    step = max(1, min(width, height) // 32)
    for x in range(0, width, step):
        samples.append(image.getpixel((x, 0))[:3])
        samples.append(image.getpixel((x, height - 1))[:3])
    for y in range(0, height, step):
        samples.append(image.getpixel((0, y))[:3])
        samples.append(image.getpixel((width - 1, y))[:3])
    samples.extend([
        image.getpixel((0, 0))[:3],
        image.getpixel((width - 1, 0))[:3],
        image.getpixel((0, height - 1))[:3],
        image.getpixel((width - 1, height - 1))[:3],
        image.getpixel((width // 2, 0))[:3],
        image.getpixel((width // 2, height - 1))[:3],
        image.getpixel((0, height // 2))[:3],
        image.getpixel((width - 1, height // 2))[:3],
    ])

    keys = []
    for sample in samples:
        if all(color_distance(sample, key) > 46 for key in keys):
            keys.append(sample)
        if len(keys) >= 12:
            break
    return keys


def color_distance(left, right):
    return ((left[0] - right[0]) ** 2 + (left[1] - right[1]) ** 2 + (left[2] - right[2]) ** 2) ** 0.5


def min_key_distance(color, keys):
    return min(color_distance(color, key) for key in keys)


def remove_key_and_fit(source_path, out_path):
    image = Image.open(source_path).convert("RGBA")
    pixels = image.load()
    width, height = image.size
    keys = sample_border_keys(image)
    visited = set()
    queue = deque()
    for x in range(width):
        queue.append((x, 0))
        queue.append((x, height - 1))
    for y in range(height):
        queue.append((0, y))
        queue.append((width - 1, y))

    while queue:
        x, y = queue.popleft()
        if (x, y) in visited or x < 0 or y < 0 or x >= width or y >= height:
            continue
        r, g, b, a = pixels[x, y]
        if min_key_distance((r, g, b), keys) > 92:
            continue
        visited.add((x, y))
        pixels[x, y] = (r, g, b, 0)
        queue.append((x - 1, y))
        queue.append((x + 1, y))
        queue.append((x, y - 1))
        queue.append((x, y + 1))

    for y in range(height):
        for x in range(width):
            if (x, y) in visited:
                continue
            r, g, b, a = pixels[x, y]
            distance = min_key_distance((r, g, b), keys)
            if distance <= 78:
                pixels[x, y] = (r, g, b, 0)
            elif distance <= 126:
                alpha = int(a * min(1.0, (distance - 78) / 48))
                pixels[x, y] = (r, g, b, alpha)

    bbox = image.getbbox()
    if bbox is None:
        raise ValueError(f"{source_path} produced empty alpha")

    subject = image.crop(bbox)
    max_side = max(subject.size)
    scale = min(238 / max_side, 1.0)
    resized = subject.resize(
        (max(1, round(subject.width * scale)), max(1, round(subject.height * scale))),
        Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    x = (256 - resized.width) // 2
    y = min(256 - resized.height - 12, 256 - resized.height)
    y = max(4, y)
    canvas.alpha_composite(resized, (x, y))
    canvas.save(out_path)
    return validate_sprite(out_path)


def validate_sprite(path):
    image = Image.open(path).convert("RGBA")
    if image.size != (256, 256):
        raise ValueError(f"{path.name} invalid size {image.size}")
    if image.getpixel((0, 0))[3] != 0 or image.getpixel((255, 255))[3] != 0:
        raise ValueError(f"{path.name} corners are not transparent")
    bbox = image.getbbox()
    if bbox is None:
        raise ValueError(f"{path.name} is empty")
    width = bbox[2] - bbox[0]
    height = bbox[3] - bbox[1]
    if max(width, height) < 205:
        raise ValueError(f"{path.name} too small bbox={bbox}")
    if max(width, height) > 244:
        raise ValueError(f"{path.name} too large bbox={bbox}")
    return {"bbox": bbox, "width": width, "height": height}


def write_meta_from_template(image_path):
    meta_path = image_path.with_suffix(image_path.suffix + ".meta")
    if meta_path.exists():
        return
    template = UNITY_DIR / "char_sw_fire_ninja.png.meta"
    text = template.read_text(encoding="utf-8-sig")
    lines = []
    for line in text.splitlines():
        if line.startswith("guid: "):
            lines.append("guid: " + uuid4().hex)
        else:
            lines.append(line)
    meta_path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def build_preview(paths):
    if not paths:
        return
    tile = 256
    columns = 5
    rows = (len(paths) + columns - 1) // columns
    preview = Image.new("RGBA", (columns * tile, rows * tile), (32, 28, 38, 255))
    for index, path in enumerate(paths):
        image = Image.open(path).convert("RGBA")
        x = (index % columns) * tile
        y = (index // columns) * tile
        preview.alpha_composite(image, (x, y))
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    preview.save(PREVIEW_DIR / "missing_battle_sprites_preview.png")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", default="")
    parser.add_argument("--skip-existing", action="store_true")
    parser.add_argument("--seed-base", type=int, default=782000)
    parser.add_argument("--allow-deprecated-comfyui", action="store_true")
    args = parser.parse_args()

    if not args.allow_deprecated_comfyui:
        raise SystemExit(DEPRECATION_NOTICE)

    SOURCE_DIR.mkdir(parents=True, exist_ok=True)
    SLICE_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_DIR.mkdir(parents=True, exist_ok=True)

    allowed = {item.strip() for item in args.only.split(",") if item.strip()}
    sprites = [sprite for sprite in SPRITES if not allowed or sprite["id"] in allowed]
    template = json.loads(WORKFLOW_PATH.read_text(encoding="utf-8"))
    client_id = uuid4().hex
    results = []
    final_paths = []
    for index, sprite in enumerate(sprites):
        unity_path = UNITY_DIR / f"{sprite['id']}.png"
        slice_path = SLICE_DIR / f"{sprite['id']}.png"
        if args.skip_existing and unity_path.exists():
            stats = validate_sprite(unity_path)
            results.append({"id": sprite["id"], "status": "skipped", **stats})
            final_paths.append(unity_path)
            continue

        source_path = generate_source(template, sprite, args.seed_base + index, client_id)
        stats = remove_key_and_fit(source_path, slice_path)
        shutil.copyfile(slice_path, unity_path)
        write_meta_from_template(unity_path)
        results.append({"id": sprite["id"], "status": "generated", **stats})
        final_paths.append(unity_path)
        print(json.dumps(results[-1], ensure_ascii=False))

    build_preview(final_paths)
    print(json.dumps(results, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
