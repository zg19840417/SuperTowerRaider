import argparse
import json
import shutil
import time
import urllib.parse
import urllib.request
from pathlib import Path
from uuid import uuid4


ROOT = Path(__file__).resolve().parents[1]
WORKFLOW_PATH = ROOT / "ZIT-0429.json"
OUTPUT_DIR = ROOT / "generated" / "monster-portraits"
UNITY_DIR = ROOT / "Assets" / "Resources" / "CardPortrait"
PROMPT_DOC = ROOT / "docs" / "美术资源" / "怪物立绘提示词.md"
COMFY_URL = "http://127.0.0.1:8188"

ELEMENT_STYLE = {
    "water": ("水", "青蓝、湖蓝、银白", "潮雾、水珠、湿润反光、湖蓝波纹、银白冷光"),
    "fire": ("火", "红、橙、金", "火星、余烬、熔光、红橙裂纹、金色边缘光"),
    "wind": ("风", "绿、青绿、暖金", "藤蔓、苔藓、叶片缝隙光、青绿孢子、暖金光斑"),
    "light": ("光", "白、金、淡蓝", "光束、羽毛、镜面反光、金色尘埃、淡蓝辉光"),
    "dark": ("暗", "黑紫、深蓝、冷银、玫红微光", "影雾、冷银裂纹、深蓝反光、黑紫粒子、玫红微光"),
}

