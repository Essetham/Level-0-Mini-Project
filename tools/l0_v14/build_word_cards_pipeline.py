import argparse
import asyncio
import base64
import concurrent.futures
import io
import json
import os
import re
import subprocess
import sys
import tempfile
import threading
import time
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

import edge_tts
import requests
from PIL import Image

PROJECT_ROOT = Path("D:/Makee/vala_level_0")
XLSX_DEFAULT = Path("C:/Users/wo4su/Downloads/L0 知识库.xlsx")
IMAGE_CONFIG_ASSET = PROJECT_ROOT / "Assets/Level0Assets/Data/L0ImageGenConfig.asset"
KEY_MD_FALLBACK = Path("C:/Users/wo4su/Downloads/key.md")

TEXTURE_OUT_DIR = PROJECT_ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture"
AUDIO_OUT_DIR = PROJECT_ROOT / "Assets/Level0Assets/Audio/WordCards"
MANIFEST_OUT_PATH = PROJECT_ROOT / "Assets/Level0Assets/Data/WordCards/word_cards_manifest.json"


def slugify(word: str) -> str:
    return re.sub(r"[^a-z0-9]+", "_", word.strip().lower()).strip("_")


def parse_xlsx_marked_words(xlsx_path: Path):
    ns = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
    with zipfile.ZipFile(xlsx_path, "r") as zf:
        ss = []
        if "xl/sharedStrings.xml" in zf.namelist():
            root = ET.fromstring(zf.read("xl/sharedStrings.xml"))
            ss = ["".join(t.text or "" for t in si.findall(".//m:t", ns)) for si in root.findall("m:si", ns)]

        sheet = ET.fromstring(zf.read("xl/worksheets/sheet3.xml"))
        rows = []
        for row_el in sheet.findall(".//m:sheetData/m:row", ns)[1:]:
            row_num = int(row_el.attrib["r"])
            cells = {}
            for c in row_el.findall("m:c", ns):
                col = re.match(r"[A-Z]+", c.attrib["r"]).group(0)
                v = c.find("m:v", ns)
                it = c.find("m:is", ns)
                if v is not None and v.text is not None:
                    val = ss[int(v.text)] if c.attrib.get("t") == "s" else v.text
                elif it is not None:
                    val = "".join(t.text or "" for t in it.findall(".//m:t", ns))
                else:
                    val = ""
                if val.strip():
                    cells[col] = val.strip()
            if cells.get("J"):
                rows.append(
                    {
                        "row": row_num,
                        "word": cells.get("A", ""),
                        "pos": cells.get("B", ""),
                        "zh": cells.get("C", ""),
                        "cardType": cells.get("I", ""),
                        "operationType": cells.get("J", ""),
                        "detail": cells.get("K", ""),
                    }
                )
    return rows


def load_seedream_config():
    cfg = {
        "apiUrl": "https://ark.cn-beijing.volces.com/api/v3/images/generations",
        "model": "doubao-seedream-5-5-261028",
        "apiKey": "",
        "defaultPrompt": "卡通风格，透明背景，儿童英语绘本2D扁平可爱插画，线条清晰，色彩明快，无文字，无水印",
        "size": "2K",
        "outputFormat": "png",
        "background": "transparent",
        "watermark": False,
        "timeoutSeconds": 120,
    }
    if IMAGE_CONFIG_ASSET.exists():
        for line in IMAGE_CONFIG_ASSET.read_text(encoding="utf-8").splitlines():
            s = line.strip()
            for key in ("apiUrl", "model", "apiKey", "size", "outputFormat", "background"):
                if s.startswith(key + ":"):
                    val = s.split(":", 1)[1].strip().strip('"').strip("'")
                    if val:
                        cfg[key] = val
    if not cfg["apiKey"]:
        cfg["apiKey"] = os.environ.get("ARK_API_KEY", "").strip()
    if not cfg["apiKey"] and KEY_MD_FALLBACK.exists():
        cfg["apiKey"] = KEY_MD_FALLBACK.read_text(encoding="utf-8").strip().splitlines()[0].strip()
    return cfg


CLOTHES_DISTRACTORS = {
    "shoe": "hat",
    "shirt": "trousers",
    "hat": "shoe",
    "coat": "sock",
    "sock": "coat",
    "dress": "T-shirt",
    "T-shirt": "dress",
    "trousers": "shirt",
}

CLOTHES_DESC = {
    "shoe": "一双可爱的红色儿童运动鞋",
    "shirt": "一件整洁可爱的浅蓝色儿童衬衫",
    "hat": "一顶可爱的黄色遮阳帽",
    "coat": "一件温暖可爱的橙色儿童外套",
    "sock": "一双带条纹的可爱彩色棉袜",
    "dress": "一条漂亮的粉色儿童连衣裙",
    "T-shirt": "一件印有小星星图案的天蓝色短袖T恤衫",
    "trousers": "一条舒适可爱的深蓝色儿童长裤",
}

COLOR_SPECS = {
    "colour": ("五彩颜料盘与小画笔给小彩虹涂满绚丽彩色", ["#FF5252", "#40C4FF", "#FFD740"], 0, "点选调色涂出缤纷色彩"),
    "red": ("一颗圆润的大苹果被涂成鲜艳红色并发亮", ["#EE3F38", "#3B8EF3", "#F7C62F"], 0, "选红色涂一涂 · red"),
    "blue": ("一头可爱小鲸鱼被涂成清爽天蓝色并喷水花", ["#EE3F38", "#3388F5", "#F7C62F"], 1, "选蓝色涂一涂 · blue"),
    "green": ("一片可爱树叶与小青蛙被涂成翠绿色", ["#EE3F38", "#38B856", "#9C59F2"], 1, "选绿色涂一涂 · green"),
    "yellow": ("一只小黄鸭和香蕉被涂成明亮黄色", ["#3388F5", "#F9CE23", "#9C59F2"], 1, "选黄色涂一涂 · yellow"),
    "white": ("一只蓬松可爱的雪白小兔子与小雪人呈现洁白", ["#FAF9F5", "#3388F5", "#EE3F38"], 0, "选白色涂一涂 · white"),
    "pink": ("一个可爱草莓纸杯蛋糕被涂成甜美粉红色", ["#FF77B4", "#38B856", "#3388F5"], 0, "选粉色涂一涂 · pink"),
    "purple": ("一串圆滚滚的葡萄被涂成饱满紫色", ["#F9CE23", "#954CE8", "#38B856"], 1, "选紫色涂一涂 · purple"),
    "black": ("一只帅气的小黑猫礼帽被涂成纯正黑色", ["#2A2C30", "#EE3F38", "#F9CE23"], 0, "选黑色涂一涂 · black"),
    "brown": ("一只圆滚滚的泰迪熊与松果被涂成温暖棕色", ["#3388F5", "#8D5A34", "#38B856"], 1, "选棕色涂一涂 · brown"),
}

