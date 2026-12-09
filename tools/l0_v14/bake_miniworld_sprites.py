import json, os, math
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
from bake_ui14_sprites import wave_panel, panel_plain, PURPLE_EDGE, GOLD_EDGE
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART=os.path.join(ROOT,'Assets','Level 0 Assets','Art','UI14'); os.makedirs(ART,exist_ok=True)
entries=[]
def save(img,name,border=None):
    img.save(os.path.join(ART,name)); entries.append({'file':name,'w':img.width,'h':img.height,'border':border})
# warm storybook room backdrop
src_path=os.path.join(ROOT,'Assets','Level 0 Assets','Art','FromV14','Storyboards','sb_lesson1_2_sun.png')
if os.path.exists(src_path):
    src=Image.open(src_path).convert('RGB'); ratio=4/3; sw,sh=src.size
    if sw/sh>ratio:
        nw=int(sh*ratio); x=(sw-nw)//2; crop=src.crop((x,0,x+nw,sh))
    else:
        nh=int(sw/ratio); y=max(0,(sh-nh)//2); crop=src.crop((0,y,sw,y+nh))
    bg=crop.resize((2048,1536),Image.Resampling.LANCZOS); bg=ImageEnhance.Color(bg).enhance(1.08); bg=ImageEnhance.Brightness(bg).enhance(1.08); bg=Image.blend(bg,Image.new('RGB',bg.size,(255,248,235)),.10)
else: bg=Image.new('RGB',(2048,1536),(247,225,190))
save(bg,'mw_room_bg.png')
# 方案 B chrome pieces
for name,size in [('mw_meter_bg',(280,58)),('mw_rail_bg',(880,92)),('mw_hint_bubble',(420,92))]:
    entries.append(panel_plain(name,size,size[1]/2,(255,253,247,245),(203,189,242,255),1,None,(0,4,5,(56,42,88,34))))
# wave-header Mini World popup panels: interaction panels use purple rim, reward panels warm gold
entries.append(wave_panel('mw_challenge_panel',(600,470),30,PURPLE_EDGE))
entries.append(wave_panel('mw_card_panel',(420,520),30,PURPLE_EDGE))
entries.append(wave_panel('mw_milestone_panel',(470,370),30,GOLD_EDGE))
entries.append(wave_panel('mw_album_panel',(760,570),30,PURPLE_EDGE))
def hot(name,fill,ring,check):
    im=Image.new('RGBA',(96,96),(0,0,0,0)); glow=Image.new('RGBA',(96,96),(0,0,0,0)); gd=ImageDraw.Draw(glow); gd.ellipse((6,6,90,90),fill=ring[:3]+(95,)); im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(10)))
    d=ImageDraw.Draw(im); d.ellipse((16,16,80,80),fill=fill,outline=ring,width=5)
    if check: d.line((34,48,44,60,64,34),fill=(255,255,245,255),width=8,joint='curve')
    else:
        pts=[]; cx=cy=48
        for i in range(10):
            ang=-math.pi/2+i*math.pi/5; r=18 if i%2==0 else 8; pts.append((cx+math.cos(ang)*r,cy+math.sin(ang)*r))
        d.polygon(pts,fill=(255,244,183,255),outline=(164,116,38,255))
    save(im,name)
hot('mw_hotspot_idle.png',(254,217,56,245),(255,246,200,255),False); hot('mw_hotspot_done.png',(78,199,137,245),(224,244,190,255),True)
json.dump({'entries':entries},open(os.path.join(ART,'mw_manifest.json'),'w',encoding='utf-8'),ensure_ascii=False,indent=2)
main=os.path.join(ART,'manifest.json')
try: data=json.load(open(main,encoding='utf-8'))
except: data={'entries':[]}
seen={e.get('file'):e for e in data.get('entries',[])}
for e in entries: seen[e['file']]=e
data['entries']=list(seen.values()); json.dump(data,open(main,'w',encoding='utf-8'),ensure_ascii=False,indent=2)
print('baked',len(entries),'total manifest',len(data['entries']))
