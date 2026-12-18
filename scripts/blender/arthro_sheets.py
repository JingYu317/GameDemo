from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
base=Path(__file__).resolve().parents[2]
out=base/'Docs/Arthro';tmp=base/'tmp/Arthro'
def font(px):return ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',px)
for n,title in zip(['08','10','12','13','20'],['磁轨巨蟹','吊爪蛛王','锅炉蜗牛','断路锹甲','雷暴巨蝎']):
 canvas=Image.new('RGB',(2892,2684),'#14212b');d=ImageDraw.Draw(canvas)
 d.text((41,21),f'{n}   /   {title}',font=font(56),fill='#ffc178')
 d.text((2844,50),'失控车间     /     首领重制     03      +      BLENDER   CYCLES',font=font(29),anchor='rm',fill='#e8ebed')
 for i,label in enumerate(['正面    FRONT','侧面    SIDE','背面    REAR','斜俯视    THREE-QUARTER']):
  a=Image.open(tmp/f'{n}_{i}.png')
  assert a.size==(1440,1215)
  x=i%2*1452;y=i//2*1287
  canvas.paste(a,(x,y+117));d.text((x+33,y+1346),label,fill='#e6edf3',font=font(29))
 canvas.save(out/f'{n}.jpg',quality=97,subsampling=0)
 board=Image.new('RGB',(2240,1040),'#14212b')
 ref=Image.open(next((base/'refs/boss_turnarounds').glob('boss_'+n+'_*.jpg')))
 ref.thumbnail((1120,1030));board.paste(ref,(0,(1040-ref.height)//2))
 canvas.thumbnail((1120,1040));board.paste(canvas,(1120,0))
 board.save(out/f'{n}-compare.jpg',quality=95)