def counter_card_art(word: str) -> dict:
    from bake_counter_seedream import LAYOUT, slot_rects

    slots = slot_rects(json.loads(LAYOUT.read_text(encoding="utf-8"))[word])
    base = "Assets/Level0Assets/Art/Lesson/L0Texture/Counter"
    return {
        "mainImageAssetPath": f"{base}/{word}_board.png",
        "counterItemImageAssetPath": f"{base}/{word}_item.png",
        "counterSequenceImageAssetPath": f"{base}/{word}_count.png",
        "counterSlotRects": slots,
        "initialCount": 0,
        "targetCount": len(slots),
        "maxCount": len(slots),
    }


AUDIO_TEXT_OVERRIDES = {
    "cat": "Meow! Cat!",
    "dog": "Woof! Dog!",
    "duck": "Quack! Duck!",
    "cow": "Moo! Cow!",
    "pig": "Oink! Pig!",
    "sheep": "Baa! Sheep!",
}

SCENE_ACTION_PROMPTS = {
    # Hold (16)
    "draw": "可爱小孩握着彩色画笔在画板上连续画出太阳和花朵的过程（第1帧准备下笔，第2帧画线条，第3帧涂色，第4帧完成画作开心展示）",
    "dig": "可爱小孩拿着小铲子在沙坑里挖沙子的连贯动作（第1帧举起小铲子，第2帧铲进沙堆，第3帧扬起沙子，第4帧挖出小坑开心笑）",
    "wash": "可爱小孩在水盆边搓泡泡洗手的过程（第1帧伸出双手冲水，第2帧搓出丰富泡沫，第3帧冲净泡沫，第4帧双手干净闪亮）",
    "clean": "可爱小孩拿海绵抹布把桌面污渍擦得干干净净（第1帧桌面有脚印污渍，第2帧擦拭一半，第3帧继续擦拭，第4帧桌面一尘不染闪闪发光）",
    "help": "可爱小孩扶起摔倒的小伙伴并帮忙捡起书本（第1帧伸出援手，第2帧拉起伙伴，第3帧递回书本，第4帧两人开心挥手）",
    "hug": "两个可爱小朋友张开双臂紧紧拥抱在一起冒出小爱心（第1帧张开手臂，第2帧靠近，第3帧温暖相拥，第4帧拥抱微笑冒爱心）",
    "sing": "可爱小孩拿着小麦克风张嘴快乐唱歌飘出彩色音符（第1帧拿起话筒，第2帧张嘴唱出音符，第3帧陶醉歌唱更多音符，第4帧双手欢呼收尾）",
    "play": "两个可爱小朋友一起开心拍皮球玩耍（第1帧抱球准备，第2帧拍球弹起，第3帧伙伴接球，第4帧一起欢跳玩耍）",
    "eat": "可爱小孩捧着香喷喷的三明治大口吃得津津有味（第1帧捧起食物张嘴，第2帧咬下一大口，第3帧鼓起腮帮咀嚼，第4帧舔嘴开心微笑）",
    "drink": "可爱小孩捧着水杯咕咚咕咚喝水（第1帧举起水杯，第2帧凑近嘴边喝水，第3帧畅快喝完大半杯，第4帧放下杯子清爽微笑）",
    "bath": "可爱小狗在装满彩色泡泡的小浴缸里开心泡澡（第1帧小狗坐进浴缸，第2帧泡泡涌起，第3帧头顶泡泡搓澡，第4帧清爽开心摇尾巴）",
    "shower": "可爱小狗在花洒喷头下快乐淋浴冲水（第1帧站在花洒下，第2帧花洒喷出温水淋湿全身，第3帧小狗开心搓洗，第4帧冲洗干净甩水微笑）",
    "fly": "可爱小鸟展开翅膀越飞越高穿过云朵（第1帧准备起飞，第2帧振翅升空，第3帧展翅高飞，第4帧在云端欢快翱翔）",
    "ride": "同一画面里三个可爱小角色同时骑行前进：左边骑小摩托、中间骑小马、右边骑儿童自行车，四帧连贯向前骑行律动",
    "swim": "同一清澈水池画面里：可爱小孩戴泳镜蛙泳与旁边可爱小鱼一起并排向前游泳（四帧连贯划水摆尾游动）",
    "roll": "同一草地雪坡画面里：左边可爱小孩开心翻跟头滚动，右边可爱小熊推着大雪球向前滚动（四帧连贯翻滚动作）",
    # HoldRelease (2)
    "jump": "可爱小孩蓄力跳起的四帧动作（第1帧站立准备，第2帧深深屈膝蓄力，第3帧双脚离地高高跃起，第4帧在空中张开双臂欢呼）",
    "kick": "可爱小孩蓄力踢足球的四帧动作（第1帧站在足球后准备，第2帧助跑向后大幅摆腿蓄力，第3帧用力一脚踢中足球，第4帧足球飞出欢呼）",
    # Tap (30)
    "cat": "一只圆滚滚可爱的橘猫张嘴喵喵叫并挥动小爪子（第1帧乖巧端坐，第2帧抬头张嘴喵叫，第3帧举起小肉爪招手，第4帧眯眼开心喵叫）",
    "bird": "一只色彩明快的可爱小鸟轻快扇动翅膀（第1帧收翅停立，第2帧高高扬起翅膀，第3帧用力下扇腾空，第4帧欢快展翅悬停）",
    "dog": "一只活泼可爱的金毛小狗汪汪叫着摇尾巴（第1帧蹲坐竖耳，第2帧抬头张嘴汪一声，第3帧前爪轻抬欢快摇尾，第4帧吐舌开心笑）",
    "fish": "一条灵动可爱的彩色热带小鱼摆尾游动吐泡泡（第1帧静止微笑，第2帧摆动鱼尾向前，第3帧吐出晶莹水泡，第4帧轻盈转身游动）",
    "duck": "一只圆润可爱的小黄鸭拍翅膀嘎嘎叫（第1帧侧立微笑，第2帧张开扁嘴嘎嘎叫，第3帧拍动小翅膀翘尾，第4帧欢快迈步）",
    "cow": "一只黑白花纹可爱小奶牛张嘴哞哞叫（第1帧温和站立，第2帧抬头张嘴哞叫，第3帧耳朵轻摆摇铃铛，第4帧开心微笑）",
    "pig": "一只粉嘟嘟可爱小猪哼哼叫着动大耳朵（第1帧圆润站立，第2帧翘起圆鼻子哼哼，第3帧扇动大耳朵蹦一下，第4帧卷尾巴开心笑）",
    "sheep": "一只毛茸茸像云朵一样的可爱小绵羊咩咩叫（第1帧温顺站立，第2帧抬头张嘴咩叫，第3帧轻快小跳一下，第4帧眯眼微笑）",
    "rabbit": "一只长耳朵可爱小白兔蹦跳一下（第1帧蹲坐动长耳，第2帧后腿蹬地跃起，第3帧腾空竖起长耳朵，第4帧轻巧落地微笑）",
    "bear": "一只憨态可掬的棕色小熊挥手打招呼（第1帧圆润站立，第2帧抬起毛茸茸熊掌，第3帧左右挥手晃脑袋，第4帧抱胸开心憨笑）",
    "horse": "一匹神气可爱的小棕马扬蹄奔跳（第1帧精神站立，第2帧前蹄轻扬鬃毛飘起，第3帧欢快小跑迈步，第4帧点头微笑）",
    "frog": "一只圆眼睛可爱绿色小青蛙呱呱跳起（第1帧蹲在荷叶边，第2帧鼓起腮帮呱呱叫，第3帧蹬腿欢快跳起，第4帧稳稳落下微笑）",
    "chicken": "一只圆滚滚可爱的小母鸡咯咯啄米扇翅（第1帧站立歪头，第2帧低头轻啄，第3帧抬头扇动小翅膀，第4帧开心咯咯笑）",
    "tiger": "一只圆脸可爱的卡通小老虎张嘴威风吼一下（第1帧乖巧蹲坐，第2帧抬起前爪张嘴小吼，第3帧扑跃一下，第4帧露出虎牙可爱笑）",
    "monkey": "一只机灵可爱的小猴子抓耳挠腮欢快蹦跳（第1帧抱膝微笑，第2帧举起双臂欢跳，第3帧摆动长尾巴做鬼脸，第4帧捧着香蕉开心笑）",
    "elephant": "一头圆润可爱的蓝色小象卷起长鼻子喷水花（第1帧温和站立扇大耳朵，第2帧长鼻子向上卷起，第3帧鼻尖喷出晶莹水花，第4帧开心微笑）",
    "giraffe": "一只可爱长颈鹿优雅伸长脖子嚼树叶（第1帧温柔站立眨眼，第2帧伸长脖子抬头，第3帧开心嚼嫩绿树叶，第4帧晃动小角微笑）",
    "hippo": "一只圆滚滚可爱的紫色小河马张开大嘴打招呼（第1帧乖巧坐着，第2帧慢慢张开圆大嘴，第3帧开心拍小手晃耳朵，第4帧合嘴憨厚微笑）",
    "snake": "一条温和戴小草帽的卡通翠绿小蛇蜿蜒扭动（第1帧盘成可爱螺旋微笑，第2帧探起小脑袋，第3帧身体轻快左右摆动，第4帧吐小信子友好笑）",
    "lizard": "一只大眼睛可爱的卡通小蜥蜴轻快爬动摇尾巴（第1帧趴在石头上眨眼，第2帧迈开小短腿爬行，第3帧翘起尾巴转动眼睛，第4帧开心招手）",
    "monster": "一只毛茸茸圆滚滚一点也不可怕的彩色独角小怪兽开心跳舞（第1帧呆萌站立，第2帧举起短短双手挥舞，第3帧原地蹦跳扭屁股，第4帧咧嘴露一颗小牙开心笑）",
    "mouse": "一只圆耳朵可爱灰色小老鼠捧着奶酪动胡须（第1帧小巧蹲坐，第2帧竖起圆耳朵嗅一嗅，第3帧抱起小块黄奶酪，第4帧开心啃奶酪）",
    "mice": "从一只小老鼠变成好多只小老鼠聚在一起（第1帧只有1只可爱小老鼠，第2帧旁边探出第2只小老鼠，第3帧跳出第3只小老鼠，第4帧4只可爱小老鼠排成一排手拉手开心笑）",
    "stop": "可爱卡通玩具小火车遇到红灯稳稳停下（第1帧小火车缓慢行驶，第2帧前方亮起红灯手势牌，第3帧刹车减速，第4帧完全静止停稳微笑）",
    "start": "可爱卡通玩具小汽车在绿灯亮起时启动出发（第1帧小汽车静止待命，第2帧绿灯亮起引擎震动，第3帧车轮转动起步，第4帧轻快向前开动）",
    "cut": "可爱小手拿圆头安全手工剪刀剪开彩色卡纸（第1帧拿安全剪刀对准彩纸，第2帧剪刀张开合拢剪入一半，第3帧继续剪裁，第4帧剪出漂亮五角星）",
    "give": "可爱小孩双手捧着红苹果递给面前的小伙伴（第1帧双手捧着苹果，第2帧微笑向前递出，第3帧小伙伴伸手接过，第4帧两人开心微笑）",
    "thank": "可爱小孩双手接过礼物礼貌鞠躬表达感谢冒出小爱心（第1帧看到礼物惊喜，第2帧双手接过礼物，第3帧微笑低头致谢，第4帧抱住礼物冒温暖爱心）",
    "welcome": "可爱小孩在门前热情张开双臂挥手欢迎朋友到来（第1帧微笑站立，第2帧热情张开双臂，第3帧开心挥手弯腰邀请，第4帧灿烂笑容欢迎）",
    "kiss": "可爱小孩凑近小熊脸颊轻轻亲一下冒出粉色小爱心（第1帧抱着小熊微笑，第2帧嘟起小嘴靠近，第3帧轻轻亲在小熊脸颊上，第4帧冒出粉色爱心开心笑）",
    # ToggleTap (2)
    "sit": "可爱小孩从站立到坐上小木椅的四帧变化（第1帧站在小椅子旁，第2帧转身准备，第3帧屈膝往下坐，第4帧稳稳端坐在椅子上微笑）",
    "stand": "可爱小孩从坐在小木椅上到起身挺胸站立的四帧变化（第1帧坐在小椅子上，第2帧双手扶膝身体前倾，第3帧起身离开椅面，第4帧挺胸笔直站好微笑）",
    # Slider (31)
    "walk": "可爱小孩悠闲散步迈腿走路的四帧连贯步态（第1帧迈左脚，第2帧双脚交替，第3帧迈右脚摆臂，第4帧稳步轻松前行）",
    "run": "可爱小孩迈大步奋力奔跑的四帧连贯动作（第1帧身体前倾起跑，第2帧大步腾空跨跃，第3帧摆臂加速冲刺，第4帧欢快飞奔带速度线）",
    "fast": "从缓慢到飞快冲刺的对比变化（第1帧小红跑车刚起步慢行，第2帧加速前进，第3帧快速疾驰，第4帧带酷炫风速线飞快冲刺）",
    "slow": "从较快逐渐放慢成小蜗牛般慢吞吞爬行（第1帧小乌龟快步走，第2帧放慢脚步，第3帧慢悠悠踱步，第4帧小乌龟背着壳超慢悠闲爬行）",
    "big": "可爱小孩吹气球从小变到巨大的四帧变化（第1帧手里很小的气球，第2帧吹大一圈，第3帧气球变得很大，第4帧鼓起超大的圆气球）",
    "small": "气球从大慢慢变小的四帧变化（第1帧一个大大的气球，第2帧轻轻放气变中号，第3帧继续缩小，第4帧变成迷你小巧的小气球）",
    "open": "神秘漂亮的玩具礼物盒与窗户从紧闭到完全打开（第1帧盒子紧闭，第2帧盒盖微启透出微光，第3帧盒盖半开，第4帧完全敞开露出里面可爱玩具）",
    "close": "敞开的木门与玩具箱从打开到稳稳关上（第1帧完全敞开，第2帧向内合拢一半，第3帧快要合上，第4帧严丝合缝稳稳关好）",
    "go": "可爱小孩背着小包挥手转身向远方出发走远（第1帧在近处挥手道别，第2帧转身迈步出发，第3帧沿着小路向前走去，第4帧走到远处小山坡朝前走）",
    "come": "远处可爱小孩听到呼唤欢快朝画面近处跑过来（第1帧在远处招手，第2帧迈步朝前跑来，第3帧越来越近，第4帧来到正前方开心地张开手）",
    "here": "可爱小狗从远处跑到脚边指着脚下这里的位置（第1帧小狗在远处，第2帧往近处跑，第3帧跑到近前箭头指向近处地面，第4帧乖巧坐在正近处圆圈垫子上）",
    "there": "可爱小孩伸手指引看向远处大树那里的位置（第1帧小孩站在近处准备，第2帧抬手指向远方，第3帧视线与虚线引向远处小树屋，第4帧远处小树屋亮起醒目光芒）",
    "cold": "温度从温暖逐渐降到冰天雪地寒冷发抖（第1帧温和晴天，第2帧吹起凉风落叶，第3帧飘起雪花温度计变蓝，第4帧雪地里裹紧围巾冷得瑟瑟发抖呼白气）",
    "warm": "从微凉逐渐变得春暖花开温暖舒适（第1帧微凉清晨穿薄衣，第2帧柔和阳光洒下，第3帧捧着热可可微风和煦，第4帧暖洋洋阳光下舒服伸懒腰微笑）",
    "hot": "温度从温和升到烈日炎炎酷热流汗（第1帧普通晴天，第2帧太阳变大升温，第3帧温度计升红冒热浪，第4帧火红烈日下摇扇子满头大汗）",
    "birthday": "普通桌面逐渐布置成热闹生日庆祝场景（第1帧空圆桌，第2帧铺桌布摆上生日蛋糕，第3帧插上蜡烛挂彩旗气球，第4帧点亮蜡烛戴生日帽欢乐庆生）",
    "breakfast": "时钟转到早晨七点日出享用营养早餐（第1帧天蒙蒙亮，第2帧朝阳升起时钟指向7点，第3帧端上牛奶吐司煎蛋，第4帧小孩开心享用丰盛早餐）",
    "lunch": "时钟转到正午十二点阳光明媚享用午餐（第1帧上午时光，第2帧太阳高照时钟指向12点，第3帧摆好米饭蔬菜午餐盘，第4帧小孩开心吃丰盛午餐）",
    "dinner": "时钟转到傍晚六点温馨灯光下享用晚餐（第1帧午后斜阳，第2帧晚霞暖灯亮起时钟指向6点，第3帧端上热汤意面晚餐，第4帧温馨享用美味晚餐）",
    "night": "从白昼黄昏过渡到弯月繁星点点的宁静夜晚（第1帧下午阳光，第2帧夕阳西下晚霞，第3帧天色变深蓝亮起小星星，第4帧弯弯明月与满天繁星的宁静夜晚）",
    "sunny": "乌云散开变成阳光灿烂的大晴天（第1帧多云天空，第2帧云朵向两侧散开，第3帧金黄太阳露脸发光，第4帧万里无云灿烂晴朗阳光普照）",
    "windy": "从平静变成大风吹拂树叶风车呼呼转的有风天气（第1帧树叶风车静止，第2帧微风吹动，第3帧风线拂过树枝弯腰，第4帧强风吹得彩色风车飞转树叶飞舞）",
    "rainy": "从阴云聚集变成淅淅沥沥打小雨伞的下雨天（第1帧朵朵灰云聚集，第2帧落下零星雨滴，第3帧撑开彩色小雨伞，第4帧欢快雨滴纷飞踩水花的下雨天）",
    "in": "可爱小猫从纸箱外面跳进箱子里面（第1帧小猫蹲在敞开纸箱外，第2帧纵身跃起，第3帧钻进纸箱口，第4帧乖巧待在纸箱里面只露小脑袋）",
    "out": "可爱小猫从纸箱里面跳出来到外面（第1帧小猫藏在纸箱里面，第2帧探出爪子和脑袋，第3帧往外一跃而出，第4帧完全站在纸箱外面开心摇尾）",
    "on": "可爱小鸟飞落站在红色小木屋屋顶上面（第1帧小鸟在木屋旁飞，第2帧飞到木屋上方，第3帧收翅降落，第4帧稳稳停在屋顶正上面微笑）",
    "under": "可爱小狗钻到小木桌正下面躲猫猫（第1帧小狗站在木桌旁，第2帧低头往桌底走，第3帧钻进桌子底下，第4帧乖巧趴在木桌正下面微笑）",
    "sleep": "可爱小孩盖上小被子闭眼安睡的切换（第1帧坐在床上打哈欠，第2帧躺下枕着松软枕头，第3帧拉起温暖小被子闭上眼，第4帧香甜熟睡飘出轻柔睡意泡泡）",
    "wake up": "可爱小孩在清晨铃声阳光中醒来伸懒腰（第1帧盖被子熟睡，第2帧小闹钟轻响睁开一只眼，第3帧掀开被子坐起身，第4帧精神饱满张开双臂醒来微笑）",
    "lose": "可爱小孩手里的红气球不小心脱手飞走弄丢了（第1帧开心地牵着红气球，第2帧气球绳松开滑脱，第3帧气球飘走抓不住，第4帧双手空空焦急四处寻找丢失的气球）",
    "find": "可爱小孩翻开草丛惊喜找到藏起来的小泰迪熊（第1帧弯腰四处寻找，第2帧发现灌木丛露出一角，第3帧拨开树叶发现小熊，第4帧惊喜举起找到的小泰迪熊欢呼）",
    # ScratchWipe (3)
    "dirty": "干净白毛小狗溅上泥点变脏兮兮的前后四帧（第1帧雪白干净的小狗，第2帧踩到泥水坑溅起泥点，第3帧身上脸颊沾上泥巴印，第4帧浑身泥点脏兮兮吐舌头的小狗）",
    "wet": "干爽小狗被水花淋得湿漉漉的前后四帧（第1帧毛发蓬松干爽的小狗，第2帧水花洒下，第3帧毛发贴服滴水珠，第4帧全身湿透挂满晶莹水珠湿漉漉的小狗）",
    "dry": "湿漉漉的小狗擦干吹干变成蓬松干爽的前后四帧（第1帧浑身滴水湿漉漉的小狗，第2帧柔软毛巾包裹擦拭水珠，第3帧暖风吹拂抖落水滴，第4帧毛发蓬松温暖完全干爽闪亮的小狗）",
    # Drag scenes (10)
    "sweet": "可爱小孩吃到彩色糖果后露出超级甜蜜开心笑容（第1帧张嘴期待，第2帧尝到甜糖果，第3帧津津有味品尝，第4帧双手捧脸幸福甜甜微笑冒小爱心）",
    "sour": "可爱小孩尝到黄柠檬后酸得五官缩成一团的搞笑可爱表情（第1帧好奇张嘴，第2帧咬一口酸柠檬，第3帧脸颊一紧抖一下，第4帧眼睛眯紧嘴巴噘起酸得缩起脸）",
    "fun": "原本无聊托腮的小孩进入彩色气球派对后开心欢跳充满乐趣（第1帧小孩无聊托腮叹气，第2帧戴上派对帽彩带飞舞，第3帧和气球玩具一起蹦跳，第4帧开怀大笑尽享欢乐）",
    "party": "安静房间在孩子们加入后变成热闹欢乐的彩色气球派对（第1帧简单布置的派对桌，第2帧挂起彩色气球彩旗，第3帧彩纸礼花绽放蛋糕登场，第4帧小朋友们欢呼跳舞的热闹派对）",
    "hungry": "肚子咕咕叫饿坏了的小孩吃到美味汉堡后开心满足（第1帧小孩捂着扁肚子一脸饥饿，第2帧接过香喷喷汉堡眼睛发亮，第3帧大口咬汉堡，第4帧摸肚皮满足开心大笑）",
    "happy": "原本难过低头的小孩收到心爱泰迪熊玩具后变得无比开心（第1帧小孩低头难过，第2帧看到泰迪熊抬头惊喜，第3帧紧紧抱住泰迪熊，第4帧绽放灿烂开心笑容）",
    "sad": "手里冰淇淋掉在地上难过流泪再被温柔安慰的小孩（第1帧看着掉落的冰淇淋委屈撇嘴，第2帧难过掉下眼泪垂头丧气，第3帧抱住安慰玩偶擦眼泪，第4帧轻轻吸鼻子平复心情）",
    "thirsty": "口渴冒汗的小孩喝到清凉果汁饮料后清爽开心（第1帧小孩擦汗伸舌头口渴难耐，第2帧双手捧起冰爽果汁杯，第3帧用吸管大口喝果汁，第4帧清爽满足露出灿烂笑容）",
    "ready": "背好小书包整理整齐举手示意准备好了的可爱小孩（第1帧小孩普通站立，第2帧背上小书包扣好胸扣，第3帧戴正小黄帽站直，第4帧精神抖擞竖起大拇指准备出发）",
    "want": "眼睛亮晶晶伸出双手渴望礼物的可爱小孩收到礼盒（第1帧小孩踮脚伸长双手渴望想要礼物，第2帧双手触碰到丝带礼盒，第3帧开心接过礼盒，第4帧把心仪礼盒抱在怀里欢呼）",
}

