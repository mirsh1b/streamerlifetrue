from PIL import ImageFont
from pathlib import Path
from fontTools.ttLib import TTFont
import json,re,math
# Static bounds/character audit, not a Unity render. Run python3 AuditDesktopType.py with Pillow + fonttools.
base=Path(__file__).resolve().parents[1]
problems=[];rows=[]
def args(s):
 i=0; nested=0; q=False; esc=False; parts=[];start=0
 for i,ch in enumerate(s):
  if q:
   if esc:esc=False
   elif ch=='\\':esc=True
   elif ch=='"':q=False
  elif ch=='"':q=True
  elif ch in '([{':nested+=1
  elif ch in ')]}':
   if not nested:parts.append(s[start:i].strip());return parts
   nested-=1
  elif ch==',' and nested==0:parts.append(s[start:i].strip());start=i+1
 return []
def calc(val):
 val=val.strip().replace('f','')
 if re.fullmatch(r'[0-9.()*/ +\-]+',val):return eval(val,{'__builtins__':{}},{})
def str_arg(s):
 if re.fullmatch(r'"(?:[^"\\]|\\.)*"',s,re.S):
  return json.loads(s)
def audit(label,text,w,h,size,bold,allowfit):
 if not text or not w or not h:return
 for k in (1,1.15,1.3):
  target=round(size*k);minsz=size if allowfit and h<=65 else target
  for fs in range(target,minsz-1,-1):
   ft=ImageFont.truetype(str(base/'Resources/Volna'/('VolnaBold.ttf' if bold else 'VolnaRegular.ttf')),fs)
   lines=[]
   for para in text.split('\n'):
    words=para.split(' ');line=''
    for word in words:
     t=(line+' '+word).lstrip()
     if line and ft.getlength(t)>w:lines.append(line);line=word
     else:line=t
    lines.append(line)
   # font's line height hhea: 1362/1000; use glyph bounds for one-line baseline.
   lineHeight=fs*1.362
   textHeight=(len(lines)-1)*lineHeight+fs*1.11
   clipped=max(ft.getlength(a) for a in lines)>w+.2 or textHeight>h+.2
   if not clipped:break
  rows.append((label,k,fs,text,round(textHeight,1),h,clipped))
  if clipped:problems.append((label,k,fs,text,w,h,round(textHeight,1),lines))
for p in base.glob('*.cs'):
 s=p.read_text()
 for m in re.finditer(r'\bui\.(Label|Button)\(',s):
  a=args(s[m.end():]);n=m.group(1)
  if len(a)<7:continue
  label=str_arg(a[1]);t=str_arg(a[6])
  if not t:continue
  w=calc(a[4]);h=calc(a[5])
  if not w or not h:continue
  if n=='Label':
   sz=calc(a[7]) if len(a)>7 else 18;bold=len(a)>8 and a[8]=='true'
  else:sz=17;w-=12;bold=True
  if sz:audit(label,t,w,h,sz,bold,True)
# Dynamic values cannot be read from literals. Audit plausible long real states at the same bounds.
for name,text,w,h,size,bold in [
 ('mode direct','Во весь экран   F2',176,24,14,True),('mode world','К монитору   F2',176,24,14,True),
 ('wallet','1 000 000 000 ₽',162,36,20,True),('audio model','Студийный микрофон',397,47,23,True),
 ('capture','Дуэль с ботом. Победа даёт кредиты.',152,91,16,False),
 ('mat receipt','Коврик меняет только вид стола. После покупки до микрофона не хватит 1 748 ₽.',1089,34,16,False),
 ('mat large','Большой коврик «Чернила»',665,49,23,True),('mat dimensions','110 × 46 см   /   Янтарь',416,41,17,True),
 ('held box','Сначала заверши предыдущую доставку: у квартиры одна входящая коробка.',662,63,16,False),
 ('career','183 подписчика   /   29 ч 42 мин в эфире',422,35,16,False),
 ('launcher materials','Оборудование и коврики',226,53,14,False),('launcher studio','Пульт эфира и настройки звука',226,53,14,False),
 ('restore','Вернуть базовый коврик',387,48,17,True),('submit','Подтвердить оплату',349,57,17,True),
 ('browser navigation','Браузер',96,36,16,True),('materials navigation','Интерьер',105,36,16,True),
 ('coins','1 999 ₽',239,43,23,True),('last delivery','Доставка: коробка у двери',437,38,15,False),
 ]:audit(name,text,w,h,size,bold,True)