MONSTERS = [
    ("water", "defense", "tide_turtle", "潮壳龟", "巨大水龟怪物，厚重背壳像天然塔盾，短粗四肢压住水面，古老龟首从壳下探出", "壳面覆盖珊瑚纹、贝片、水晶棱片和泡沫光点，边缘长出尖刺，眼睛眯成锐利三角，嘴角下沉，露出咬紧的牙，带着藐视和警告感", "正面低伏守住入口，前爪向两侧撑开并扣住石砖，身体像准备撞击的盾墙，头部与核心识别点集中在画面中下部", "被水淹没的塔内长廊，远处塔楼剪影虚化，石砖反射冷光，阶梯两侧涌起浪花"),
    ("water", "defense", "anchor_crab", "沉锚蟹将", "巨蟹怪物拖着沉重铁锚，宽阔甲壳像移动堡垒，粗壮蟹钳包着湿润硬甲", "甲壳嵌着贝片和水晶纹，铁锚缠绕水草，眼柄低压，蟹钳张开，表情暴躁凶狠，像正在威胁靠近者", "横向压低身体守在队伍前方，一只蟹钳举起铁锚，一只蟹钳护住身体，姿态沉重又有压迫力", "潮湿塔底码头，石柱泡在浅水里，远处绳索和木桩虚化，水面反射冷色光"),
    ("water", "attack", "rift_shark", "裂鳍鲨", "陆行鲨鱼怪物，流线身体带强壮前鳍，锋利背鳍切开水雾，肌肉像海潮般紧绷", "嘴部张开露出多层尖牙，眼神暴怒，鼻翼皱起，鳃缝闪着冷光，身侧有撕裂状鳍纹", "身体从水面跃出，前鳍像利刃向前劈下，姿态凶猛、急速、带着扑食瞬间的残影", "塔内水渠和破碎石桥，斜向浪花包围身体，远处墙面被潮气模糊"),
    ("water", "attack", "blueback_wolffish", "蓝脊狼鱼", "半狼半鱼的突袭怪物，背部有锋利鱼鳍，狼形头部连接修长鱼鳞身体，四肢适合湿地奔跑", "眼神狡黠藐视，嘴角带嘲笑，尖牙露出，脊背鳞片发出冷光，前爪像湿润弯刃", "贴着水面侧身疾冲，前爪向镜头方向伸出，尾鳍带出弯曲水线，姿态轻快危险", "积水塔廊和倒塌拱门，水珠漂浮，地面映出主体剪影"),
    ("water", "support", "foam_jellyfish", "泡沫水母", "漂浮水母怪物，伞体柔软透明，触须像细长丝带，身体内部有温柔光核", "圆圆眼睛带无辜神情，嘴角微微上扬，触须末端挂着泡泡，表情开心又有点心虚", "轻轻悬浮在中下部，触须向四周展开，释放一串愈合泡沫，姿态温柔、轻盈、治愈", "安静水室和石壁泉眼，泡沫上升，背景虚化成冷色水光"),
    ("water", "support", "coral_conch", "珊瑚祭螺", "大型海螺怪物背着珊瑚号角，身体圆润，软足稳稳贴住湿润石台", "螺壳纹路像祭器，珊瑚枝向外展开，眼神忧郁温和，嘴部像正在吹响号角，带着守护同伴的专注", "身体微微后仰，号角朝侧上方发声，泡沫和水波环绕队友方向，姿态庄重而安定", "水下神殿般的塔室，石阶、珊瑚、冷光水流构成深远层次"),
    ("fire", "defense", "magma_rhino", "熔壳犀", "熔岩犀牛怪物，身体厚重，肩背高耸，头角巨大，四足踩碎焦黑石板", "硬壳布满熔岩裂纹，鼻角发出炽热高光，眼睛低垂暴怒，嘴部喷出热气，表情粗暴凶悍", "低头蓄力正面冲撞，前蹄刨地，肩背压低，角尖对准镜头，姿态像即将撞塌通道", "燃烧塔廊和碎裂地面，火星飞散，熔光沿石缝蔓延"),
    ("fire", "defense", "ash_beetle", "灰烬甲虫王", "巨型甲虫怪物，圆厚甲壳像烧红的盾牌，六足稳固抓住焦土", "甲壳边缘有火山岩质感，纹路里透出熔光，复眼带藐视感，口器紧闭，表情冷酷顽固", "身体横在入口前，前足抬起砸向地面，背壳打开一线热光，姿态沉稳且压迫", "塔内炉室，黑铁梁柱、熔炉光和余烬烟尘形成高温氛围"),
    ("fire", "attack", "firetail_fox", "火尾狐", "燃尾狐兽身形修长，四肢轻快，尾巴像卷起的火焰长绸", "狐眼狭长带嘲笑，嘴角上扬，尖牙微露，耳尖和尾尖燃着金色火光，表情狡黠张狂", "身体侧身跃起，前爪向下抓击，尾巴形成弧线动势，姿态轻盈、快速、带戏弄感", "火光照亮的塔内屋脊和断墙，余烬颗粒围绕跳跃轨迹"),
    ("fire", "attack", "ember_werewolf", "赤鬃狼人", "火红狼人怪物半跪在焦黑石地上，肩背强壮，四肢修长有爆发力，鬃毛向后燃起", "赤金眼睛斜挑，眉骨压低，鼻梁皱起，嘴角扬起冷笑，露出尖牙，双爪像燃烧弯刃", "身体前倾，左爪撑地，右爪向侧前方张开，脊背和鬃毛形成冲刺斜线，姿态暴怒且藐视", "熔岩照亮的塔内廊道，地面裂缝流出金色熔光，火星和余烬飞散"),
    ("fire", "support", "charcoal_raven", "炭羽鸦", "火羽乌鸦怪物站在烧焦石柱上，羽毛像炭黑薄片，翅缘燃着细小火线", "眼睛明亮机警，鸟喙微张像正在尖叫鼓舞，表情兴奋开心，羽冠带金色高光", "一只翅膀高举，一只翅膀向下压出热风，身体前探，像正在给同伴发出疾行号令", "高温塔窗和红橙烟雾，远处炉火映亮黑色石柱"),
    ("fire", "support", "furnace_lizard", "炉心蜥巫", "蜥蜴巫怪盘踞在熔炉石台上，身体细长，背脊长着火晶小刺，尾巴绕成环形", "眼神狡猾心虚，嘴角带小小坏笑，喉囊发出金色火印，前爪托着燃烧符石", "身体半坐半伏，前爪把火印推向同伴方向，尾巴稳定身体，姿态像正在偷偷强化队伍", "炉心大厅，红橙火光、金色符痕和热浪让背景层次柔化"),
    ("wind", "defense", "bark_bear", "树甲熊", "树皮巨熊怪物站在苔藓石阶上，身体宽厚，肩背覆盖木甲和藤蔓", "脸部像老树根与熊脸融合，眉形压低，眼神暴怒，嘴巴张开露出木质獠牙，表情凶狠护巢", "双掌撑地向前压迫，背部藤甲鼓起，身体像一面厚墙，姿态沉重、守护、准备扑咬", "塔内森林大厅，青绿藤蔓缠绕石柱，暖金光斑落在苔藓地面"),
    ("wind", "defense", "ancient_root_stag", "古根鹿卫", "鹿形怪物体态高大，鹿角像古树根向上分叉，胸颈覆盖藤甲和叶片", "眼神沉静带藐视，眉形锋利，鼻息化作青绿光雾，鹿角间缠着暖金护阵光点", "前蹄踏在石阶上，身体侧前方站立，鹿角护住身后空间，姿态高贵、坚固、压迫", "塔内温室长廊，树根穿过石壁，叶片缝隙光洒落"),
    ("wind", "attack", "thorn_panther", "刺藤豹", "藤刺猎豹怪物身形低长，肌肉纤细有弹性，背上长着青绿刺藤", "眼神凶狠专注，嘴角露出尖牙，耳朵后压，身侧叶片像刀锋，表情像锁定猎物", "贴地潜行后猛然跃起，前爪伸长，藤刺沿身体形成速度线，姿态敏捷、危险、撕裂感强", "长满藤蔓的塔内回廊，暖金光从破窗斜射进来"),
    ("wind", "attack", "poison_mantis", "花毒螳螂", "巨型螳螂怪物身形修长，双镰宽大，身体覆盖花瓣状甲片和叶脉纹", "复眼冷酷，口器微张，像在嘲笑猎物，镰刀边缘带青绿毒粉和暖金花粉", "上身抬起，双镰一前一后展开，身体形成锐利剪影，姿态优雅、凶狠、充满切割感", "藤蔓温室和巨大花影，毒粉漂浮，背景有层层绿叶虚化"),
    ("wind", "support", "moss_mushroom", "苔灯菇", "发光蘑菇怪物身体圆润，短小根须像脚，伞盖宽大柔软，躯干像浅色木质菌柄", "圆眼睛泛着温暖绿光，眉形柔软，嘴角微微上扬，脸颊有暖金光晕，表情无辜开心又有点心虚", "微微侧身摇晃，一只小手抬起撒出孢子，另一只小手贴近身体，姿态害羞、可爱、治愈", "藤蔓覆盖的塔内温室，青绿枝叶、暖金阳光斑、绿色孢子云围绕主体"),
    ("wind", "support", "vinebell_goat", "藤铃羊灵", "羊灵怪物小巧温顺，弯角缠满藤铃，身体覆盖柔软青绿绒毛和叶片披肩", "眼神忧郁无辜，嘴角轻轻抿起，像有点害怕又努力镇定，藤铃发出暖金微光", "前蹄并拢站在苔藓台阶上，头微微侧偏，藤铃向外散出驱散光点，姿态胆怯但可靠", "塔内花园回廊，叶片、藤蔓和暖金光束形成安静氛围"),
    ("light", "defense", "mirror_crane", "镜羽鹤", "光羽鹤怪物身形修长，双翼宽大，羽片像白金镜面，长腿站在明亮石台上", "眼神高傲藐视，细长喙微微下压，翅羽边缘泛淡蓝辉光，胸前有金色光纹", "双翼向前合拢成盾形，身体挺直，头部俯视镜头，姿态优雅、冷静、不可侵犯", "光照塔厅，白色石柱、金色尘埃和淡蓝光束交错"),
    ("light", "defense", "whitehorn_bull", "白角圣牛", "白角巨牛怪物体型厚重，肩背宽阔，巨大双角凝出光壁", "眼神坚毅带怒意，鼻息化作白金光雾，角面有淡蓝纹路，表情庄严凶悍", "前蹄重踏地面，双角向前顶起光壁，身体守住中线，姿态强硬、守护、压迫", "圣堂般塔室，金色光束落在白石地面，淡蓝辉光勾勒轮廓"),
    ("light", "attack", "sunspot_lion", "日斑狮", "金纹狮兽体格强壮，鬃毛像白金火焰，四肢肌肉清晰", "眼神暴怒，牙齿外露，眉骨锋利，身上日斑纹发出金色强光，表情威严凶猛", "从高处跃下，前爪张开，鬃毛和尾巴形成放射状动势，姿态像审判般扑击", "明亮塔顶大厅，白色石梁、金色尘埃、淡蓝天空光构成强烈纵深"),
    ("light", "attack", "light_harpy", "祈光鹰身人", "鹰身人怪物上身拟人，下身与双翼保留猛禽特征，羽毛以白、金、淡蓝交错", "眼神锐利嘲笑，嘴角上扬，手中凝出光枪，羽冠有金色辉光，表情自信张狂", "身体悬停在半空，光枪向下投掷，双翼展开形成斜向动势，姿态轻盈且攻击性强", "高窗塔厅和淡蓝天光，羽毛与金色尘埃在背景中飘散"),
    ("light", "support", "glow_butterflies", "萤辉蝶群", "发光蝶群凝成一个温柔怪物轮廓，许多白金蝴蝶围绕淡蓝光核飞舞", "光核像小小脸庞，眼神开心温柔，蝶翼上有金色纹路，整体表情像纯真微笑", "蝶群旋转成拥抱姿态，向四周撒下光尘，主体轻盈地停在画面中下部，姿态治愈明亮", "白石花厅，金色尘埃和淡蓝光束穿过窗棂，背景安静透明"),
    ("light", "support", "bellwing_deer", "钟翼鹿灵", "鹿灵怪物身形纤细，背后有钟形光翼，鹿角挂着白金小铃", "眼神忧郁温柔，嘴角含着安抚微笑，角铃散出淡蓝声波，表情慈悲又坚定", "低头向前踏出一步，钟翼半展开，光尘向队友方向流动，姿态安静、净化、守护", "塔内钟楼花窗，白金光线、淡蓝影子和金色尘埃形成神圣气氛"),
    ("dark", "defense", "blackscale_pangolin", "黑壳穿山兽", "暗壳穿山兽蜷伏在深蓝石地上，背部鳞片厚重，身体像黑紫盾球", "冷银鳞边反光，眼神阴沉藐视，嘴角紧闭，爪子藏在身下，表情像忍耐着怒意", "身体半蜷半展，背壳朝外，头部从鳞甲缝隙里盯向镜头，姿态防守、反击、沉默压迫", "暗色塔洞，深蓝雾气、冷银裂纹和玫红微光点缀石壁"),
    ("dark", "defense", "inkrock_lizard", "墨岩蜥王", "巨蜥怪物趴在黑紫岩台上，鳞甲像墨色晶石，背脊有冷银尖刺", "眼神暴怒低沉，嘴角露出獠牙，玫红微光从鳞缝透出，表情厚重凶狠", "四肢抓紧岩台，尾巴环绕身体，头部向前压低，像准备用暗晶鳞甲硬接攻击", "深蓝地下塔室，冷银裂纹贯穿地面，黑紫影雾包围主体"),
    ("dark", "attack", "shadowclaw_cat", "影爪猫妖", "暗影猫兽身形修长，黑紫皮毛贴着身体，尾巴像深蓝影带", "眼神狡猾嘲笑，瞳孔细长，嘴角露出尖牙，爪尖有冷银反光，表情心虚又危险", "身体贴地侧向潜行，一只前爪探出，尾巴划出弧形残影，姿态隐秘、快速、偷袭感强", "阴影塔廊，深蓝反光、黑紫粒子和玫红微光在石缝间闪烁"),
    ("dark", "attack", "eclipse_werewolf", "月蚀狼人", "月蚀狼人怪物高瘦强壮，黑紫鬃毛垂落，四肢带冷银爪刃", "眼神暴怒又带嘲笑，眉骨锋利，嘴角露出吸血尖牙，胸口有玫红月蚀纹", "半蹲蓄力，双爪交错在身前，身体像要从阴影中弹出，姿态凶狠、压迫、猎杀感强", "暗月塔厅，深蓝月光、冷银碎石和黑紫影雾形成强烈反差"),
    ("dark", "support", "whisper_bats", "低语蝠群", "蝙蝠群凝成暗色怪物轮廓，许多小蝠翼围绕深蓝声波飞行", "中心有一张小小黑紫脸庞，眼神忧郁又心虚，嘴角像在低声念咒，玫红微光点亮瞳孔", "蝠群向外扩散成漩涡，声波流向敌人方向，主体停在画面中下部，姿态阴柔、诅咒、扰乱", "深蓝塔顶钟室，冷银钟链和黑紫雾气包围空间"),
    ("dark", "support", "ghostlamp_spider", "幽灯蛛母", "蛛母怪物腹部像幽灯，八条长腿纤细，身体覆盖黑紫绒毛和冷银甲片", "多只眼睛泛玫红微光，表情冷静嘲笑，口器微张，像正在编织陷阱", "身体倒悬在蛛丝下，前足轻轻拨动丝线，幽灯腹部照亮下方，姿态诡秘、控制、治疗同伴", "暗色塔室，深蓝蛛网、冷银丝线和黑紫影雾形成层层纵深"),
]