OPTION_ITEM_PROMPTS = {
    "opt_candy": "一颗包装鲜艳可爱的彩色棒棒糖与水果糖，四帧轻微欢快弹跳闪烁",
    "opt_lemon": "一瓣切开汁水饱满的鲜黄柠檬与整颗黄柠檬，四帧轻微弹跳",
    "opt_party_hat": "一顶带彩球绒球和彩带的彩色生日派对尖顶帽与气球，四帧欢快摇摆",
    "opt_burger": "一个夹着生菜芝士肉饼的可爱卡通芝士汉堡，四帧轻微弹跳散发香味波纹",
    "opt_drink": "一杯插着吸管装满橙汁的清凉可爱饮料杯，四帧轻微晃动冒清凉水珠",
    "opt_toy": "一只系着红丝带蝴蝶结的温暖棕色小泰迪熊玩具，四帧轻轻挥爪摇晃",
    "opt_backpack": "一个可爱明黄色儿童双肩小书包，四帧轻快弹跳",
    "opt_gift": "一个系着大红色蝴蝶结丝带的精美彩色礼物盒，四帧轻轻晃动闪烁星光",
    "opt_grass": "一簇鲜嫩翠绿带小露珠的青草束，四帧随微风轻轻摇摆",
}


def build_2x2_prompt(default_prompt: str, scene_desc: str, is_colour_card: bool = False) -> str:
    grid_rule = (
        "严格2列×2行共4帧的动作序列图集（左上第1帧、右上第2帧、左下第3帧、右下第4帧）；"
        "每帧严格居中放置在各自的四分之一象限内，四周留出充足透明安全边距，严禁绘制任何十字分割线、边框、网格线、数字编号或任何文字字母；"
        "四帧角色外观比例一致、动作连贯递进。"
    )
    if is_colour_card:
        grid_rule += "保持其他部位的原色，尤其是最后一帧要完整表现目标颜色、轮廓与彩色配饰。"
    return f"{default_prompt}\n画面主体：{scene_desc}\n{grid_rule}"


