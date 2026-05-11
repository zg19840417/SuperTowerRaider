from __future__ import annotations

import argparse
import json
import mimetypes
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import unquote


ROOT = Path(__file__).resolve().parents[1]
PORTRAIT_DIR = ROOT / "Assets" / "Resources" / "CardPortrait"
OUTPUT_DIR = ROOT / "generated" / "portrait-review"
OUTPUT_FILE = OUTPUT_DIR / "selection.json"


FIXED_STYLE = (
    "1024x1122手机游戏角色卡面，人物头顶不要贴近上边缘，上方保留背景空气感。"
    "半写实二次元幻想卡牌风，high detail fantasy card illustration，精致K-pop漫画脸，"
    "真实细腻皮肤纹理，厚涂光影，电影感打光，强边缘光，高对比度，超现实幻想质感，高清手游角色立绘品质。"
    "人物视线直视镜头，脸部、眼神、肩颈、裸手裸足、武器或职业道具、元素服装是视觉中心。"
    "成年女性角色，轻色情氛围，清凉飘逸但审核友好，关键部位完整遮挡，不使用厚重板甲和锁甲。"
    "构图使用发丝、披帛、武器、手臂、场景斜线和元素粒子形成自然视觉引导，避免明显圆环、水圈、火圈和大法阵。"
    "超精细线稿，清晰轮廓，精致发丝，珠宝金属反光，湿润皮肤高光，元素色环境反射，"
    "缩略图状态下也能清楚看见人物脸、身体轮廓、职业道具和元素主题色。"
)