def build_prompt(monster):
    element, _, _, name, body, feature, pose, background = monster
    element_name, colors, motifs = ELEMENT_STYLE[element]
    return (
        f"身体描述：{body}。整体色彩严格使用{element_name}元素主题色：{colors}。半写实二次元幻想插画风，韩国漫画风，精致线条，清爽高对比上色，情绪表现明确。\n\n"
        f"特征描述：{feature}。材质细节围绕{motifs}展开，主体轮廓清楚，缩小观看时也能识别{name}的核心形象。\n\n"
        f"姿态描述：{pose}。面部表情、眼神、嘴角、眉形和肢体动作都服务当前情绪，主体位于画面中下部，上方约四分之一画面承接空间和气氛。\n\n"
        f"背景描述：{background}。背景虚实分明，使用{colors}组织光影和环境色，线条与光束把视线引向怪物脸部、核心特征和动作中心。"
    )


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


def write_meta(image_path):
    meta_path = image_path.with_suffix(image_path.suffix + ".meta")
    if meta_path.exists():
        return
    guid = uuid4().hex
    meta_path.write_text(
        "\n".join([
            "fileFormatVersion: 2",
            f"guid: {guid}",
            "TextureImporter:",
            "  internalIDToNameTable: []",
            "  externalObjects: {}",
            "  serializedVersion: 12",
            "  mipmaps:",
            "    mipMapMode: 0",
            "    enableMipMap: 0",
            "    sRGBTexture: 1",
            "    linearTexture: 0",
            "    fadeOut: 0",
            "    borderMipMap: 0",
            "    mipMapsPreserveCoverage: 0",
            "    alphaTestReferenceValue: 0.5",
            "    mipMapFadeDistanceStart: 1",
            "    mipMapFadeDistanceEnd: 3",
            "  bumpmap:",
            "    convertToNormalMap: 0",
            "    externalNormalMap: 0",
            "    heightScale: 0.25",
            "    normalMapFilter: 0",
            "  isReadable: 0",
            "  streamingMipmaps: 0",
            "  textureType: 8",
            "  textureShape: 1",
            "  singleChannelComponent: 0",
            "  flipbookRows: 1",
            "  flipbookColumns: 1",
            "  maxTextureSizeSet: 0",
            "  compressionQualitySet: 0",
            "  textureFormatSet: 0",
            "  ignorePngGamma: 0",
            "  applyGammaDecoding: 0",
            "  cookieLightType: 0",
            "  platformSettings: []",
            "  spriteMode: 1",
            "  spritePixelsToUnits: 100",
            "  spriteMeshType: 1",
            "  alignment: 0",
            "  spritePivot: {x: 0.5, y: 0.5}",
            "  spriteBorder: {x: 0, y: 0, z: 0, w: 0}",
            "  spriteGenerateFallbackPhysicsShape: 1",
            "  alphaUsage: 1",
            "  alphaIsTransparency: 1",
            "  spriteTessellationDetail: -1",
            "  textureCompression: 1",
            "  compressionQuality: 50",
            "  crunchedCompression: 0",
            "  allowsAlphaSplitting: 0",
            "  overridden: 0",
            "  androidETC2FallbackOverride: 0",
            "  forceMaximumCompressionQuality_BC6H_BC7: 0",
            "  userData: ",
            "  assetBundleName: ",
            "  assetBundleVariant: ",
            "",
        ]),
        encoding="utf-8",
    )