def build_plan(rows, default_prompt: str):
    from generate_parallel_word_cards import BRIEFS, parallel_fields

    parallel_specs = json.loads(BRIEFS.read_text(encoding="utf-8"))
    image_tasks = {}  # image_id -> {"assetPath": ..., "sysPath": ..., "prompt": ..., "centerEachCell": bool}
    audio_tasks = {}  # word -> {"assetPath": ..., "sysPath": ..., "ttsText": ...}
    spec_items = []

    def add_image(img_id: str, desc: str, colour_word=None, center_cells: bool = True) -> str:
        rel = f"Assets/Level0Assets/Art/Lesson/L0Texture/{img_id}.png"
        if img_id not in image_tasks:
            image_tasks[img_id] = {
                "id": img_id,
                "assetPath": rel,
                "sysPath": str(PROJECT_ROOT / rel),
                "prompt": build_2x2_prompt(default_prompt, desc, bool(colour_word)),
                "centerCells": center_cells,
                "colourWord": colour_word,
            }
        return rel

    def add_audio(word: str) -> str:
        slug = slugify(word)
        rel = f"Assets/Level0Assets/Audio/WordCards/{slug}.mp3"
        if word not in audio_tasks:
            tts_text = AUDIO_TEXT_OVERRIDES.get(word, word)
            audio_tasks[word] = {
                "word": word,
                "assetPath": rel,
                "sysPath": str(PROJECT_ROOT / rel),
                "ttsText": tts_text,
            }
        return rel

    # Pre-register shared clothing option sprites and shared prop option sprites
    for c_word, c_desc in CLOTHES_DESC.items():
        add_image(f"wc_opt_{slugify(c_word)}", f"{c_desc}（单件衣物展示，四帧轻微欢快弹跳晃动）", False, True)
    for opt_id, opt_desc in OPTION_ITEM_PROMPTS.items():
        add_image(f"wc_{opt_id}", opt_desc, False, True)

    spatial_words = {"go", "come", "here", "there", "in", "out", "on", "under", "walk", "run", "fast", "slow", "fly", "ride", "swim", "roll"}

    for idx, r in enumerate(rows):
        word = r["word"]
        zh_raw = r["zh"]
        zh_short = re.split(r"[；;（(、]", zh_raw)[0].strip() or zh_raw
        op = r["operationType"]
        slug = slugify(word)
        audio_rel = add_audio(word)

        item = {
            "row": r["row"],
            "word": word,
            "pos": r["pos"],
            "zh": zh_raw,
            "cardType": r["cardType"],
            "operationType": op,
            "detail": r["detail"],
            "controllerKind": "Tap",
            "title": f"{word} · {zh_short}",
            "audioAssetPath": audio_rel,
            "mainImageAssetPath": "",
            "secondMainImageAssetPath": "",
            "leftOptionImageAssetPath": "",
            "rightOptionImageAssetPath": "",
            "correctOptionIndex": 0,
            "buttonLabel": "",
            "holdDurationSeconds": 1.2,
            "releaseAfterHoldSeconds": 0.85,
            "tapStartFrame": 0,
            "tapEndFrame": 3,
            "holdStartFrame": 0,
            "holdEndFrame": 3,
            "releaseStartFrame": 2,
            "releaseEndFrame": 3,
            "toggleOnQuickTap": False,
            "scratchMode": 0,
            "promptLabel": "",
            "swatchHexes": [],
            "correctSwatchIndex": 0,
            "clearThreshold": 0.48,
            "initialCount": 0,
            "targetCount": 1,
            "maxCount": 6,
        }

        if op == "动画·点击":
            item["controllerKind"] = "Tap"
            item["buttonLabel"] = f"点一点 · {word}"
            desc = SCENE_ACTION_PROMPTS[word]
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", desc, False, word not in spatial_words)

        elif op == "动画·点击切换（站/坐）":
            item["controllerKind"] = "ToggleTap"
            item["toggleOnQuickTap"] = True
            item["buttonLabel"] = f"点击切换 · {word}"
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, True)

        elif op == "动画·长按":
            item["controllerKind"] = "Hold"
            item["buttonLabel"] = f"按住不放 · {word}"
            item["holdDurationSeconds"] = 1.2
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, word not in spatial_words)

        elif op == "动画·长按释放":
            item["controllerKind"] = "HoldRelease"
            item["buttonLabel"] = f"按住蓄力松开 · {word}"
            item["holdDurationSeconds"] = 0.9
            item["releaseAfterHoldSeconds"] = 0.8
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, False)

        elif op == "动画·滑动切换":
            item["controllerKind"] = "Slider"
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, word not in spatial_words)

        elif op == "擦除互动·上色":
            item["controllerKind"] = "ScratchColor"
            item["scratchMode"] = 0
            c_desc, hexes, correct_idx, p_label = COLOR_SPECS[word]
            item["swatchHexes"] = hexes
            item["correctSwatchIndex"] = correct_idx
            item["promptLabel"] = p_label
            item["clearThreshold"] = 0.46
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", c_desc, word, True)

        elif op == "擦除互动·改变状态":
            item["controllerKind"] = "ScratchWipe"
            item["scratchMode"] = 1
            wipe_labels = {"dirty": "擦一擦看看变化 · dirty", "wet": "擦一擦看看变化 · wet", "dry": "擦一擦变干爽 · dry"}
            item["promptLabel"] = wipe_labels.get(word, f"擦一擦 · {word}")
            item["clearThreshold"] = 0.46
            item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, True)

        elif op == "点击增加/减少":
            item["controllerKind"] = "Counter"
            item.update(counter_card_art(word))

        elif op == "动画·拖拽":
            item["controllerKind"] = "Drag"
            correct_slot = idx % 2
            item["correctOptionIndex"] = correct_slot
            if word in CLOTHES_DESC:
                c_desc = CLOTHES_DESC[word]
                tryon_desc = (
                    f"可爱卡通小孩试穿{c_desc}的四帧过程"
                    f"（第1帧穿基础打底衣服微笑等待，第2帧拿起并穿上{c_desc}，第3帧整理穿戴整齐，第4帧开心地展示身上的{c_desc}）"
                )
                item["mainImageAssetPath"] = add_image(f"wc_{slug}", tryon_desc, False, True)
                corr_opt = f"Assets/Level0Assets/Art/Lesson/L0Texture/wc_opt_{slug}.png"
                dist_opt = f"Assets/Level0Assets/Art/Lesson/L0Texture/wc_opt_{slugify(CLOTHES_DISTRACTORS[word])}.png"
            else:
                item["mainImageAssetPath"] = add_image(f"wc_{slug}", SCENE_ACTION_PROMPTS[word], False, True)
                pair_map = {
                    "sweet": ("wc_opt_candy", "wc_opt_lemon"),
                    "sour": ("wc_opt_lemon", "wc_opt_candy"),
                    "fun": ("wc_opt_party_hat", "wc_opt_backpack"),
                    "party": ("wc_opt_party_hat", "wc_opt_lemon"),
                    "hungry": ("wc_opt_burger", "wc_opt_toy"),
                    "thirsty": ("wc_opt_drink", "wc_opt_burger"),
                    "happy": ("wc_opt_toy", "wc_opt_lemon"),
                    "sad": ("wc_opt_toy", "wc_opt_backpack"),
                    "ready": ("wc_opt_backpack", "wc_opt_party_hat"),
                    "want": ("wc_opt_gift", "wc_opt_lemon"),
                }
                c_id, d_id = pair_map[word]
                corr_opt = f"Assets/Level0Assets/Art/Lesson/L0Texture/{c_id}.png"
                dist_opt = f"Assets/Level0Assets/Art/Lesson/L0Texture/{d_id}.png"

            if correct_slot == 0:
                item["leftOptionImageAssetPath"] = corr_opt
                item["rightOptionImageAssetPath"] = dist_opt
            else:
                item["leftOptionImageAssetPath"] = dist_opt
                item["rightOptionImageAssetPath"] = corr_opt

        elif op == "动画·拖拽：多重":
            item["controllerKind"] = "MultiDrag"
            if word == "can":
                item["mainImageAssetPath"] = add_image(
                    "wc_can_sky",
                    "晴朗蓝天白云场景，小鸟飞进蓝天快乐展翅翱翔（第1帧蓝天白云空景，第2帧可爱小鸟飞入天空，第3帧展翅高飞，第4帧在云朵间欢快翱翔）",
                    False,
                    False,
                )
                item["secondMainImageAssetPath"] = add_image(
                    "wc_can_ocean",
                    "清澈蔚蓝大海场景，小鱼游进大海快乐吐泡泡畅游（第1帧蓝色海浪水景，第2帧可爱小鱼跃入水中，第3帧欢快摆尾潜游，第4帧在海水中吐泡泡畅游）",
                    False,
                    False,
                )
                item["leftOptionImageAssetPath"] = add_image("wc_bird", SCENE_ACTION_PROMPTS["bird"], False, True)
                item["rightOptionImageAssetPath"] = add_image("wc_fish", SCENE_ACTION_PROMPTS["fish"], False, True)
            elif word == "like":
                item["mainImageAssetPath"] = add_image(
                    "wc_like_child",
                    "可爱小孩开心享用喜欢的美味汉堡（第1帧小孩微笑期待，第2帧接过汉堡眼睛发亮，第3帧开心大口吃汉堡，第4帧冒出红爱心满足微笑）",
                    False,
                    True,
                )
                item["secondMainImageAssetPath"] = add_image(
                    "wc_like_cow",
                    "可爱黑白小奶牛开心咀嚼喜欢的鲜嫩青草（第1帧小奶牛温和期待，第2帧低头靠近青草，第3帧津津有味嚼青草，第4帧冒出红爱心开心哞笑）",
                    False,
                    True,
                )
                item["leftOptionImageAssetPath"] = "Assets/Level0Assets/Art/Lesson/L0Texture/wc_opt_burger.png"
                item["rightOptionImageAssetPath"] = "Assets/Level0Assets/Art/Lesson/L0Texture/wc_opt_grass.png"
        else:
            raise ValueError(f"Unsupported operationType: {op} for word {word}")

        item.update(parallel_fields(word, parallel_specs))
        spec_items.append(item)

    return spec_items, image_tasks, audio_tasks