PORTRAITS = [
    {
        "id": "portrait_wind_defense",
        "name": "风守卫",
        "element": "风",
        "profession": "防御",
        "file": "portrait_wind_defense.png",
        "prompt": FIXED_STYLE
        + " 一名成年年轻女性风元素守卫，主色为翡翠绿、青绿、暖金与藤木棕。"
        + "她有白皙暖调肌肤，绿色眼睛，浅金绿长发缠绕细藤和小叶，神情温柔坚定、略带守护者的从容微笑。"
        + "她穿着风元素守卫礼装：叶片宝石胸衣、藤纹腰链、半透明绿色披帛、轻薄藤叶裙片，裸手裸足，手指和脚趾涂青绿色指甲油。"
        + "防御感不靠厚甲，而靠一面巨大的藤木圆盾、绿色护身结界和稳重姿态表现。"
        + "姿势为跪坐回身护卫姿态：她侧身跪坐在古树根与塔层木桥之间，一条腿折叠在身下，另一条腿向侧前方收起，裸足完整可见；左手扶着巨大藤木圆盾，盾牌占据画面一侧，右手握短矛贴近身体。"
        + "背景为超能塔根须温室，夜色森林、破碎玻璃穹顶、发光花粉、藤蔓斜线、木桥和绿色护盾光辉。她出生于第十二层根须哨站，是守护药园入口的年轻卫士，加入爬塔团寻找被塔层夺走的母树种子。",
    },
    {
        "id": "portrait_fire_attack",
        "name": "火妨战将",
        "element": "火",
        "profession": "攻击",
        "file": "portrait_fire_attack.png",
        "prompt": FIXED_STYLE
        + " 一名成年年轻女性火元素攻击者，主色为红、橙、金与黑曜石暗色。"
        + "她有健康白皙肌肤，红宝石色眼睛，红金渐变长发像火焰般飞扬，神情张扬自信，嘴角带挑衅笑意。"
        + "她穿着火元素舞战礼装：红金宝石胸衣、细金链腰饰、火焰纹短披帛、轻薄燃焰裙片，裸手裸足，指甲和脚趾涂亮红色指甲油，整体清凉飘逸、性感但审核友好。"
        + "姿势为低身蹲伏回旋挥枪：她蹲伏在熔岩斗技场边缘，一条腿屈起支撑身体，另一条腿向侧后方折叠收进画面，裸足踩在发光岩面；双手握一柄巨大的红金火焰长枪，长枪从画面下方斜向上方形成强烈对角线。"
        + "背景为超能塔灰烬斗技场，黑色岩壁、斜向火舌、火星、熔岩反光、破碎旗帜和远处火光。她曾负责点燃试炼圣火，加入爬塔团夺回被失控守卫抢走的焰核。",
    },
    {
        "id": "portrait_water_attack",
        "name": "水斗士",
        "element": "水",
        "profession": "攻击",
        "file": "portrait_water_attack.png",
        "prompt": FIXED_STYLE
        + " 一名成年年轻女性水元素斗士，主色为青蓝、湖蓝、银白与深海蓝。"
        + "她有冷白珍珠肌肤，海蓝色眼睛，浅蓝波浪长发顺着夜风飘动，海蓝色唇彩，冷艳从容、轻微诱惑微笑。"
        + "她穿着水元素舞刃礼装：青蓝鱼鳞宝石胸衣、银色水晶细框架、高腰水晶腰链、珍珠银链和半透明水纱裙片，裸手裸足，手指和脚趾涂海蓝色指甲油。"
        + "姿势为折叠式侧身蜷坐在午夜沉船甲板边缘：上半身侧转看向镜头，一条腿屈膝向身体内侧收起，另一条腿沿画面下方斜向弯曲，双脚完整可见；左手扶湿润木栏，右手握大型海蓝水晶长剑，剑身从画面左下斜向右上穿过身体前方但不遮挡脸。"
        + "背景为镜潮沉船区，满月、破碎船帆、桅杆、湿润甲板、深蓝海面、远处沉船剪影、飞散水珠和蓝色微光。她是守护潮汐封印的海月刃舞者，加入爬塔团寻找让潮汐恢复方向的塔钥。",
    },
    {
        "id": "portrait_wind_attack",
        "name": "风斗士",
        "element": "风",
        "profession": "攻击",
        "file": "portrait_wind_attack.png",
        "prompt": FIXED_STYLE
        + " 一名成年年轻女性风元素斗士，主色为森林绿、金绿、藤木棕与少量花瓣粉。"
        + "她有白皙暖光肌肤，绿色眼睛，浅金绿长发扎成凌乱高马尾，发间有细藤和小花，神情明快狡黠、带胜券在握的笑。"
        + "她穿着风元素猎手礼装：叶片宝石胸衣、藤蔓腰链、短披帛、轻薄叶片裙片，裸手裸足，指甲和脚趾涂青绿色指甲油。"
        + "姿势为趴伏式低身拉弓：她半趴半跪在巨藤与木桥上，身体向镜头前倾，一条腿屈起收在身侧，另一条腿向后折叠，裸足完整可见；左手撑住藤蔓，右手拉开巨大的藤木战弓，战弓从画面下方弯向上方，发光种子箭贴近镜头但不遮挡脸。"
        + "背景为高空藤桥、古树冠层、叶片缝隙光、发光蘑菇、花粉、藤蔓斜线和风元素符文。她是追踪失控藤兽的年轻猎手，加入爬塔团寻找被污染的森林心脏。",
    },
    {
        "id": "portrait_water_support",
        "name": "水祭司",
        "element": "水",
        "profession": "辅助",
        "file": "portrait_water_support.png",
        "prompt": FIXED_STYLE
        + " 一名成年年轻女性水元素祭司，主色为清澈水蓝、青色、银白与珍珠光。"
        + "她有白皙柔亮肌肤，蓝绿色眼睛，浅蓝长发如水波垂落，发间有珍珠和小贝壳饰品，神情温柔安静、带治愈感的微笑。"
        + "她穿着水元素祭司礼装：蓝白宝石胸衣、珍珠银链、半透明水纱披帛、轻薄水莲裙片，裸手裸足，手指和脚趾涂浅蓝色指甲油。"
        + "姿势为侧卧回眸的治愈施法姿态：她侧卧在漂浮透明水莲和浅水石阶上，一条腿屈起，一条腿向后折叠收进画面，裸足完整可见；一手撑着身体看向镜头，另一手托起大型水晶法杖，法杖从画面下方斜向上方延伸，杖头盛着发光水滴和小型潮汐符文。"
        + "背景为净泉圣殿，浅水倒影、漂浮水莲、发光水母、银白月光、柔和治疗光点和破碎水晶窗。她曾用净泉治疗迷失的小人，加入爬塔团净化被污染的塔泉。",
    },
]


def html_escape(text: str) -> str:
    return (
        text.replace("&", "&amp;")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
        .replace('"', "&quot;")
    )


