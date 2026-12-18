from PIL import Image, ImageDraw,ImageFont
from pathlib import Path
s=Path(__file__).resolve().parent
im=Image.new('L',(2048,1536));draw=ImageDraw.Draw(im)
for i,label in enumerate(('01  INBOUND','02  SHEAR','03  PRESS','04  HOT LINE','05  SERVICE','06  FINISH')):
 font=ImageFont.truetype(str(s/'Stencil.ttf'),246)
 draw.text((1024,128+256*i),label,255,font,anchor='mm')
im.save(s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02/PressStencil.png')