def postprocess_2x2_sheet(raw_bytes: bytes, center_cells: bool, out_size: int = 1024, colour_word=None) -> bytes:
    im = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")
    w, h = im.size
    half_w, half_h = w // 2, h // 2
    cell_out = out_size // 2
    canvas = Image.new("RGBA", (out_size, out_size), (0, 0, 0, 0))

    seam_pad_x = max(4, w // 220)
    seam_pad_y = max(4, h // 220)

    quads = [
        (0, 0, half_w, half_h),
        (half_w, 0, w, half_h),
        (0, half_h, half_w, h),
        (half_w, half_h, w, h),
    ]
    targets = [
        (0, 0),
        (cell_out, 0),
        (0, cell_out),
        (cell_out, cell_out),
    ]

    raw_cells = []
    bboxes = []
    max_dim = int(cell_out * 0.88)

    for (x0, y0, x1, y1) in quads:
        ix0 = x0 + seam_pad_x
        iy0 = y0 + seam_pad_y
        ix1 = x1 - seam_pad_x
        iy1 = y1 - seam_pad_y
        cell = im.crop((ix0, iy0, ix1, iy1))
        cell_resized = cell.resize((cell_out - 12, cell_out - 12), Image.Resampling.LANCZOS)
        raw_cells.append(cell_resized)
        alpha = cell_resized.getchannel("A").point(lambda a: 255 if a > 24 else 0)
        bboxes.append(alpha.getbbox())

    uniform_scale = 1.0
    if center_cells:
        max_bw = max(((b[2] - b[0]) for b in bboxes if b), default=1)
        max_bh = max(((b[3] - b[1]) for b in bboxes if b), default=1)
        if max_bw > max_dim or max_bh > max_dim:
            uniform_scale = min(max_dim / max_bw, max_dim / max_bh)

    for cell_resized, bbox, (tx, ty) in zip(raw_cells, bboxes, targets):
        cell_frame = Image.new("RGBA", (cell_out, cell_out), (0, 0, 0, 0))
        if center_cells and bbox:
            cropped = cell_resized.crop(bbox)
            bw, bh = bbox[2] - bbox[0], bbox[3] - bbox[1]
            if uniform_scale < 0.999:
                bw = max(1, int(round(bw * uniform_scale)))
                bh = max(1, int(round(bh * uniform_scale)))
                cropped = cropped.resize((bw, bh), Image.Resampling.LANCZOS)
            px = (cell_out - bw) // 2
            py = (cell_out - bh) // 2
            cell_frame.paste(cropped, (px, py))
        else:
            cell_frame.paste(cell_resized, (6, 6))

        canvas.paste(cell_frame, (tx, ty))

    if colour_word:
        from bake_selective_colour_covers import bake_colour_sheet

        canvas = bake_colour_sheet(canvas, colour_word)

    buf = io.BytesIO()
    canvas.save(buf, format="PNG", optimize=True)
    return buf.getvalue()


def is_valid_png(path: str) -> bool:
    if not os.path.exists(path) or os.path.getsize(path) < 1024:
        return False
    try:
        with Image.open(path) as im:
            im.verify()
        return True
    except Exception:
        return False


def is_valid_mp3(path: str) -> bool:
    return os.path.exists(path) and os.path.getsize(path) > 800


def sanitize_msg(msg: str, api_key: str) -> str:
    if not msg:
        return ""
    if api_key:
        msg = msg.replace(api_key, "***")
    return msg[:300]


def generate_one_image(task: dict, cfg: dict) -> tuple[str, str]:
    out_path = task["sysPath"]
    if is_valid_png(out_path):
        return (task["id"], "skipped_existing")

    payload = {
        "model": cfg["model"],
        "prompt": task["prompt"],
        "size": cfg.get("size", "2K") or "2K",
        "output_format": cfg.get("outputFormat", "png") or "png",
        "background": cfg.get("background", "transparent") or "transparent",
        "response_format": "b64_json",
        "watermark": bool(cfg.get("watermark", False)),
    }
    headers = {
        "Content-Type": "application/json",
        "Authorization": f"Bearer {cfg['apiKey']}",
    }

    last_err = ""
    for attempt in range(3):
        try:
            resp = requests.post(cfg["apiUrl"], headers=headers, json=payload, timeout=int(cfg.get("timeoutSeconds", 120)))
            if resp.status_code == 429 or resp.status_code >= 500:
                last_err = f"HTTP {resp.status_code}: {sanitize_msg(resp.text, cfg['apiKey'])}"
                time.sleep(2.5 * (attempt + 1))
                continue
            if resp.status_code != 200:
                raise RuntimeError(f"HTTP {resp.status_code}: {sanitize_msg(resp.text, cfg['apiKey'])}")

            data = resp.json()
            item0 = (data.get("data") or [{}])[0]
            raw_bytes = None
            if item0.get("b64_json"):
                raw_bytes = base64.b64decode(item0["b64_json"])
            elif item0.get("url"):
                dl = requests.get(item0["url"], timeout=60)
                dl.raise_for_status()
                raw_bytes = dl.content

            if not raw_bytes:
                raise RuntimeError("Empty image data in Seedream response")

            final_png = postprocess_2x2_sheet(raw_bytes, task["centerCells"], out_size=1024,
                                              colour_word=task.get("colourWord"))
            os.makedirs(os.path.dirname(out_path), exist_ok=True)
            tmp_path = out_path + ".tmp"
            with open(tmp_path, "wb") as f:
                f.write(final_png)
            os.replace(tmp_path, out_path)
            return (task["id"], "generated")
        except Exception as e:
            last_err = sanitize_msg(str(e), cfg["apiKey"])
            if attempt < 2:
                time.sleep(2.0 * (attempt + 1))

    raise RuntimeError(f"Image {task['id']} failed: {last_err}")


async def generate_all_audio(audio_tasks: dict, concurrency: int = 6):
    sem = asyncio.Semaphore(concurrency)
    generated = 0
    skipped = 0
    errors = []

    async def worker(task: dict):
        nonlocal generated, skipped
        out_path = task["sysPath"]
        if is_valid_mp3(out_path):
            skipped += 1
            return
        async with sem:
            if is_valid_mp3(out_path):
                skipped += 1
                return
            os.makedirs(os.path.dirname(out_path), exist_ok=True)
            last_err = ""
            for attempt in range(3):
                raw_tmp = None
                norm_tmp = None
                try:
                    with tempfile.NamedTemporaryFile(suffix=".mp3", delete=False) as tf:
                        raw_tmp = tf.name
                    comm = edge_tts.Communicate(task["ttsText"], voice="en-US-AnaNeural", rate="-6%")
                    await comm.save(raw_tmp)

                    norm_tmp = out_path + ".tmp.mp3"
                    cmd = [
                        "ffmpeg",
                        "-y",
                        "-v",
                        "error",
                        "-i",
                        raw_tmp,
                        "-af",
                        "silenceremove=start_periods=1:start_silence=0.03:start_threshold=-48dB,apad=pad_dur=0.08",
                        "-ar",
                        "24000",
                        "-ac",
                        "1",
                        "-b:a",
                        "96k",
                        norm_tmp,
                    ]
                    subprocess.run(cmd, check=True)
                    os.replace(norm_tmp, out_path)
                    generated += 1
                    return
                except Exception as e:
                    last_err = str(e)
                    await asyncio.sleep(1.5 * (attempt + 1))
                finally:
                    if raw_tmp and os.path.exists(raw_tmp):
                        try:
                            os.remove(raw_tmp)
                        except OSError:
                            pass
                    if norm_tmp and os.path.exists(norm_tmp):
                        try:
                            os.remove(norm_tmp)
                        except OSError:
                            pass
            errors.append((task["word"], last_err))

    await asyncio.gather(*(worker(t) for t in audio_tasks.values()))
    return generated, skipped, errors


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--xlsx", default=str(XLSX_DEFAULT))
    parser.add_argument("--plan-only", action="store_true")
    parser.add_argument("--audio-only", action="store_true")
    parser.add_argument("--images-only", action="store_true")
    parser.add_argument("--workers", type=int, default=8)
    args = parser.parse_args()

    cfg = load_seedream_config()
    rows = parse_xlsx_marked_words(Path(args.xlsx))
    spec_items, image_tasks, audio_tasks = build_plan(rows, cfg["defaultPrompt"])

    if not args.plan_only and not args.audio_only:
        missing_art = [
            item[key] for item in spec_items if item["controllerKind"] == "Counter"
            for key in ("mainImageAssetPath", "counterItemImageAssetPath", "counterSequenceImageAssetPath")
            if not is_valid_png(PROJECT_ROOT / item[key])
        ]
        if missing_art:
            parser.error("Missing baked counter sprites: " + ", ".join(missing_art))

    MANIFEST_OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    TEXTURE_OUT_DIR.mkdir(parents=True, exist_ok=True)
    AUDIO_OUT_DIR.mkdir(parents=True, exist_ok=True)

    MANIFEST_OUT_PATH.write_text(
        json.dumps({"items": spec_items}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )

    existing_imgs = sum(1 for t in image_tasks.values() if is_valid_png(t["sysPath"]))
    existing_auds = sum(1 for t in audio_tasks.values() if is_valid_mp3(t["sysPath"]))
    by_kind = {}
    for s in spec_items:
        by_kind[s["controllerKind"]] = by_kind.get(s["controllerKind"], 0) + 1

    print(f"[Plan] Marked word cards: {len(spec_items)}")
    print(f"[Plan] Controller breakdown: {json.dumps(by_kind, ensure_ascii=False)}")
    print(f"[Plan] Unique 2x2 sprite sheets: {len(image_tasks)} (existing={existing_imgs}, pending={len(image_tasks) - existing_imgs})")
    print(f"[Plan] Unique English audio clips: {len(audio_tasks)} (existing={existing_auds}, pending={len(audio_tasks) - existing_auds})")

    if args.plan_only:
        return

    if not args.images_only:
        t0 = time.time()
        gen_a, skip_a, err_a = asyncio.run(generate_all_audio(audio_tasks, concurrency=6))
        print(f"[Audio] Done in {time.time() - t0:.1f}s | generated={gen_a}, skipped={skip_a}, errors={len(err_a)}")
        if err_a:
            for w, e in err_a[:10]:
                print(f"  [Audio Error] {w}: {e}")
            sys.exit(1)

    if not args.audio_only:
        if not cfg["apiKey"]:
            print("[Image Error] Missing Seedream API key!", file=sys.stderr)
            sys.exit(1)
        pending_tasks = [t for t in image_tasks.values() if not is_valid_png(t["sysPath"])]
        print(f"[Image] Starting generation of {len(pending_tasks)} pending 2x2 sheets with {args.workers} workers...")
        t0 = time.time()
        done_count = 0
        gen_count = 0
        skip_count = len(image_tasks) - len(pending_tasks)
        errors = []
        lock = threading.Lock()

        with concurrent.futures.ThreadPoolExecutor(max_workers=args.workers) as pool:
            futs = {pool.submit(generate_one_image, t, cfg): t["id"] for t in pending_tasks}
            for fut in concurrent.futures.as_completed(futs):
                img_id = futs[fut]
                try:
                    _, status = fut.result()
                    with lock:
                        done_count += 1
                        if status == "generated":
                            gen_count += 1
                        else:
                            skip_count += 1
                        if done_count % 10 == 0 or done_count == len(pending_tasks):
                            elapsed = time.time() - t0
                            print(f"[Image Progress] {done_count}/{len(pending_tasks)} done ({elapsed:.1f}s)", flush=True)
                except Exception as e:
                    with lock:
                        done_count += 1
                        errors.append((img_id, sanitize_msg(str(e), cfg["apiKey"])))
                        print(f"[Image Error] {img_id}: {sanitize_msg(str(e), cfg['apiKey'])}", flush=True)

        print(f"[Image] Finished in {time.time() - t0:.1f}s | generated={gen_count}, skipped={skip_count}, errors={len(errors)}")
        if errors:
            sys.exit(1)


if __name__ == "__main__":
    main()