# The centered dock retains readable caption widths at both viewport ratios.
for text in ['Пуск','Пульт','Студия','Контур','Волна','Связь','Чат','Тракт','Лавка','Дневник','Дом']:
 audit('centered dock',text,63,19,12,True,True)
 # One-line glyph bounds alone are insufficient for Unity vertical truncation.
 # Match the font's complete integer line metrics at the authored baseline.
 font=ImageFont.truetype(str(base/'Resources/Volna/VolnaBold.ttf'),12)
 assert sum(font.getmetrics())<=19, 'Dock caption baseline line does not fit'
for label,text,w,h,size,bold in [
 ('million channel','Онлайн: 874321\nПик: 13000000\nФолловеры: +76543210\nПлатные: 712345',323,116,16,True),
 ('million revenue','Донаты: 999 999 999 ₽\nПлатные подписки: 999 999 999 ₽ (до комиссии)',323,89,16,False),
 ('directory author','Лента и паяльник • На связи / Чиню старый сетап',815,82,17,False),
 ('startup search','Найти приложение…',630,41,17,False),
 ('avatar','Л',41,41,20,True),
 ('messenger contact','Лента и паяльник',160,27,16,True),
 ('message state','Не в сети   ·   в друзьях',160,25,12,False),
 ('store title','3D • оборудование со стола',454,49,17,False),
 ]:audit(label,text,w,h,size,bold,True)
for name,text,w,h,size,bold in [
 ('offer window','День 9999 · 17:00–18:30  ·  Выбрано',390,54,17,True),
 ('offer payment','Гонорар: 1 800 ₽   •   Бонус: 400 ₽',820,46,18,True),
 ('regular memory','Эфир №999999999 · Ответ на вопрос\nЭфир №999999999 · Победа в раунде\nЭфир №999999999 · Исправили звук',380,87,15,False),
 ('platform tab','Партнёры',115,43,17,True),
 ('platform revenue','За карьеру\nЭфиров: 90000000\nВ эфире: 10000 ч 22 мин\nДонаты: 999 999 999 ₽\nПлатные подписки: 999 999 999 ₽\nПрямые договоры: 999 999 999 ₽',380,214,18,False),
 ]:audit(name,text,w,h,size,bold,True)
for name,text,w,h,size,bold in [
 ('private needs','Сильная усталость и голод: подача замедлилась. Можно поесть сейчас, поспать — после эфира.',1124,25,13,False),
 ('owner state','Самочувствие !',167,24,13,True),
 ('answer delay','Ответ через 28 с',374,42,17,True),
 ]:audit(name,text,w,h,size,bold,True)
for name,text,w,h,size,bold in [
 ('team score','Команда: 24:29   /   17 с\nТы: 12 · Союзник: 12 · Действий: 45',437,98,17,True),
 ('team hud','КОМАНДА 24:29 · Ты: 12 · Друг: 12 · 17 с',628,44,18,True),
 ('friend state','Ника в кадре · возрождается · Действий: 45',646,64,17,True),
 ('inbox deadline','Друг предлагает командный Контур. · До 17:24',655,44,15,False),
 ]:audit(name,text,w,h,size,bold,True)
audit('fridge actual budget','До порции не хватает 20 ₽. На платформе 35 ₽; до минимального вывода нужно ещё 65 ₽.',1094,56,16,False,True)
# Reach counts refer only to identified profiles. Ledger rows must fit separately even at 130%.
for name,txt,height,size,bold in [
 ('weekly metrics','Эфиры: 112   /   Активно: 283:06\nСредняя аудитория: 763147,5   /   Пик: 1051000\nФолловеры: +125079   /   −1250',72,14,True),
 ('weekly platform receipt','Донаты: 57 453 870 ₽\nПлатные подписки: 84 044 104 ₽\nКомиссия платформы: 16 979 757 ₽\nНачислено на счёт: 124 518 217 ₽',110,15,True),
 ('weekly known visits','Визиты известных зрителей: впервые учтённые 14845, повторные 12450. Часть старых записей отсутствует.',64,14,False)]:
 audit(name,txt,521,height,size,bold,False)
