import json, os
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'Level 0 Assets', 'Resources', 'L0V14', 'miniworld_config.json')

# L0Data.Words entries plus puppy (HTML HU word list)
ZH = {
 'open':('打开','/ˈoʊpən/'),'close':('关上','/kloʊz/'),'listen':('听','/ˈlɪsən/'),'run':('跑','/rʌn/'),
 'ball':('球','/bɔːl/'),'puppy':('小狗','/ˈpʌpi/'),'moon':('月亮','/muːn/'),'sleep':('睡觉','/sliːp/'),
 'bear':('熊','/ber/'),'walk':('走','/wɔːk/'),'round':('圆的','/raʊnd/'),'in':('在里面','/ɪn/'),
 'bird':('鸟','/bɝːd/'),'sit':('坐下','/sɪt/'),'stand':('站起来','/stænd/'),'out':('出来','/aʊt/'),
 'sun':('太阳','/sʌn/'),'wake-up':('起床啦！','/weɪk ʌp/'),'good-night':('晚安！','/ɡʊd naɪt/'),
 'big':('大','/bɪɡ/'),'small':('小','/smɔːl/'),'book':('书','/bʊk/'),'on':('在上面','/ɑːn/'),'under':('在下面','/ˈʌndər/')
}
ANCHOR = {
 'open':'curtains','close':'curtains','listen':'lamp','run':'rug','ball':'ball','puppy':'puppy',
 'moon':'window','sleep':'bed','bear':'bear','walk':'rug','round':'table','in':'tent','bird':'bird',
 'sit':'chair','stand':'floor','out':'tent','sun':'sun','wake-up':'bed','good-night':'moon','big':'bed',
 'small':'pillow','book':'book','on':'desk','under':'rug'
}
# Logical 1024x768 room coordinates. Distributed around window, bed, rug, shelf, tent and furniture.
POS = {
 # Coordinates constrained to the isometric room interior and grouped by furniture/zone.
 'open':(260,235),'close':(330,245),'listen':(720,320),'run':(430,500),'ball':(500,480),'puppy':(610,470),
 'moon':(520,205),'sleep':(680,370),'bear':(640,430),'walk':(400,545),'round':(535,390),'in':(310,380),
 'bird':(570,250),'sit':(310,450),'stand':(450,430),'out':(350,420),'sun':(250,185),'wake-up':(650,320),
 'good-night':(550,240),'big':(700,440),'small':(720,390),'book':(590,330),'on':(610,290),'under':(470,530)
}
HINTS = {
 'open':('Find the word by the curtains.','去窗帘旁边找找这个词。'),
 'close':('Look near the curtains.','看看窗帘附近。'),
 'listen':('The lamp likes quiet listening.','台灯喜欢安静聆听。'),
 'run':('Something fast is on the rug.','地毯上有跑得很快的东西。'),
 'ball':('A round toy is near the rug.','地毯旁边有个圆圆的玩具。'),
 'puppy':('A little friend is waiting on the floor.','一个小伙伴在地板上等你。'),
 'moon':('Look through the window at night.','看看窗外夜晚的月亮。'),
 'sleep':('The bed is ready for a nap.','小床准备好睡觉啦。'),
 'bear':('A soft friend is sitting near the bed.','床边坐着一个软软的朋友。'),
 'walk':('Tiny steps cross the rug.','小脚步走过地毯。'),
 'round':('Find a round shape by the table.','在桌子附近找一个圆形。'),
 'in':('Peek inside the little tent.','往小帐篷里面看看。'),
 'bird':('A bird is singing by the window.','小鸟正在窗边唱歌。'),
 'sit':('The chair is waiting for someone to sit.','椅子在等人坐下。'),
 'stand':('Look for a tall shape near the rug.','找地毯旁边高高的形状。'),
 'out':('The tent flap points outside.','帐篷口指向外面。'),
 'sun':('The sun shines in the corner.','太阳在角落里发光。'),
 'wake-up':('Morning begins beside the bed.','早晨从床边开始。'),
 'good-night':('Moonlight says good night.','月光在说晚安。'),
 'big':('The biggest shape is near the bed.','最大的形状在床附近。'),
 'small':('A tiny thing rests on the pillow.','一个小东西靠在枕头上。'),
 'book':('A story waits near the shelf.','书架旁有一本故事书。'),
 'on':('Something is on top of the desk.','有东西在桌子上面。'),
 'under':('Something hides under the rug.','有东西藏在地毯下面。')
}
PROMPTS = {
 'choice':('Which card matches the word?','哪张卡片和这个词相匹配？'),
 'action':('Listen and tap the matching action.','听一听，点一点匹配的动作。')
}
ACTIONS = {'open','close','listen','run','sleep','walk','in','sit','stand','out','wake-up','good-night'}
FALLBACK = ['sun','moon','ball','book','bear','puppy','open','close','big','small','in','out']
ORDER = ['open','close','listen','run','ball','puppy','moon','sleep','bear','walk','round','in','bird','sit','stand','out','sun','wake-up','good-night','big','small','book','on','under']

def distractors(word):
    pool=[w for w in FALLBACK if w!=word]
    if word not in FALLBACK:
        # prefer same broad category but avoid duplicates
        pool += [w for w in ORDER if w not in pool and w!=word]
    return pool[:2]

entries=[]
for w in ORDER:
    zh,ipa=ZH[w]
    wrong=distractors(w)
    # Put correct answer in a stable but varied position.
    correct=len(w)%3
    opt_words=[]
    wi=0
    for i in range(3):
        if i==correct: opt_words.append(w)
        else:
            opt_words.append(wrong[wi]); wi+=1
    kind='action' if w in ACTIONS else 'choice'
    opts=[]
    for ow in opt_words:
        oz,oi=ZH[ow]
        opts.append({'word':ow,'labelEn':ow,'labelZh':oz,'artKey':'word.'+ow})
    entries.append({
      'word':w,'anchor':ANCHOR[w],'titleEn':w,'titleZh':zh,'ipa':ipa,
      'hintEn':HINTS[w][0],'hintZh':HINTS[w][1],
      'promptEn':PROMPTS[kind][0],'promptZh':PROMPTS[kind][1],
      'challengeKind':kind,'options':opts,'correctIndex':correct,
      'roomX':POS[w][0],'roomY':POS[w][1],
      'audioEn':'en_word-%s.mp3'%w,'artKey':'word.'+w
    })
config={'version':'1.4-miniworld','total':len(entries),'milestoneFirst':12,'milestoneFinal':24,'words':entries}
os.makedirs(os.path.dirname(OUT),exist_ok=True)
open(OUT,'w',encoding='utf-8').write(json.dumps(config,ensure_ascii=False,indent=2))
print('wrote',OUT,len(entries),'words')
