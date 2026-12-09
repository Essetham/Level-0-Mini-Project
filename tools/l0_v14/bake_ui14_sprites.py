"""Bake Storybook × Vala Hybrid (方案 B) uGUI sprites at 2x resolution."""
import json, math, os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Level 0 Assets", "Art", "UI14")
S = 2

IVORY=(255,253,247,255); WELL=(245,241,230,255); WELL_EDGE=(230,222,201,255)
PURPLE=(122,90,219,255); PURPLE2=(147,122,232,255); PURPLE_EDGE=(143,118,230,255)
GOLD_EDGE=(229,199,123,255); YELLOW=(254,217,56,255); YELLOW_EDGE=(212,168,18,255)
CYAN=(111,211,250,255); CYAN_EDGE=(75,179,223,255); GREEN=(78,199,137,255); GREEN_EDGE=(52,155,102,255)
CORAL=(245,85,59,255); CORAL_EDGE=(200,58,34,255); SHADOW=(56,42,88,40)
PASS_GREEN=(23,208,118,255); PASS_GREEN_EDGE=(17,168,95,255)


def rgba(c): return c if len(c)==4 else (*c,255)
def gradient(size,left,right):
    w,h=size; im=Image.new('RGBA',size); d=ImageDraw.Draw(im)
    for x in range(w):
        t=x/max(1,w-1); col=tuple(round(left[i]+(right[i]-left[i])*t) for i in range(4))
        d.line((x,0,x,h),fill=col)
    return im

def rounded_mask(size,r):
    m=Image.new('L',size,0); d=ImageDraw.Draw(m); d.rounded_rectangle((0,0,size[0]-1,size[1]-1),radius=r,fill=255); return m

def shadow(size,r,dy,blur,color):
    pad=int((blur+dy+8)*S); w,h=size
    layer=Image.new('RGBA',(w+pad*2,h+pad*2),(0,0,0,0)); d=ImageDraw.Draw(layer)
    d.rounded_rectangle((pad,pad+int(dy*S),pad+w-1,pad+h-1+int(dy*S)),radius=r,fill=color)
    return layer.filter(ImageFilter.GaussianBlur(int(blur*S))),pad