def generate_one(workflow_template, monster, seed, client_id, copy_to_unity):
    element, profession, slug, name, *_ = monster
    asset_id = f"portrait_monster_{element}_{profession}_{slug}"
    prompt = build_prompt(monster)
    workflow = json.loads(json.dumps(workflow_template, ensure_ascii=False))
    workflow["57:28"]["inputs"]["unet_name"] = "z_image\\ZIT-动漫projectAnime_v10FP16.safetensors"
    workflow["57:27"]["inputs"]["text"] = prompt
    workflow["57:13"]["inputs"]["width"] = 1024
    workflow["57:13"]["inputs"]["height"] = 1312
    workflow["57:3"]["inputs"]["seed"] = seed
    workflow["9"]["inputs"]["filename_prefix"] = asset_id

    queued = request_json("POST", f"{COMFY_URL}/prompt", {"prompt": workflow, "client_id": client_id})
    prompt_id = queued["prompt_id"]
    for _ in range(300):
        time.sleep(2)
        history = request_json("GET", f"{COMFY_URL}/history/{prompt_id}")
        entry = history.get(prompt_id)
        if not entry:
            continue
        output = entry.get("outputs", {}).get("9", {})
        images = output.get("images") or []
        if not images:
            continue
        image = images[0]
        query = urllib.parse.urlencode({
            "filename": image["filename"],
            "subfolder": image.get("subfolder", ""),
            "type": image.get("type", "output"),
        })
        output_path = OUTPUT_DIR / f"{asset_id}.png"
        download(f"{COMFY_URL}/view?{query}", output_path)
        if copy_to_unity:
            unity_path = UNITY_DIR / f"{asset_id}.png"
            shutil.copyfile(output_path, unity_path)
            write_meta(unity_path)
        return asset_id, prompt
    raise TimeoutError(asset_id)