# Shared real domain labels and representative numeric combinations.
import sys
domain=Path(sys.argv[1]) if len(sys.argv)>1 else base.parent/'Simulation'
rules=(domain/'BroadcastRules.cs')
if rules.is_file():
 values=rules.read_text(encoding='utf-8')
 kinds=re.findall(r'new BroadcastOption\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)"\)',values)
 for ident,name,desc in kinds:
  if ident in ('none','finish','win_round','clean_audio','answer_questions'):
   audit('goal '+ident,name,384,23,18,True,True)
   audit('goal text '+ident,desc,384,38,14,False,True)
  else:
   audit('format '+ident,name,294,31,17,True,True)
   audit('format description '+ident,desc,620,48,16,False,True)
audit('weekly metrics','Эфиры: 112   /   Активно: 280:00\nСредняя аудитория: 1234,0   /   Пик: 4321\nДонаты: 100 000 ₽   /   Комиссия: 12 000 ₽\nНа счёт: 88 000 ₽\nПодписки: +1359   /   −897',521,146,16,True,False)
audit('weekly source','Записанное событие 00:35. Открыть детали.',521,28,15,False,True)
audit('old audience','Впервые учтённые: 105   /   Вернувшиеся: 16. Старая история неполная.',615,47,17,True,True)
audit('goal result','Ответить зрителям: наблюдение выполнено',409,62,16,False,True)

# Dynamic hardware settings/state and compact PC catalogue rows.
for name,value,w,h,size,bold in [
 ('quality disabled','900p · нужна техника',203,45,17,True),
 ('quality selected','432p · выбрано',203,45,17,True),
 ('quality auto','Авто · выбрано',203,45,17,True),
 ('quality pc','Установлено: ПК Studio Ultra\nЛимит ПК: 1440 × 810   /   до 60 к/с',659,57,17,True),
 ('quality demand','Выбрано: 900p\nВ игровом режиме на текущем экране: до 1600 × 900',659,49,16,True),
 ('quality allocated','Выделенная текстура: 1600 × 900   /   до 60 к/с',659,31,14,False),
 ('compact PC name','ПК Studio Ultra',395,27,17,True),
 ('compact PC price','2 049 900 ₽',395,24,15,False),
 ('live resume','Вернуться в матч',166,47,17,True),
 ('live lobby disabled','Лобби: от 3 побед',195,47,17,True),
 ]:audit(name,value,w,h,size,bold,True)
fonts=list((base/'Resources/Volna').glob('*.ttf'))
seen=set()
for p in base.glob('*.cs'):
 for t in re.findall(r'"([^"\n]*)"',p.read_text()):
  if re.search('[А-Яа-яЁё]',t):seen.update(c for c in t if ord(c)>31)
print('Glyphs checked',len(seen),'missing',[(f.name,''.join(c for c in sorted(seen) if ord(c) not in TTFont(f).getBestCmap())) for f in fonts])
print('Cases:',len(rows),'estimated overflows',len(problems))
for e in problems:print(*e)

# ColorTween applies these authored UI fills; dark primary text must remain readable after disable.
def luma(x):
 c=x/255
 return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
widgets=(base/'DeskWidgets.cs').read_text(encoding='utf-8')
disabled=re.search(r'disabledColor\s*=\s*DeskPalette.Hex\(primary \? 0x([0-9a-f]{6})',widgets)
assert disabled,'Primary disabled color must be explicit and separate from dark secondary'
fill=int(disabled.group(1)[:2],16)
ratio=(luma(fill)+.05)/(luma(0x10)+.05)
print('Primary disabled text contrast: %.2f:1'%ratio)
missing=[(f.name,c) for f in fonts for c in sorted(seen) if ord(c) not in TTFont(f).getBestCmap()]
if problems or missing or ratio<4.5:raise SystemExit(1)