def finish(base,name,r,border=None,border_w=1,slice_border=None,shadow_spec=(0,14,10,SHADOW)):
    w,h=base.size; rr=int(r*S)
    clipped=Image.new('RGBA',base.size,(0,0,0,0)); clipped.paste(base,(0,0),rounded_mask(base.size,rr)); base=clipped
    if border:
        d=ImageDraw.Draw(base); d.rounded_rectangle((border_w*S//2,border_w*S//2,w-1-border_w*S//2,h-1-border_w*S//2),radius=rr,outline=border,width=max(1,int(border_w*S)))
    dx,dy,blur,col=shadow_spec
    sh,pad=shadow(base.size,rr,dy,blur,col)
    canvas=Image.new('RGBA',(w+pad*2,h+pad*2),(0,0,0,0)); canvas.alpha_composite(sh,(0,0)); canvas.alpha_composite(base,(pad,pad))
    os.makedirs(OUT,exist_ok=True); canvas.save(os.path.join(OUT,name+'.png'))
    e={'file':name+'.png','w':canvas.width,'h':canvas.height,'pad':pad}
    if slice_border: e['border']=[int(v*S)+pad for v in slice_border]
    return e

def panel_plain(name,size,r,fill,border=None,border_w=1,slice_border=None,shadow_spec=(0,5,4,(70,58,92,38))):
    w,h=int(size[0]*S),int(size[1]*S); base=Image.new('RGBA',(w,h),fill)
    return finish(base,name,r,border,border_w,slice_border,shadow_spec)

def button(name,size,r,fill,edge,depth=5,slice_border=None,circle=False):
    w,h=int(size[0]*S),int(size[1]*S); base=Image.new('RGBA',(w,h),(0,0,0,0)); d=ImageDraw.Draw(base)
    box=(0,0,w-1,h-1); rr=(h-1)//2 if circle else int(r*S)
    shape=d.ellipse if circle else d.rounded_rectangle
    # colored 3D base, then surface lifted upward so lower rim remains visible
    if circle:
        shape(box,fill=edge)
    else:
        shape(box,radius=rr,fill=edge)
    inner=(0,0,w-1,h-1-int(depth*S))
    if circle:
        shape(inner,fill=fill)
    else:
        shape(inner,radius=rr,fill=fill)
    # subtle glossy top rim (use alpha_composite so RGBA alpha is blended, not overwritten)
    hl=Image.new('RGBA',(w,h),(0,0,0,0)); hd=ImageDraw.Draw(hl)
    if circle: hd.arc((3*S,2*S,w-3*S,h-4*S),200,340,fill=(255,255,255,95),width=max(1,S))
    else: hd.rounded_rectangle((3*S,2*S,w-4*S,max(4*S,h//3)),radius=max(1,rr-2*S),fill=(255,255,255,34))
    base.alpha_composite(hl)
    return finish(base,name,r if not circle else size[0]/2,None,1,slice_border,(0,3,3,(45,38,72,36)))

def wave_panel(name,size,r,border_color):
    w,h=int(size[0]*S),int(size[1]*S); rr=int(r*S); base=Image.new('RGBA',(w,h),(0,0,0,0)); d=ImageDraw.Draw(base)
    # warm gray 3D bottom rim + ivory body
    d.rounded_rectangle((0,0,w-1,h-1),radius=rr,fill=(234,226,209,255))
    body_h=h-int(5*S); d.rounded_rectangle((0,0,w-1,body_h),radius=rr,fill=IVORY)
    header_h=int(min(64,size[1]*.24)*S); arch_depth=int(9*S)
    head=gradient((w,header_h+arch_depth*2),PURPLE,PURPLE2)
    # start as rectangle, then carve upward ivory scallops along bottom edge
    base.alpha_composite(head,(0,0))
    step=max(int(48*S),w//8); cy=header_h
    for cx in range(step//2,w+step,step):
        rad=step//2
        d.ellipse((cx-rad,cy-rad,cx+rad,cy+rad),fill=IVORY)
    # pale white storybook planet / saturn / sparkles, clipped later by card mask
    deco=(255,255,255,38); lw=max(2,int(1.8*S))
    d.arc((int(.04*w),int(.08*header_h),int(.20*w),int(1.45*header_h)),190,520,fill=deco,width=lw)
    d.ellipse((int(.16*w),int(.10*header_h),int(.16*w)+12*S,int(.10*header_h)+12*S),outline=deco,width=lw)
    cx=int(.61*w); cy2=int(.31*header_h); rad=int(11*S)
    d.ellipse((cx-rad,cy2-rad,cx+rad,cy2+rad),outline=deco,width=lw)
    d.ellipse((cx-rad*2,cy2-rad//2,cx+rad*2,cy2+rad//2),outline=deco,width=lw)
    cx=int(.84*w); cy2=int(.58*header_h); rad=int(18*S)
    d.ellipse((cx-rad,cy2-rad,cx+rad,cy2+rad),outline=deco,width=lw)
    d.ellipse((cx-int(rad*1.8),cy2-rad//2,cx+int(rad*1.8),cy2+rad//2),outline=deco,width=lw)
    for sx,sy,rrr in [(int(.08*w),int(.25*header_h),5*S),(int(.48*w),int(.18*header_h),4*S)]:
        d.line((sx,sy-rrr,sx,sy+rrr),fill=deco,width=lw); d.line((sx-rrr,sy,sx+rrr,sy),fill=deco,width=lw)
    return finish(base,name,r,border_color,3,(34,34,34,34),(0,16,14,(56,42,88,42)))

def template_body(name,size,r,border_color):
    w,h=int(size[0]*S),int(size[1]*S); rr=int(r*S); base=Image.new('RGBA',(w,h),(0,0,0,0)); d=ImageDraw.Draw(base)
    d.rounded_rectangle((0,0,w-1,h-1),radius=rr,fill=(234,226,209,255))
    d.rounded_rectangle((0,0,w-1,h-int(5*S)),radius=rr,fill=IVORY)
    return finish(base,name,r,border_color,3,(30,34,30,30),(0,8,8,(56,42,88,38)))

def template_header_wave(name,size,r):
    w,h=int(size[0]*S),int(size[1]*S); rr=int(r*S); base=Image.new('RGBA',(w,h),(0,0,0,0))
    head=gradient((w,h),PURPLE,PURPLE2)
    mask=Image.new('L',(w,h),0); md=ImageDraw.Draw(mask)
    md.rounded_rectangle((0,0,w-1,h+rr),radius=rr,fill=255)
    base.paste(head,(0,0),mask)
    d=ImageDraw.Draw(base)
    deco=(255,255,255,34); lw=max(2,int(1.6*S))
    d.arc((int(.04*w),int(.10*h),int(.18*w),int(1.30*h)),190,520,fill=deco,width=lw)
    d.ellipse((int(.15*w),int(.16*h),int(.15*w)+10*S,int(.16*h)+10*S),outline=deco,width=lw)
    cx=int(.62*w); cy2=int(.36*h); rad=int(9*S)
    d.ellipse((cx-rad,cy2-rad,cx+rad,cy2+rad),outline=deco,width=lw)
    d.ellipse((cx-rad*2,cy2-rad//2,cx+rad*2,cy2+rad//2),outline=deco,width=lw)
    cx=int(.82*w); cy2=int(.56*h); rad=int(13*S)
    d.ellipse((cx-rad,cy2-rad,cx+rad,cy2+rad),outline=deco,width=lw)
    d.ellipse((cx-int(rad*1.8),cy2-rad//2,cx+int(rad*1.8),cy2+rad//2),outline=deco,width=lw)
    for sx,sy,rrr in [(int(.08*w),int(.28*h),4*S),(int(.48*w),int(.22*h),4*S)]:
        d.line((sx,sy-rrr,sx,sy+rrr),fill=deco,width=lw); d.line((sx-rrr,sy,sx+rrr,sy),fill=deco,width=lw)
    os.makedirs(OUT,exist_ok=True); base.save(os.path.join(OUT,name+'.png'))
    return {'file':name+'.png','w':w,'h':h,'pad':0,'border':[int(28*S),int(10*S),int(28*S),int(26*S)]}

def template_wave_tile(name,size):
    w,h=int(size[0]*S),int(size[1]*S)
    base=Image.new('RGBA',(w,h),(0,0,0,0))
    d=ImageDraw.Draw(base)
    # Gentle scalloped downward purple edge (white/transparent shallow arch carved from bottom)
    d.rectangle((0,0,w-1,h-1),fill=(134,106,226,255))
    arch_depth=int(8*S)
    r=(arch_depth/2.0)+(w*w)/(8.0*arch_depth)
    cx=w/2.0
    cy=h+(r-arch_depth)
    d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=(0,0,0,0))
    os.makedirs(OUT,exist_ok=True); base.save(os.path.join(OUT,name+'.png'))
    return {'file':name+'.png','w':w,'h':h,'pad':0}

def mic_circle(name='btn_speech_mic',surface=PURPLE,edge=(81,51,173,255),halo_color=(254,217,56,107)):
    size=(68,68); w,h=int(size[0]*S),int(size[1]*S); pad=int(18*S); canvas=Image.new('RGBA',(w+pad*2,h+pad*2),(0,0,0,0))
    halo=Image.new('RGBA',canvas.size,(0,0,0,0)); d=ImageDraw.Draw(halo); d.ellipse((pad-6*S,pad-6*S,pad+w+6*S,pad+h+6*S),outline=halo_color,width=5*S)
    canvas.alpha_composite(halo.filter(ImageFilter.GaussianBlur(3*S)))
    d=ImageDraw.Draw(canvas); x,y=pad,pad; depth=int(5*S)
    d.ellipse((x,y,x+w-1,y+h-1),fill=edge); d.ellipse((x,y,x+w-1,y+h-1-depth),fill=surface)
    d.arc((x+8*S,y+5*S,x+w-8*S,y+h-11*S),205,335,fill=(255,255,255,70),width=2*S)
    canvas.save(os.path.join(OUT,name+'.png'))
    return {'file':name+'.png','w':canvas.width,'h':canvas.height,'pad':pad}

def main():
    e={}
    # Narration / keyword strip (original slim aspect ratio, no purple border)
    e['panel_narration']=panel_plain('panel_narration',(770,66),20,(255,253,246,255),None,1,(24,20,24,20),(0,4,5,(80,72,56,28)))
    e['panel_strip']=panel_plain('panel_strip',(600,46),23,(255,253,247,246),None,1,(24,20,24,20),(0,3,4,(80,72,56,24)))
    e['badge_count']=button('badge_count',(22,22),11,YELLOW,(226,176,24,255),2,circle=True)
    e['item_strip_active']=panel_plain('item_strip_active',(136,36),18,(254,244,210,255),None,1,None,(0,2,4,(160,130,60,26)))
    # toolbar / pills
    for name,size in [('btn_toolbar',(42,42)),('btn_pill_language',(86,40)),('btn_pill_music',(92,40)),('btn_pill_zoom',(136,40))]:
        e[name]=panel_plain(name,size,size[1]/2,(255,253,247,246),(203,189,242,255),1,None,(0,3,3,(65,50,105,28)))
    # core buttons
    e['btn_primary']=button('btn_primary',(286,48),24,YELLOW,YELLOW_EDGE,5)
    e['btn_secondary']=button('btn_secondary',(160,52),26,CYAN,CYAN_EDGE,5)
    e['btn_green_go']=button('btn_green_go',(286,48),24,GREEN,GREEN_EDGE,5)
    e['btn_close_red']=button('btn_close_red',(40,40),20,CORAL,CORAL_EDGE,4,circle=True)
    e['btn_speech_replay']=button('btn_speech_replay',(54,54),27,YELLOW,YELLOW_EDGE,4,circle=True)
    e['btn_speech_mic']=mic_circle()
    e['badge_correct_check']=button('badge_correct_check',(44,44),22,PASS_GREEN,PASS_GREEN_EDGE,3,circle=True)
    e['btn_mic_pass']=mic_circle('btn_mic_pass',PASS_GREEN,PASS_GREEN_EDGE,(23,208,118,96))
    e['btn_resume']=button('btn_resume',(92,92),46,YELLOW,YELLOW_EDGE,6,circle=True)
    # panels and wells
    for nm,sz in [('panel_speech',(394,356)),('panel_choice',(470,316))]: e[nm]=wave_panel(nm,sz,30,PURPLE_EDGE)
    for nm,sz in [('panel_ending',(410,326)),('panel_gloss',(350,500))]: e[nm]=wave_panel(nm,sz,30,GOLD_EDGE)
    e['card_speech_inner']=panel_plain('card_speech_inner',(350,192),18,WELL,WELL_EDGE,1,None,(0,2,2,(80,67,45,20)))
    e['card_choice_header']=panel_plain('card_choice_header',(426,70),18,WELL,WELL_EDGE,1,None,(0,2,2,(80,67,45,20)))
    e['card_ending_art']=panel_plain('card_ending_art',(146,100),16,WELL,WELL_EDGE,1,None,(0,3,3,(80,67,45,28)))
    e['card_choice']=panel_plain('card_choice',(205,196),18,(255,253,247,255),WELL_EDGE,1,None,(0,5,2,(224,215,194,150)))
    e['btn_ending_home']=button('btn_ending_home',(176,76),24,YELLOW,YELLOW_EDGE,5)
    e['btn_ending_replay']=button('btn_ending_replay',(168,76),24,CYAN,CYAN_EDGE,5)
    e['panel_interact_wide']=wave_panel('panel_interact_wide',(490,410),26,PURPLE_EDGE)
    e['panel_word_pair']=wave_panel('panel_word_pair',(540,430),26,PURPLE_EDGE)
    e['card_pair_item']=panel_plain('card_pair_item',(210,104),16,(255,253,247,255),WELL_EDGE,1,None,(0,5,2,(224,215,194,150)))
    e['panel_template_body']=template_body('panel_template_body',(460,320),26,PURPLE_EDGE)
    e['panel_template_header_wave']=template_header_wave('panel_template_header_wave',(460,56),23)
    e['panel_template_wave_tile']=template_wave_tile('panel_template_wave_tile',(56,10))
    e['btn_voice_replay_pill']=button('btn_voice_replay_pill',(92,62),28,YELLOW,YELLOW_EDGE,5)
    e['label_hover']=panel_plain('label_hover',(140,34),10,(122,90,219,235),(81,51,173,255),1,None,(0,2,3,(56,42,88,60)))
    manifest={'entries':[dict(name=k,**v) for k,v in e.items()]}
    with open(os.path.join(OUT,'manifest.json'),'w',encoding='utf-8') as f: json.dump(manifest,f,ensure_ascii=False,indent=1)
    print('baked',len(e),'sprites to',OUT)
if __name__=='__main__': main()