def render_page() -> bytes:
    cards = []
    for item in PORTRAITS:
        cards.append(
            f"""
            <article class="card" data-id="{item['id']}">
              <label class="pick">
                <input type="checkbox" name="bad" value="{item['id']}">
                <span>需要重生成</span>
              </label>
              <img src="/portraits/{item['file']}" alt="{html_escape(item['name'])}">
              <div class="meta">
                <h2>{html_escape(item['name'])}</h2>
                <p><b>元素</b>{html_escape(item['element'])}<b>职业</b>{html_escape(item['profession'])}</p>
              </div>
              <details>
                <summary>查看提示词</summary>
                <pre>{html_escape(item['prompt'])}</pre>
              </details>
            </article>
            """
        )
    body = "\n".join(cards)
    page = f"""<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>卡面立绘审核</title>
  <style>
    :root {{ color-scheme: dark; --bg:#10130f; --panel:#1b2018; --line:#39412f; --text:#f5f3e8; --muted:#b9b49e; --accent:#7ce16d; }}
    * {{ box-sizing: border-box; }}
    body {{ margin:0; font-family: "Microsoft YaHei", system-ui, sans-serif; background: var(--bg); color: var(--text); }}
    header {{ position: sticky; top: 0; z-index: 2; padding: 14px 18px; background: rgba(16,19,15,.94); border-bottom: 1px solid var(--line); display:flex; gap:16px; align-items:center; justify-content:space-between; }}
    h1 {{ margin:0; font-size:20px; }}
    .hint {{ color: var(--muted); font-size:13px; margin-top:4px; }}
    button {{ border:0; border-radius:8px; padding:10px 16px; background:var(--accent); color:#071006; font-weight:700; cursor:pointer; }}
    main {{ padding:18px; display:grid; grid-template-columns: repeat(auto-fill, minmax(270px, 1fr)); gap:18px; }}
    .card {{ background:var(--panel); border:1px solid var(--line); border-radius:10px; overflow:hidden; position:relative; }}
    .pick {{ display:flex; align-items:center; gap:8px; padding:10px 12px; background:#202719; border-bottom:1px solid var(--line); cursor:pointer; font-weight:700; }}
    .pick input {{ width:18px; height:18px; }}
    img {{ display:block; width:100%; aspect-ratio:1024/1122; object-fit:cover; background:#090b08; }}
    .meta {{ padding:12px; }}
    h2 {{ margin:0 0 8px; font-size:18px; }}
    .meta p {{ margin:0; color:var(--muted); display:flex; gap:8px 14px; flex-wrap:wrap; }}
    .meta b {{ color:var(--text); margin-right:4px; }}
    details {{ border-top:1px solid var(--line); padding:10px 12px 12px; }}
    summary {{ cursor:pointer; color:var(--accent); font-weight:700; }}
    pre {{ white-space:pre-wrap; overflow:auto; max-height:260px; color:#e7e2cf; background:#11150f; padding:10px; border-radius:8px; line-height:1.55; }}
    .selected {{ outline: 3px solid var(--accent); }}
    #status {{ color:var(--muted); font-size:13px; min-width:180px; text-align:right; }}
  </style>
</head>
<body>
  <header>
    <div>
      <h1>卡面立绘审核</h1>
      <div class="hint">勾选不合适的图，点提交后会写入项目里的审核结果。</div>
    </div>
    <div>
      <button id="submit">提交选择</button>
      <div id="status">未提交</div>
    </div>
  </header>
  <main>{body}</main>
  <script>
    const cards = [...document.querySelectorAll('.card')];
    function sync() {{
      cards.forEach(card => card.classList.toggle('selected', card.querySelector('input').checked));
    }}
    document.addEventListener('change', sync);
    document.getElementById('submit').addEventListener('click', async () => {{
      const selected = [...document.querySelectorAll('input[name=bad]:checked')].map(x => x.value);
      const payload = {{ selected, submittedAt: new Date().toISOString() }};
      const res = await fetch('/submit', {{ method:'POST', headers:{{'Content-Type':'application/json'}}, body: JSON.stringify(payload) }});
      document.getElementById('status').textContent = res.ok ? `已提交：${{selected.length}} 张` : '提交失败';
    }});
  </script>
</body>
</html>"""
    return page.encode("utf-8")


class Handler(BaseHTTPRequestHandler):
    def do_GET(self) -> None:
        path = unquote(self.path.split("?", 1)[0])
        if path in {"/", "/index.html"}:
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.end_headers()
            self.wfile.write(render_page())
            return
        if path.startswith("/portraits/"):
            name = Path(path[len("/portraits/") :]).name
            file_path = PORTRAIT_DIR / name
            if file_path.exists() and file_path.is_file():
                self.send_response(200)
                self.send_header("Content-Type", mimetypes.guess_type(file_path.name)[0] or "application/octet-stream")
                self.end_headers()
                self.wfile.write(file_path.read_bytes())
                return
        self.send_error(404)

    def do_POST(self) -> None:
        if self.path != "/submit":
            self.send_error(404)
            return
        length = int(self.headers.get("Content-Length", "0"))
        raw = self.rfile.read(length)
        payload = json.loads(raw.decode("utf-8"))
        valid = {item["id"] for item in PORTRAITS}
        selected = [item for item in payload.get("selected", []) if item in valid]
        result = {
            "selected": selected,
            "submittedAt": payload.get("submittedAt"),
            "items": [item for item in PORTRAITS if item["id"] in selected],
        }
        OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
        OUTPUT_FILE.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.end_headers()
        self.wfile.write(json.dumps({"ok": True, "count": len(selected)}, ensure_ascii=False).encode("utf-8"))

    def log_message(self, format: str, *args) -> None:
        return


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8765)
    args = parser.parse_args()
    server = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    print(f"http://127.0.0.1:{args.port}")
    server.serve_forever()


if __name__ == "__main__":
    main()
