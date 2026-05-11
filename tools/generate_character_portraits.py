import argparse
import json
import shutil
import struct
import time
import urllib.parse
import urllib.request
from pathlib import Path
from uuid import uuid4


ROOT = Path(__file__).resolve().parents[1]
WORKFLOW_PATH = ROOT / "ZIT-0429.json"
DATA_PATH = ROOT / "generated" / "game-data" / "mvp" / "character_model.json"
OUTPUT_DIR = ROOT / "generated" / "character-portraits"
UNITY_DIR = ROOT / "Assets" / "Resources" / "CardPortrait"
COMFY_URL = "http://127.0.0.1:8188"
TARGET_SIZE = (1024, 1312)


ELEMENT_STYLE = {
    "Water": ("水", "青蓝、湖蓝、银白", "水晶、潮汐、湿润反光、漂浮水珠"),
    "Fire": ("火", "红、橙、金", "火星、熔光、热浪、燃烧裂纹"),
    "Wind": ("风", "绿、青绿、暖金", "藤蔓、叶片、花粉、树影斜光"),
    "Light": ("光", "白、金、淡蓝", "光束、羽片、镜面反光、金色尘埃"),
    "Dark": ("暗", "黑紫、深蓝、冷银、玫红微光", "影雾、冷色边缘光、破碎晶体、暗紫粒子"),
}

PROFESSION_STYLE = {
    "Defense": ("守护者", "盾牌、结界、护符和稳固站姿", "沉着坚定，正面看向镜头"),
    "Attack": ("突击者", "长刀、弓刃、法刃或锐利武器", "自信锐利，带有准备出击的张力"),
    "Support": ("支援者", "法器、铃杖、书卷、治疗光点和引导手势", "温和专注，像正在守护队友"),
}

SPECIAL_STYLE = {}

def png_size(path):
    with path.open("rb") as file:
        header = file.read(24)
    if len(header) < 24 or header[:8] != b"\x89PNG\r\n\x1a\n":
        return None
    return struct.unpack(">II", header[16:24])


def request_json(method, url, payload=None):
    data = None if payload is None else json.dumps(payload, ensure_ascii=False).encode("utf-8")
    request = urllib.request.Request(url, data=data, method=method)
    if data is not None:
        request.add_header("Content-Type", "application/json; charset=utf-8")
    with urllib.request.urlopen(request, timeout=30) as response:
        return json.loads(response.read().decode("utf-8"))


def download(url, destination):
    with urllib.request.urlopen(url, timeout=120) as response:
        destination.write_bytes(response.read())


def load_formal_characters():
    rows = json.loads(DATA_PATH.read_text(encoding="utf-8"))
    return [row for row in rows if not row.get("IsMonster")]


def build_prompt(character):
    element = character["Element"]
    profession = character["Profession"]
    char_id = character["Id"]
    element_name, colors, motifs = ELEMENT_STYLE[element]
    role_name, role_props, role_mood = PROFESSION_STYLE[profession]
    special_name, special_props = SPECIAL_STYLE.get(char_id, (role_name, role_props))
    return (
        f"竖版幻想人物插画，{element_name}元素{special_name}，半写实二次元美术风格，精致线条，清爽高对比上色，电影感打光。"
        f"整体主题色使用{colors}，画面材质围绕{motifs}展开，人物占据画面主要面积，上方保留塔内背景空气感。"
        f"人物为自然成人比例，头顶到大腿中段入镜，脸部、上半身、手臂、武器或职业道具清晰，视线正看镜头。"
        f"脸型精致，眼神{role_mood}，发丝分束清楚，皮肤有柔和体积感和元素色环境反光。"
        f"服装是由{element_name}元素材质凝结成的幻想轻甲和礼装，包含{special_props}，金属、宝石、丝绸和半透明披帛层次丰富。"
        f"姿态带有职业辨识度，{role_name}的核心动作明确，手势和道具把视线引向脸部与上半身。"
        f"背景为超能塔内部对应元素区域，石柱、阶梯、窗光和元素粒子形成纵深，背景虚实分明，服务人物主体。"
        f"构图稳定，轮廓清楚，缩略图状态也能识别人脸、职业道具、元素主题色和上半身姿态。"
    )


def build_workflow(template, character, seed):
    workflow = json.loads(json.dumps(template, ensure_ascii=False))
    workflow["57:28"]["inputs"]["unet_name"] = "z_image\\ZIT-鍔ㄦ极projectAnime_v10FP16.safetensors"
    workflow["57:27"]["inputs"]["text"] = build_prompt(character)
    workflow["57:13"]["inputs"]["width"] = TARGET_SIZE[0]
    workflow["57:13"]["inputs"]["height"] = TARGET_SIZE[1]
    workflow["57:3"]["inputs"]["seed"] = seed
    workflow["9"]["inputs"]["filename_prefix"] = character["SpriteId"]
    return workflow


def generate_one(template, character, seed, client_id):
    workflow = build_workflow(template, character, seed)
    queued = request_json("POST", f"{COMFY_URL}/prompt", {"prompt": workflow, "client_id": client_id})
    prompt_id = queued["prompt_id"]
    for _ in range(300):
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
        output_path = OUTPUT_DIR / f"{character['SpriteId']}.png"
        download(f"{COMFY_URL}/view?{query}", output_path)
        if png_size(output_path) != TARGET_SIZE:
            raise ValueError(f"{character['SpriteId']} generated invalid size: {png_size(output_path)}")
        unity_path = UNITY_DIR / f"{character['SpriteId']}.png"
        shutil.copyfile(output_path, unity_path)
        return output_path
    raise TimeoutError(character["SpriteId"])


def delete_unreferenced_invalid(referenced):
    deleted = []
    for path in UNITY_DIR.glob("portrait_*.png"):
        sprite_id = path.stem
        if sprite_id in referenced or sprite_id.startswith("portrait_monster_"):
            continue
        if png_size(path) == TARGET_SIZE:
            continue
        meta_path = path.with_suffix(path.suffix + ".meta")
        path.unlink()
        if meta_path.exists():
            meta_path.unlink()
        deleted.append(path.name)
    return deleted


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", default="", help="Comma separated SpriteId list.")
    parser.add_argument("--skip-valid", action="store_true")
    parser.add_argument("--delete-unreferenced-invalid", action="store_true")
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_DIR.mkdir(parents=True, exist_ok=True)
    characters = load_formal_characters()
    if args.only:
        allowed = {item.strip() for item in args.only.split(",") if item.strip()}
        characters = [item for item in characters if item["SpriteId"] in allowed]

    referenced = {item["SpriteId"] for item in load_formal_characters()}
    template = json.loads(WORKFLOW_PATH.read_text(encoding="utf-8"))
    client_id = uuid4().hex
    generated = []
    skipped = []
    for index, character in enumerate(characters):
        unity_path = UNITY_DIR / f"{character['SpriteId']}.png"
        current_size = png_size(unity_path) if unity_path.exists() else None
        if args.skip_valid and current_size == TARGET_SIZE:
            skipped.append(character["SpriteId"])
            print(f"skip valid: {character['SpriteId']}")
            continue
        if args.dry_run:
            print(f"would generate: {character['SpriteId']} current={current_size}")
            continue
        generate_one(template, character, 612000 + index, client_id)
        generated.append(character["SpriteId"])
        print(f"generated: {character['SpriteId']}")

    deleted = []
    if args.delete_unreferenced_invalid and not args.dry_run:
        deleted = delete_unreferenced_invalid(referenced)
        for name in deleted:
            print(f"deleted: {name}")

    print(json.dumps({"generated": generated, "skipped": skipped, "deleted": deleted}, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()