def write_prompt_doc(prompts):
    lines = ["# 怪物立绘提示词", "", "本文件记录本地 ComfyUI 生成怪物图片时使用的正向提示词。", ""]
    for asset_id, prompt in prompts:
        lines.extend([f"## {asset_id}", "", prompt, ""])
    PROMPT_DOC.write_text("\n".join(lines), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--skip-existing", action="store_true")
    parser.add_argument("--no-unity-copy", action="store_true")
    args = parser.parse_args()

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_DIR.mkdir(parents=True, exist_ok=True)
    workflow_template = json.loads(WORKFLOW_PATH.read_text(encoding="utf-8"))
    client_id = uuid4().hex
    prompts = []
    for index, monster in enumerate(MONSTERS):
        element, profession, slug, *_ = monster
        asset_id = f"portrait_monster_{element}_{profession}_{slug}"
        prompts.append((asset_id, build_prompt(monster)))
        output_path = OUTPUT_DIR / f"{asset_id}.png"
        if args.skip_existing and output_path.exists():
            if not args.no_unity_copy:
                unity_path = UNITY_DIR / f"{asset_id}.png"
                shutil.copyfile(output_path, unity_path)
                write_meta(unity_path)
            print(f"跳过：{asset_id}")
            continue
        generated_id, _ = generate_one(
            workflow_template,
            monster,
            431000 + index,
            client_id,
            not args.no_unity_copy)
        print(f"生成：{generated_id}")
    write_prompt_doc(prompts)


if __name__ == "__main__":
    main()
